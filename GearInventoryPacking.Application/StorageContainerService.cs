using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class StorageContainerService : IStorageContainerService
    {
        private readonly ILogger<StorageContainerService> logger;
        private readonly IInventoryRepository repository;
        private readonly IContentHierarchyService contentHierarchyService;
        private readonly IMaterializedPathsService pathsService;

        public StorageContainerService(
            ILogger<StorageContainerService> logger,
            IInventoryRepository inventoryRepository,
            IContentHierarchyService contentHierarchyService,
            IMaterializedPathsService materializedPathsService)
        {
            this.logger = logger;
            this.repository = inventoryRepository;
            this.contentHierarchyService = contentHierarchyService;
            this.pathsService = materializedPathsService;
        }

        // =================================================================
        // PUBLIC API: WRITE OPERATIONS
        // =================================================================

        public async Task<StorageContainer> SaveOrUpdateContainerAsync(StorageContainer container, IEnumerable<TagDTO> tags)
        {
            if (string.IsNullOrWhiteSpace(container.Name))
                throw new ArgumentException("Container Name is required.");

            using var transaction = await repository.BeginTransactionAsync();
            try
            {
                StorageContainer updatedContainer;
                if (IsNewContainer(container.Id))
                {
                     updatedContainer = await CreateNewContainerAsync(container).ConfigureAwait(false);
                }
                else
                {
                     updatedContainer = await UpdateContainerDefinitionAsync(container).ConfigureAwait(false);
                }

                await repository.UpdateContainerTagsAsync(container.Id, tags).ConfigureAwait(false);

                await repository.SaveChangesAsync();
                await transaction.CommitAsync();
                return updatedContainer;
            }

            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Database failure while saving container {Id}. Transaction rolled back.", container.Id);
                throw;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Unexpected error saving container {Id}. Transaction rolled back.", container.Id);
                throw;
            }
        }

        public async Task MoveContainerAsync(int containerId, int? newParentContainerId, int? newStorageLocationId)
        {
            var container = await repository.GetContainerWithTrackingByIdAsync(containerId).ConfigureAwait(false);

            if (container == null)
                throw new KeyNotFoundException($"Container {containerId} not found.");

            await ValidateMoveOperationAsync(container, newParentContainerId).ConfigureAwait(false);

            UpdateLocationReferences(container, newParentContainerId, newStorageLocationId);

            await HandlePhysicalMoveAsync(container, newParentContainerId).ConfigureAwait(false);

            await repository.UpdateContainerAsync(container).ConfigureAwait(false);
        }

        public async Task DeleteContainerAsync(int containerId)
        {
            try
            {
                var containerName = await repository
                    .DeleteContainerAsync(containerId)
                    .ConfigureAwait(false);

                logger.LogWarning($"Container {containerName} with ID: {containerId} successfully deleted.");
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, $"Attempted to delete non-exsisten container ID:{containerId}.");
                throw;
            }
            catch (CannotDeleteLocationException e)
            {
                logger.LogError(e, $"Failed to delete container ID: {containerId}");
                throw;
            }
        }

        // =================================================================
        // PUBLIC API: READ OPERATIONS
        // =================================================================

        public async Task<List<StorageContainer>> GetContainerListAsync()
        {
            return await repository.GetAllContainersAsync();
        }

        public async Task<List<StorageContainer>> GetFreshContainerListAsync()
        {
            repository.ClearTracker();
            return await repository.GetAllContainersAsync();
        }

        public async Task<StorageContainer> GetStorageContainerByIdAsync(int id)
        {
            var container = await repository.GetContainerByIdAsync(id).ConfigureAwait(false);

            if (container == null)
                throw new KeyNotFoundException($"Container with ID {id} not found.");

            return container;
        }

        public async Task<StorageContainer> GetContainerWithContentAsync(int id)
        {
            return await repository
                .GetStorageContainerWithAllContentIncludedById(id)
                .ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Container with ID {id} not found.");
        }

        public async Task<bool> IsContainerNameDuplicateAsync(string name, int id)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return await repository.IsContainerNameDuplicate(name, id).ConfigureAwait(false);
        }

        public async Task<string> GetReadableCurrentPathAsync(StorageContainer container)
        {
            if (container == null) throw new ArgumentNullException("GetReadableCurrentPathAsync called with null container.");

            return await pathsService.GetReadablePathAsync(container.CurrentStorageLocationId, container.CurrentPath, container.Id);
        }

        public async Task<string> GetReadableDefaultPathAsync(StorageContainer container)
        {
            if (container == null) throw new ArgumentNullException("GetReadableCurrentPathAsync called with null container.");

            return await pathsService.GetReadablePathAsync(container.DefaultStorageLocationId, container.DefaultPath, container.Id);
        }

        public async Task<List<TagDTO>> GetAllTagsAsync()
        {
            var tags = await repository.GetAllTagsAsync();
            
            return tags.Select(t => TagFactory.Create(t)).ToList();
        }

        // =================================================================
        // PUBLIC API: CONTENT LOGIC
        // =================================================================

        public IEnumerable<StorageContentDTO> GetContentVisibleInContainer(StorageContainer container)
        {
            List<StorageContentDTO> visibleContent = [];
            var childContainers = container.CurrentChildContainers
                .Select(childContainer => StorageContentFactory.Create(childContainer))
                .ToList();

            var childItems = container.CurrentItems
                .Select(childItems => StorageContentFactory.Create(childItems))
                .ToList();

            visibleContent.AddRange(childContainers);
            visibleContent.AddRange(childItems);

            return visibleContent;
        }

        public async Task<IEnumerable<StorageContentDTO>> GetContentMissingFromContainerAsync(StorageContainer container)
        {
            var expectedContainers = await repository.GetContainerDescendantsByPathAsync(container.DefaultPath, isDefaultPath: true).ConfigureAwait(false);
            var expectedItems = await repository.GetItemDescendantsByPathAsync(container.DefaultPath, isDefaultPath: true).ConfigureAwait(false);

            return await contentHierarchyService.DetermineMissingContentAsync(
                expectedContainers,
                expectedItems,
                isPhysicallyMissingPredicate: node =>
                    string.IsNullOrEmpty(node.CurrentPath) ||
                    !node.CurrentPath.StartsWith(container.CurrentPath)
            );
        }

        public bool DoesContainerHaveContent(StorageContainer container)
        {
            return container.CurrentChildContainers.Count != 0 ||
                container.CurrentItems.Count != 0 ||
                container.DefaultChildContainers.Count != 0 ||
                container.DefaultItems.Count != 0;
        }

        public void Clear()
        {
            repository.ClearTracker();
        }

        // =================================================================
        // PRIVATE: CREATE FLOW
        // =================================================================

        private async Task<StorageContainer> CreateNewContainerAsync(StorageContainer container)
        {
            InitializeCurrentLocations(container);

            var savedContainer = await repository.AddContainerAsync(container).ConfigureAwait(false);

            await GenerateAndSaveDefaultPathAsync(container).ConfigureAwait(false);

            return savedContainer;
        }

        private void InitializeCurrentLocations(StorageContainer container)
        {
            container.CurrentStorageLocationId = container.DefaultStorageLocationId;
            container.CurrentParentContainerId = container.DefaultParentContainerId;
            container.CurrentPath = string.Empty;
            container.DefaultPath = string.Empty;
        }

        private async Task GenerateAndSaveDefaultPathAsync(StorageContainer container)
        {
            string newPath = await ConstructPathStringAsync(container.Id, container.DefaultParentContainerId, isDefaultPath: true);

            container.DefaultPath = newPath;
            container.CurrentPath = newPath;

            await repository.UpdateContainerAsync(container).ConfigureAwait(false);
        }

        // =================================================================
        // PRIVATE: UPDATE DEFINITION FLOW (Edit Screen)
        // =================================================================

        private async Task<StorageContainer> UpdateContainerDefinitionAsync(StorageContainer container)
        {
            var existingContainer = await repository.GetContainerWithTrackingByIdAsync(container.Id).ConfigureAwait(false);

            if (existingContainer == null)
                throw new KeyNotFoundException($"Container {container.Id} not found.");

            bool homeHasChanged = HasDefaultParentChanged(existingContainer, container);

            UpdateContainerProperties(existingContainer, container);

            if (homeHasChanged)
            {
                await HandleDefaultParentChangeAsync(existingContainer, container.DefaultParentContainerId).ConfigureAwait(false);
            }

            await repository.UpdateContainerAsync(existingContainer).ConfigureAwait(false);

            return existingContainer;
        }

        private bool HasDefaultParentChanged(StorageContainer existing, StorageContainer updated)
        {
            return existing.DefaultParentContainerId != updated.DefaultParentContainerId;
        }

        private void UpdateContainerProperties(StorageContainer target, StorageContainer source)
        {
            target.Name = source.Name;
            target.Description = source.Description;
            target.ContainerSize = source.ContainerSize;
            target.DefaultStorageLocationId = source.DefaultStorageLocationId;
            target.DefaultParentContainerId = source.DefaultParentContainerId;
        }

        private async Task HandleDefaultParentChangeAsync(StorageContainer container, int? newDefaultParentId)
        {
            string previousDefaultPath = container.DefaultPath;

            string newDefaultPath = await ConstructPathStringAsync(container.Id, newDefaultParentId, isDefaultPath: true);
            container.DefaultPath = newDefaultPath;

            if (!string.IsNullOrEmpty(previousDefaultPath))
            {
                await UpdateDescendantAsync(previousDefaultPath, newDefaultPath, isDefaultPath: true, container.Id, container.DefaultStorageLocationId).ConfigureAwait(false);
            }
        }

        // =================================================================
        // PRIVATE: PHYSICAL MOVE LOGIC
        // =================================================================

        private async Task ValidateMoveOperationAsync(StorageContainer container, int? newParentId)
        {
            if (IsSelfReference(container.Id, newParentId))
                throw new InvalidOperationException("Cannot move a container inside itself.");

            if (newParentId.HasValue)
            {
                await ValidateNoCircularReferenceAsync(container, newParentId.Value).ConfigureAwait(false);
            }
        }

        private void UpdateLocationReferences(StorageContainer container, int? newParentId, int? newLocationId)
        {
            container.CurrentParentContainerId = newParentId;
            container.CurrentStorageLocationId = newLocationId;
        }

        private async Task HandlePhysicalMoveAsync(StorageContainer container, int? newParentId)
        {
            string previousPathPrefix = container.CurrentPath;

            string newPath = await ConstructPathStringAsync(container.Id, newParentId, isDefaultPath: false);
            container.CurrentPath = newPath;

            if (!string.IsNullOrEmpty(previousPathPrefix))
            {
                await UpdateDescendantAsync(previousPathPrefix, newPath, isDefaultPath: false, container.Id, container.CurrentStorageLocationId).ConfigureAwait(false);
            }
        }

        private async Task ValidateNoCircularReferenceAsync(StorageContainer containerToMove, int targetParentId)
        {
            var targetParent = await repository.GetContainerByIdAsync(targetParentId).ConfigureAwait(false);

            if (targetParent == null)
                throw new KeyNotFoundException($"Target parent container {targetParentId} not found.");

            if (IsCircularDependency(containerToMove, targetParent))
            {
                throw new InvalidOperationException(
                    $"Circular dependency detected. Container '{targetParent.Name}' is currently inside '{containerToMove.Name}'.");
            }
        }

        // =================================================================
        // PRIVATE: SHARED PATH LOGIC
        // =================================================================

        private async Task<string> ConstructPathStringAsync(int entityId, int? parentId, bool isDefaultPath)
        {
            if (IsRootContainer(parentId)) return $"/{entityId}/";

#pragma warning disable CS8629 // That is what IsRootContainer checks
            var parentContainer = await repository.GetContainerByIdAsync(parentId.Value).ConfigureAwait(false);
#pragma warning restore CS8629 

            if (parentContainer == null)
                throw new InvalidOperationException("Parent container not found.");

            string parentPath = isDefaultPath ? parentContainer.DefaultPath : parentContainer.CurrentPath;

            return $"{parentPath}{entityId}/";
        }

        private async Task UpdateDescendantAsync(string oldPrefix, string newPrefix, bool isDefaultPath, int excludedContainerId, int? newLocationId)
        {
            var affectedContainers = await repository.GetContainerDescendantsWithTrackingByPathAsync(oldPrefix, isDefaultPath).ConfigureAwait(false);
            var affectedItems = await repository.GetItemDescendantsWithTrackingByPathAsync(oldPrefix, isDefaultPath).ConfigureAwait(false);

            var descendantsOnly = affectedContainers.Where(c => c.Id != excludedContainerId).ToList();

            ApplyNewPathAndLocation(descendantsOnly, affectedItems, oldPrefix, newPrefix, isDefaultPath, newLocationId);

            if (descendantsOnly.Count != 0)
                await repository.UpdateContainersRangeAsync(descendantsOnly).ConfigureAwait(false);

            if (affectedItems.Count != 0)
                await repository.UpdateItemsRangeAsync(affectedItems).ConfigureAwait(false);
        }

        private void ApplyNewPathAndLocation(
            IEnumerable<StorageContainer> containers,
            IEnumerable<Item> items,
            string oldPrefix,
            string newPrefix,
            bool isDefaultPath,
            int? newLocationId)
        {
            foreach (var container in containers)
            {
                if (isDefaultPath)
                {
                    container.DefaultPath = newPrefix + container.DefaultPath.Substring(oldPrefix.Length);
                    container.DefaultStorageLocationId = newLocationId;
                }
                else
                {
                    container.CurrentPath = newPrefix + container.CurrentPath.Substring(oldPrefix.Length);
                    container.CurrentStorageLocationId = newLocationId;
                }
            }

            foreach (var item in items)
            {
                if (isDefaultPath)
                {
                    item.DefaultPath = newPrefix + item.DefaultPath.Substring(oldPrefix.Length);
                    item.DefaultStorageLocationId = newLocationId;
                }
                else
                {
                    item.CurrentPath = newPrefix + item.CurrentPath.Substring(oldPrefix.Length);
                    item.CurrentStorageLocationId = newLocationId;
                }
            }
        }

        private static bool IsNewContainer(int containerId) => containerId == 0;
        private static bool IsRootContainer(int? parentId) => parentId == null;
        private static bool IsSelfReference(int containerId, int? newParentId) => containerId == newParentId;

        private bool IsCircularDependency(StorageContainer source, StorageContainer target)
        {
            return target.CurrentPath.StartsWith(source.CurrentPath);
        }

    }
}
using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class StorageContainerService(
        ILogger<StorageContainerService> logger,
        IUnitOfWorkFactory unitOfWorkFactory,
        IContentHierarchyService contentHierarchyService,
        IMaterializedPathsService materializedPathsService) : IStorageContainerService
    {
        private readonly ILogger<StorageContainerService> logger = logger;
        private readonly IContentHierarchyService contentHierarchyService = contentHierarchyService;
        private readonly IMaterializedPathsService pathsService = materializedPathsService;

        // =================================================================
        // PUBLIC API: WRITE OPERATIONS
        // =================================================================

        public async Task<StorageContainer> SaveOrUpdateContainerAsync(StorageContainer container, IEnumerable<TagDTO> tags)
        {
            if (string.IsNullOrWhiteSpace(container.Name))
                throw new ArgumentException("Container Name is required.");

            await using var unitOfWork = unitOfWorkFactory.Create();
            await using var transaction = await unitOfWork.BeginTransactionAsync();
            try
            {
                StorageContainer updatedContainer;
                if (IsNewContainer(container.Id))
                {
                    updatedContainer = await CreateNewContainerAsync(unitOfWork.Repository, container).ConfigureAwait(false);
                }
                else
                {
                    updatedContainer = await UpdateContainerDefinitionAsync(unitOfWork.Repository, container).ConfigureAwait(false);
                }

                await unitOfWork.Repository.UpdateContainerTagsAsync(container.Id, tags).ConfigureAwait(false);

                await unitOfWork.SaveChangesAsync();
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

        public async Task DeleteContainerAsync(int containerId)
        {
            try
            {
                await using var unitOfWork = unitOfWorkFactory.Create();
                var containerName = await unitOfWork.Repository
                    .DeleteContainerAsync(containerId)
                    .ConfigureAwait(false);

                logger.LogInformation("Container {containerName} with ID: {containerId} successfully deleted.", containerName, containerId);
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-exsisten container ID: {containerId}.", containerId);
                throw;
            }
            catch (CannotDeleteLocationException e)
            {
                logger.LogError(e, "Failed to delete container ID: {containerId}", containerId);
                throw;
            }
        }

        // =================================================================
        // PUBLIC API: READ OPERATIONS
        // =================================================================

        public async Task<List<StorageContainer>> GetContainerListAsync()
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.GetAllContainersAsync();
        }

        public async Task<StorageContainer> GetStorageContainerByIdAsync(int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var container = await unitOfWork.Repository.GetContainerByIdAsync(id).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Container with ID {id} not found.");
            return container;
        }

        public async Task<StorageContainer> GetContainerWithContentAsync(int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository
                .GetStorageContainerWithAllContentIncludedById(id)
                .ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Container with ID {id} not found.");
        }

        public async Task<bool> IsContainerNameDuplicateAsync(string name, int id)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.IsContainerNameDuplicate(name, id).ConfigureAwait(false);
        }

        public async Task<List<PathNode>> GetReadableCurrentPathAsync(StorageContainer container)
        {
            ArgumentNullException.ThrowIfNull(container);

            return await pathsService.GetReadablePathNodesAsync(container.CurrentStorageLocationId, container.CurrentPath, container.Id, excludeSelf: true);
        }

        public async Task<List<PathNode>> GetReadableDefaultPathAsync(StorageContainer container)
        {
            ArgumentNullException.ThrowIfNull(container);

            return await pathsService.GetReadablePathNodesAsync(container.DefaultStorageLocationId, container.DefaultPath, container.Id, excludeSelf: true);
        }

        public async Task<List<TagDTO>> GetAllTagsAsync()
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var tags = await unitOfWork.Repository.GetAllTagsAsync();

            return tags.Select(t => TagFactory.Create(t)).ToList();
        }

        // =================================================================
        // PUBLIC API: CONTENT LOGIC
        // =================================================================

        public async Task<List<StorageContentDTO>> GetContentVisibleInContainerAsync(StorageContainer container)
        {
            List<StorageContentDTO> visibleContent = MapToInitialDtos(container);

            await contentHierarchyService.AddPathsToMisplacedContentAsync(visibleContent);

            return visibleContent;
        }

        public async Task<IEnumerable<StorageContentDTO>> GetContentMissingFromContainerAsync(StorageContainer container)
        {
            List<StorageContainer> expectedContainers;
            List<Item> expectedItems;

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                expectedContainers = await unitOfWork.Repository.GetContainerDescendantsByPathAsync(container.DefaultPath, isDefaultPath: true).ConfigureAwait(false);
                expectedItems = await unitOfWork.Repository.GetItemDescendantsByPathAsync(container.DefaultPath, isDefaultPath: true).ConfigureAwait(false);
            }

            return await contentHierarchyService.DetermineMissingContentAsync(
                expectedContainers,
                expectedItems,
                isPhysicallyMissingPredicate: node =>
                    string.IsNullOrEmpty(node.CurrentPath) ||
                    !node.CurrentPath.StartsWith(container.CurrentPath)
            );
        }

        public async Task<bool> DoesContainerHaveContentAsync(int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.DoesContainerHaveContent(id);
        }

        // =================================================================
        // PRIVATE: CREATE FLOW
        // =================================================================

        private static async Task<StorageContainer> CreateNewContainerAsync(IInventoryRepository repository, StorageContainer container)
        {
            var savedContainer = await repository.AddContainerAsync(container).ConfigureAwait(false);

            await GenerateAndSavePathsAsync(repository, container).ConfigureAwait(false);

            return savedContainer;
        }

        private static async Task GenerateAndSavePathsAsync(IInventoryRepository repository, StorageContainer container)
        {
            container.DefaultPath = await ConstructPathStringAsync(repository, container.Id, container.DefaultParentContainerId, isDefaultPath: true);
            container.CurrentPath = await ConstructPathStringAsync(repository, container.Id, container.CurrentParentContainerId, isDefaultPath: false);

            await repository.UpdateContainerAsync(container).ConfigureAwait(false);
        }

        // =================================================================
        // PRIVATE: UPDATE DEFINITION FLOW (Edit Screen)
        // =================================================================

        private static async Task<StorageContainer> UpdateContainerDefinitionAsync(IInventoryRepository repository, StorageContainer container)
        {
            var existingContainer = await repository.GetContainerWithTrackingByIdAsync(container.Id).ConfigureAwait(false) ??
                throw new KeyNotFoundException($"Container {container.Id} not found.");

            bool homeHasChanged = HasDefaultParentChanged(existingContainer, container);

            UpdateContainerProperties(existingContainer, container);

            if (homeHasChanged)
            {
                await HandleDefaultParentChangeAsync(repository, existingContainer, container.DefaultParentContainerId).ConfigureAwait(false);
            }

            await repository.UpdateContainerAsync(existingContainer).ConfigureAwait(false);

            return existingContainer;
        }

        private static bool HasDefaultParentChanged(StorageContainer existing, StorageContainer updated)
        {
            return existing.DefaultParentContainerId != updated.DefaultParentContainerId;
        }

        private static void UpdateContainerProperties(StorageContainer target, StorageContainer source)
        {
            target.Name = source.Name;
            target.Description = source.Description;
            target.ContainerSize = source.ContainerSize;
            target.DefaultStorageLocationId = source.DefaultStorageLocationId;
            target.DefaultParentContainerId = source.DefaultParentContainerId;
        }

        private static async Task HandleDefaultParentChangeAsync(IInventoryRepository repository, StorageContainer container, int? newDefaultParentId)
        {
            string previousDefaultPath = container.DefaultPath;

            string newDefaultPath = await ConstructPathStringAsync(repository, container.Id, newDefaultParentId, isDefaultPath: true);
            container.DefaultPath = newDefaultPath;

            if (!string.IsNullOrEmpty(previousDefaultPath))
            {
                await UpdateDescendantAsync(repository, previousDefaultPath, newDefaultPath, isDefaultPath: true, container.Id, container.DefaultStorageLocationId).ConfigureAwait(false);
            }
        }

        // =================================================================
        // PRIVATE: SHARED PATH LOGIC
        // =================================================================

        private static async Task<string> ConstructPathStringAsync(IInventoryRepository repository, int entityId, int? parentId, bool isDefaultPath)
        {
            if (IsRootContainer(parentId)) return $"/{entityId}/";

#pragma warning disable CS8629 // That is what IsRootContainer checks
            var parentContainer = await repository.GetContainerByIdAsync(parentId.Value).ConfigureAwait(false) ??

                throw new InvalidOperationException("Parent container not found.");
            string parentPath = isDefaultPath ? parentContainer.DefaultPath : parentContainer.CurrentPath;

            return $"{parentPath}{entityId}/";
        }

        private static async Task UpdateDescendantAsync(IInventoryRepository repository, string oldPrefix, string newPrefix, bool isDefaultPath, int excludedContainerId, int? newLocationId)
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

        private static void ApplyNewPathAndLocation(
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
                    container.DefaultPath = string.Concat(newPrefix, container.DefaultPath.AsSpan(oldPrefix.Length));
                    container.DefaultStorageLocationId = newLocationId;
                }
                else
                {
                    container.CurrentPath = string.Concat(newPrefix, container.CurrentPath.AsSpan(oldPrefix.Length));
                    container.CurrentStorageLocationId = newLocationId;
                }
            }

            foreach (var item in items)
            {
                if (isDefaultPath)
                {
                    item.DefaultPath = string.Concat(newPrefix, item.DefaultPath.AsSpan(oldPrefix.Length));
                    item.DefaultStorageLocationId = newLocationId;
                }
                else
                {
                    item.CurrentPath = string.Concat(newPrefix, item.CurrentPath.AsSpan(oldPrefix.Length));
                    item.CurrentStorageLocationId = newLocationId;
                }
            }
        }

        private static bool IsNewContainer(int containerId) => containerId == 0;
        private static bool IsRootContainer(int? parentId) => parentId == null;

        private static List<StorageContentDTO> MapToInitialDtos(StorageContainer container)
        {
            var childContainers = container.CurrentChildContainers
                .Select(childContainer => StorageContentFactory.Create(childContainer))
                .ToList();

            var childItems = container.CurrentItems
                .Select(childItems => StorageContentFactory.Create(childItems))
                .ToList();

            return [.. childContainers, .. childItems];
        }
    }
}

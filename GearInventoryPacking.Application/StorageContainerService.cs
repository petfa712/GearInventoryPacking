using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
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
                    updatedContainer = await CreateNewContainerAsync(unitOfWork, container).ConfigureAwait(false);
                }
                else
                {
                    updatedContainer = await UpdateContainerDefinitionAsync(unitOfWork.Repository, container).ConfigureAwait(false);
                }

                await unitOfWork.Repository.UpdateContainerTagsAsync(container.Id, tags).ConfigureAwait(false);

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                logger.LogInformation("Container {Id} ({Name}) saved.", updatedContainer.Id, updatedContainer.Name);
                return updatedContainer;
            }

            catch (DataPersistenceException ex)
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
            await using var unitOfWork = unitOfWorkFactory.Create();

            string containerName;
            try
            {
                containerName = await unitOfWork.Repository.DeleteContainerAsync(containerId).ConfigureAwait(false);
            }
            catch (StorageContainerNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-existent container ID: {containerId}.", containerId);
                throw;
            }

            try
            {
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
            catch (DataPersistenceException e)
            {
                logger.LogError(e, "Failed to delete container ID: {containerId}", containerId);
                throw new CannotDeleteContainerException(
                    $"Container {containerName} cannot be deleted because it is still referenced by one or more containers or items. Please move contents first.", e);
            }

            logger.LogInformation("Container {containerName} with ID: {containerId} successfully deleted.", containerName, containerId);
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
                    !node.CurrentPath.StartsWith(container.CurrentPath, StringComparison.Ordinal)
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

        private async Task<StorageContainer> CreateNewContainerAsync(IUnitOfWork unitOfWork, StorageContainer container)
        {
            var repository = unitOfWork.Repository;
            var savedContainer = await repository.AddContainerAsync(container).ConfigureAwait(false);

            // Unlike an item's path, a container's own id is part of its path - flush now so
            // it's assigned before GenerateAndSavePathsAsync reads container.Id.
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

            await GenerateAndSavePathsAsync(repository, container).ConfigureAwait(false);

            return savedContainer;
        }

        private async Task GenerateAndSavePathsAsync(IInventoryRepository repository, StorageContainer container)
        {
            await ApplyResolvedHomeAsync(repository, container.Id, container.DefaultParentContainerId, isDefaultPath: true,
                setPath: path => container.DefaultPath = path,
                setLocation: locationId => container.DefaultStorageLocationId = locationId).ConfigureAwait(false);
            await ApplyResolvedHomeAsync(repository, container.Id, container.CurrentParentContainerId, isDefaultPath: false,
                setPath: path => container.CurrentPath = path,
                setLocation: locationId => container.CurrentStorageLocationId = locationId).ConfigureAwait(false);

            await repository.UpdateContainerAsync(container).ConfigureAwait(false);
        }

        // Resolves a container's path and location from its parent, then applies them: the
        // path always (correctly root-level with no parent), the location only when there's
        // a parent to inherit it from - a parent container, once set, is the source of truth
        // for location, not whatever the caller passed; a root container's location isn't
        // inherited from anything, so it's left to the caller.
        private async Task ApplyResolvedHomeAsync(IInventoryRepository repository, int containerId, int? parentId, bool isDefaultPath, Action<string> setPath, Action<int?> setLocation)
        {
            var (path, locationId) = await ResolveHomeFromParentAsync(repository, containerId, parentId, isDefaultPath).ConfigureAwait(false);
            setPath(path);
            if (parentId.HasValue) setLocation(locationId);
        }

        // =================================================================
        // PRIVATE: UPDATE DEFINITION FLOW (Edit Screen)
        // =================================================================

        private async Task<StorageContainer> UpdateContainerDefinitionAsync(IInventoryRepository repository, StorageContainer container)
        {
            var existingContainer = await repository.GetContainerWithTrackingByIdAsync(container.Id).ConfigureAwait(false) ??
                throw new KeyNotFoundException($"Container {container.Id} not found.");

            bool homeHasChanged = HasDefaultHomeChanged(existingContainer, container);

            UpdateContainerProperties(existingContainer, container);

            if (homeHasChanged)
            {
                await HandleDefaultHomeChangeAsync(repository, existingContainer).ConfigureAwait(false);
            }

            await repository.UpdateContainerAsync(existingContainer).ConfigureAwait(false);

            return existingContainer;
        }

        // A container's home is its default parent container and its default location.
        // Either one changing must cascade to what lives beneath it by default.
        private static bool HasDefaultHomeChanged(StorageContainer existing, StorageContainer updated)
        {
            return existing.DefaultParentContainerId != updated.DefaultParentContainerId
                || existing.DefaultStorageLocationId != updated.DefaultStorageLocationId;
        }

        private static void UpdateContainerProperties(StorageContainer target, StorageContainer source)
        {
            target.Name = source.Name;
            target.Description = source.Description;
            target.ContainerSize = source.ContainerSize;
            target.DefaultStorageLocationId = source.DefaultStorageLocationId;
            target.DefaultParentContainerId = source.DefaultParentContainerId;
        }

        private async Task HandleDefaultHomeChangeAsync(IInventoryRepository repository, StorageContainer container)
        {
            string previousDefaultPath = container.DefaultPath;

            await ApplyResolvedHomeAsync(repository, container.Id, container.DefaultParentContainerId, isDefaultPath: true,
                setPath: path => container.DefaultPath = path,
                setLocation: locationId => container.DefaultStorageLocationId = locationId).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(previousDefaultPath))
            {
                await pathsService.UpdateDescendantPathsAsync(repository, previousDefaultPath, container.DefaultPath, isDefaultPath: true, container.DefaultStorageLocationId, container.Id).ConfigureAwait(false);
            }
        }

        // =================================================================
        // PRIVATE: SHARED PATH LOGIC
        // =================================================================

        // Resolves a container's path and location from its parent container (or, with
        // no parent, just the root-level path and no location - the caller's own
        // location is left untouched by whoever calls this, since a root container's
        // location isn't inherited from anything).
        private async Task<(string Path, int? LocationId)> ResolveHomeFromParentAsync(
            IInventoryRepository repository, int containerId, int? parentId, bool isDefaultPath)
        {
            if (IsRootContainer(parentId)) return (MaterializedPath.ForContainer(null, containerId), null);

#pragma warning disable CS8629 // That is what IsRootContainer checks
            var (parentPath, parentLocationId) = await pathsService.GetContainerHomeAsync(repository, parentId.Value, isDefaultPath).ConfigureAwait(false);

            return (MaterializedPath.ForContainer(parentPath, containerId), parentLocationId);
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

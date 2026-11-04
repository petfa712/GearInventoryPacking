using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.Extensions.Logging;
using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.Application
{
    public class InventoryMovementService(IUnitOfWorkFactory unitOfWorkFactory,
        ILogger<InventoryMovementService> logger,
        IMaterializedPathsService materializedPathsService) : IInventoryMovementService
    {
        private readonly ILogger<InventoryMovementService> logger = logger ?? throw new ArgumentNullException(nameof(logger));
        private readonly IMaterializedPathsService pathsService = materializedPathsService ?? throw new ArgumentNullException(nameof(materializedPathsService));

        public async Task MoveContentInBulkAsync(List<StorageContentDTO> content, int? targetParentId, int? targetLocationId)
        {
            var (containerIds, itemIds) = SplitContentByType(content);

            await using var unitOfWork = unitOfWorkFactory.Create();
            await using var transaction = await unitOfWork.BeginTransactionAsync().ConfigureAwait(false);

            try
            {
                var target = await ResolveTargetDestinationAsync(unitOfWork.Repository, targetParentId, targetLocationId).ConfigureAwait(false);

                if (itemIds != null && itemIds.Count > 0)
                {
                    await ProcessItemsBulkAsync(unitOfWork.Repository, itemIds, target).ConfigureAwait(false);
                }

                if (containerIds != null && containerIds.Count > 0)
                {
                    var oldPathByContainer = await ProcessContainersBulkAsync(unitOfWork.Repository, containerIds, target).ConfigureAwait(false);
                    await unitOfWork.SaveChangesAsync(); //Early save required for CascadePathUpdates
                    await CascadePathUpdatesAsync(unitOfWork.Repository, oldPathByContainer, target.LocationId).ConfigureAwait(false);
                }

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync().ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                await transaction.RollbackAsync().ConfigureAwait(false);
                logger.LogWarning(ex, "Move operation rejected due to domain rule violation. TargetParentId: {TargetParentId}", targetParentId);
                throw;
            }
            catch (KeyNotFoundException ex)
            {
                await transaction.RollbackAsync().ConfigureAwait(false);
                logger.LogWarning(ex, "Move operation rejected. Target data no longer exists.");
                throw;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync().ConfigureAwait(false);
                logger.LogError(ex, "CRITICAL: Database failure during bulk move. Transaction rolled back.");
                throw new Exception("An unexpected system error occurred while moving the items. Please try again.");
            }
        }

        public async Task MoveContentAsync(int id, InventoryContentType contentType, int? targetParentId, int? targetLocationId)
        {
            if (contentType == InventoryContentType.Container)
            {
                await MoveContainerInternalAsync(id, targetParentId, targetLocationId).ConfigureAwait(false);
            }
            else
            {
                await MoveItemInternalAsync(id, targetParentId, targetLocationId).ConfigureAwait(false);
            }
        }

        private static (List<int> ContainerIds, List<int> ItemIds) SplitContentByType(List<StorageContentDTO> content)
        {
            var containerIds = content
                .Where(content => content.ContentType == InventoryContentType.Container)
                .Select(content => content.Id)
                .ToList();
            var itemIds = content
                .Where(content => content.ContentType == InventoryContentType.Item)
                .Select(content => content.Id)
                .ToList();

            return (containerIds, itemIds);
        }

        private async Task<(StorageContainer? Parent, int? LocationId)> ResolveTargetDestinationAsync(IInventoryRepository repository, int? targetParentId, int? targetLocationId)
        {
            if (!targetParentId.HasValue)
                return (null, targetLocationId);

            var parentContainer = await pathsService.GetContainerOrThrowAsync(repository, targetParentId.Value).ConfigureAwait(false);

            return (parentContainer, parentContainer.CurrentStorageLocationId);
        }

        private static async Task ProcessItemsBulkAsync(IInventoryRepository repository, List<int> itemIds, (StorageContainer? Parent, int? LocationId) target)
        {
            var items = await repository.GetItemsWithTrackingByIdsAsync(itemIds).ConfigureAwait(false);

            foreach (var item in items)
            {
                item.CurrentContainerId = target.Parent?.Id;
                item.CurrentStorageLocationId = target.LocationId;
                item.CurrentPath = MaterializedPath.ForItem(target.Parent?.CurrentPath);
                item.CurrentContainer = null;
                item.CurrentStorageLocation = null;
            }

            repository.UpdateItemsBulk(items);
        }

        private async Task<Dictionary<StorageContainer, string>> ProcessContainersBulkAsync(IInventoryRepository repository, List<int> containerIds, (StorageContainer? Parent, int? LocationId) target)
        {
            var containers = await repository.GetContainersWithTrackingByIdsAsync(containerIds).ConfigureAwait(false);
            var oldPathByContainer = new Dictionary<StorageContainer, string>();

            foreach (var container in containers)
            {
                ValidateContainerMove(container, target.Parent);

                oldPathByContainer[container] = container.CurrentPath;

                container.CurrentParentContainerId = target.Parent?.Id;
                container.CurrentStorageLocationId = target.LocationId;
                container.CurrentPath = MaterializedPath.ForContainer(target.Parent?.CurrentPath, container.Id);

                container.CurrentParentContainer = null;
                container.CurrentStorageLocation = null;
            }

            repository.UpdateContainersBulk(containers);

            return oldPathByContainer;
        }

        private static void ValidateContainerMove(StorageContainer container, StorageContainer? targetParent)
        {
            if (targetParent == null) return;

            if (container.Id == targetParent.Id)
                throw new InvalidOperationException($"Cannot move container '{container.Name}' inside itself.");

            if (targetParent.CurrentPath.StartsWith(container.CurrentPath, StringComparison.Ordinal))
                throw new InvalidOperationException($"Circular dependency detected: Cannot move '{container.Name}' into its own descendant.");
        }

        private async Task CascadePathUpdatesAsync(IInventoryRepository repository, Dictionary<StorageContainer, string> pathChanges, int? targetLocationId)
        {
            foreach (var (container, oldPath) in pathChanges)
            {
                if (!string.IsNullOrEmpty(oldPath))
                {
                    await pathsService.UpdateDescendantPathsAsync(
                        repository,
                        oldPath,
                        container.CurrentPath,
                        isDefaultPath: false,
                        targetLocationId,
                        container.Id).ConfigureAwait(false);
                }
            }
        }

        private async Task MoveContainerInternalAsync(int containerId, int? newParentId, int? newLocationId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            await using var transaction = await unitOfWork.BeginTransactionAsync().ConfigureAwait(false);

            var repository = unitOfWork.Repository;

            var container = await repository.GetContainerWithTrackingByIdAsync(containerId).ConfigureAwait(false) ??
                throw new KeyNotFoundException($"Container {containerId} not found.");

            StorageContainer? newParentContainer = null;
            if (containerId == newParentId) throw new InvalidOperationException("Cannot move a container inside itself.");
            if (newParentId.HasValue)
            {
                newParentContainer = await pathsService.GetContainerOrThrowAsync(repository, newParentId.Value).ConfigureAwait(false);

                if (newParentContainer.CurrentPath.StartsWith(container.CurrentPath, StringComparison.Ordinal))
                    throw new InvalidOperationException("Circular dependency detected.");
            }

            string oldPathPrefix = container.CurrentPath;
            string newPath = MaterializedPath.ForContainer(newParentContainer?.CurrentPath, containerId);
            int? effectiveLocationId = LocationForContentOf(newParentContainer, newLocationId);

            container.CurrentParentContainerId = newParentId;
            container.CurrentStorageLocationId = effectiveLocationId;
            container.CurrentPath = newPath;
            container.CurrentParentContainer = null;
            container.CurrentStorageLocation = null;

            await repository.UpdateContainerAsync(container).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(oldPathPrefix))
            {
                await pathsService.UpdateDescendantPathsAsync(repository, oldPathPrefix, newPath, isDefaultPath: false, effectiveLocationId, containerId).ConfigureAwait(false);
            }

            await unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync().ConfigureAwait(false);
        }

        // Anything inside a container has that container's location, even when it has
        // none; only free-standing content takes the location the caller asked for.
        private static int? LocationForContentOf(StorageContainer? parentContainer, int? requestedLocationId)
            => parentContainer != null ? parentContainer.CurrentStorageLocationId : requestedLocationId;

        private async Task MoveItemInternalAsync(int itemId, int? newParentId, int? newLocationId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var repository = unitOfWork.Repository;

            var item = await repository.GetItemWithTrackingByIdAsync(itemId).ConfigureAwait(false) ??
                throw new KeyNotFoundException($"Item {itemId} not found.");
            StorageContainer? newParentContainer = null;

            if (newParentId.HasValue)
            {
                newParentContainer = await pathsService.GetContainerOrThrowAsync(repository, newParentId.Value).ConfigureAwait(false);
            }

            item.CurrentContainerId = newParentId;
            item.CurrentStorageLocationId = LocationForContentOf(newParentContainer, newLocationId);
            item.CurrentPath = MaterializedPath.ForItem(newParentContainer?.CurrentPath);
            item.CurrentContainer = null;
            item.CurrentStorageLocation = null;

            await repository.UpdateItemAsync(item).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }
    }
}

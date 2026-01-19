using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class InventoryMovementService(IInventoryRepository repository,
        ILogger<InventoryMovementService> logger,
        IMaterializedPathsService materializedPathsService) : IInventoryMovementService
    {
        private readonly IInventoryRepository repository = repository ?? throw new ArgumentNullException(nameof(repository));
        private readonly ILogger<InventoryMovementService> logger = logger ?? throw new ArgumentNullException(nameof(logger));
        private readonly IMaterializedPathsService pathsService = materializedPathsService ?? throw new ArgumentNullException(nameof(materializedPathsService));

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

        private async Task MoveContainerInternalAsync(int containerId, int? newParentId, int? newLocationId)
        {
            var container = await repository.GetContainerWithTrackingByIdAsync(containerId).ConfigureAwait(false) ?? 
                throw new KeyNotFoundException($"Container {containerId} not found.");

            StorageContainer? newParentContainer = null;
            if (containerId == newParentId) throw new InvalidOperationException("Cannot move a container inside itself.");
            if (newParentId.HasValue)
            {
                newParentContainer = await repository.GetContainerByIdAsync(newParentId.Value).ConfigureAwait(false);
                if (newParentContainer != null && newParentContainer.CurrentPath.StartsWith(container.CurrentPath))
                    throw new InvalidOperationException("Circular dependency detected.");
            }

            string oldPathPrefix = container.CurrentPath;
            string newPath =  ConstructPathStringAsync(containerId, newParentContainer);

            container.CurrentParentContainerId = newParentId;
            container.CurrentStorageLocationId = newParentContainer == null ? newLocationId : newParentContainer.CurrentStorageLocationId;
            container.CurrentPath = newPath;
            container.CurrentParentContainer = null;
            container.CurrentStorageLocation = null;

            await repository.UpdateContainerAsync(container).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(oldPathPrefix))
            {
                await pathsService.UpdateDescendantPathsAsync(oldPathPrefix, newPath, newLocationId, containerId).ConfigureAwait(false);
            }
        }

        private async Task MoveItemInternalAsync(int itemId, int? newParentId, int? newLocationId)
        {
            var item = await repository.GetItemWithTrackingByIdAsync(itemId).ConfigureAwait(false) ?? 
                throw new KeyNotFoundException($"Item {itemId} not found.");
            StorageContainer? newParentContainer = null;

            if (newParentId.HasValue)
            {
                newParentContainer = await repository.GetContainerByIdAsync(newParentId.Value).ConfigureAwait(false);
            }

            item.CurrentContainerId = newParentId;
            item.CurrentStorageLocationId = newParentContainer == null ? newLocationId : newParentContainer.CurrentStorageLocationId;
            item.CurrentPath = ConstructPathStringAsync(itemId, newParentContainer);
            item.CurrentContainer = null;
            item.CurrentStorageLocation = null;

            await repository.UpdateItemAsync(item).ConfigureAwait(false);
        }

#pragma warning disable CA1822 // Mark members as static
        private string ConstructPathStringAsync(int entityId, StorageContainer? parent)
#pragma warning restore CA1822 // Mark members as static
        {
            if (parent == null) return $"/{entityId}/";

            return $"{parent.CurrentPath}{entityId}/";
        }
    }
}
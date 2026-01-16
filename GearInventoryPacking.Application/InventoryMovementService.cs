using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class InventoryMovementService : IInventoryMovementService
    {
        private readonly IInventoryRepository repository;
        private readonly ILogger<InventoryMovementService> logger;
        private readonly IMaterializedPathsService pathsService;

        public InventoryMovementService(IInventoryRepository repository,
            ILogger<InventoryMovementService> logger,
            IMaterializedPathsService materializedPathsService )
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.pathsService = materializedPathsService ?? throw new ArgumentNullException(nameof(materializedPathsService));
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

        private async Task MoveContainerInternalAsync(int containerId, int? newParentId, int? newLocationId)
        {
            var container = await repository.GetContainerWithTrackingByIdAsync(containerId).ConfigureAwait(false);
            if (container == null) throw new KeyNotFoundException($"Container {containerId} not found.");

            if (containerId == newParentId) throw new InvalidOperationException("Cannot move a container inside itself.");
            if (newParentId.HasValue)
            {
                var targetParent = await repository.GetContainerByIdAsync(newParentId.Value).ConfigureAwait(false);
                if (targetParent != null && targetParent.CurrentPath.StartsWith(container.CurrentPath))
                    throw new InvalidOperationException("Circular dependency detected.");
            }

            string oldPathPrefix = container.CurrentPath;
            string newPath = await pathsService.ConstructPathStringAsync(containerId, newParentId).ConfigureAwait(false);

            container.CurrentParentContainerId = newParentId;
            container.CurrentStorageLocationId = newLocationId;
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
            var item = await repository.GetItemWithTrackingByIdAsync(itemId).ConfigureAwait(false);
            if (item == null) throw new KeyNotFoundException($"Item {itemId} not found.");

            item.CurrentContainerId = newParentId;
            item.CurrentStorageLocationId = newLocationId;
            item.CurrentPath = await pathsService.ConstructPathStringAsync(itemId, newParentId).ConfigureAwait(false);
            item.CurrentContainer = null;
            item.CurrentStorageLocation = null;

            await repository.UpdateItemAsync(item).ConfigureAwait(false);
        }
    }
}
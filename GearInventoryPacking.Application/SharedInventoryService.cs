using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.Application
{
    public class SharedInventoryService(IUnitOfWorkFactory unitOfWorkFactory) : ISharedInventoryService
    {
        public async Task<List<StorageContentDTO>> GetAllStorageContent(int parentId, InventoryContentType parentType)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            List<StorageContentDTO> result = [];
            var allContainers = await unitOfWork.Repository.GetAllContainersAsync();
            var allItems = await unitOfWork.Repository.GetAllItemsAsync();

            string targetPath = string.Empty;
            if (parentType == InventoryContentType.Container)
            {
                var target = allContainers.FirstOrDefault(c => c.Id == parentId);
                targetPath = target?.CurrentPath ?? string.Empty;
            }

            foreach (var container in allContainers)
            {
                if (parentType == InventoryContentType.Container && container.Id == parentId)
                    continue;

                if (parentType == InventoryContentType.Container && container.CurrentParentContainerId == parentId)
                    continue;

                if (parentType == InventoryContentType.Location && container.CurrentStorageLocationId == parentId)
                    continue;

                if (parentType == InventoryContentType.Container &&
                    !string.IsNullOrEmpty(targetPath) &&
                    !string.IsNullOrEmpty(container.CurrentPath) &&
                    targetPath.StartsWith(container.CurrentPath, StringComparison.Ordinal))
                {
                    continue;
                }


                result.Add(StorageContentFactory.Create(container));
            }

            foreach (var item in allItems)
            {
                if (parentType == InventoryContentType.Container && item.CurrentContainerId == parentId)
                    continue;

                if (parentType == InventoryContentType.Location && item.CurrentStorageLocationId == parentId)
                    continue;

                result.Add(StorageContentFactory.Create(item));
            }

            return result;
        }

        public async Task<List<StorageContentDTO>> GetAllGlobalInventoryAsync()
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            List<StorageContentDTO> result = [];
            var allContainers = await unitOfWork.Repository.GetAllContainersAsync();
            var allItems = await unitOfWork.Repository.GetAllItemsAsync();
            var allLocations = await unitOfWork.Repository.GetAllStorageLocationsAsync();

            result.AddRange(allContainers.Select(container => StorageContentFactory.Create(container)));
            result.AddRange(allItems.Select(item => StorageContentFactory.Create(item)));
            result.AddRange(allLocations.Select(location => StorageContentFactory.Create(location)));

            return result;
        }
    }
}

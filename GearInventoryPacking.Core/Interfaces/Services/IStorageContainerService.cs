using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageContainerService
    {
        StorageContainer CreateContainer(string name, string description = "");
        Task SaveOrUpdateContainerAsync(StorageLocation location);
        Task DeleteContainerAsync(int containerId);
        IEnumerable<StorageContentDTO> GetContentVisibleInContainer(StorageContainer container);
        Task<IEnumerable<StorageContentDTO>> GetContentMissingFromContainerAsync(StorageContainer container);
        Task<List<StorageContainer>> GetContainerListAsync();
        Task<StorageContainer> GetStorageContainerByIdAsync(int id);
        bool DoesContainerHaveContent(StorageContainer container);

        Task<bool> IsContainerNameDuplicateAsync(string name, int id);
        Task<StorageContainer> GetContainerWithContentAsync(int id);
        Task<string> GetReadablePathAsync(int containerId, bool isDefaultPath);
        Task MoveContainerAsync(int containerId, int? newParentContainerId, int? newStorageLocationId);
    }
}

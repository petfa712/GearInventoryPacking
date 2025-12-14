using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageContainerService
    {
        StorageContainer CreateContainer(string name, string description = "");
        Task SaveOrUpdateContainerAsync(StorageLocation location);
        Task DeleteContainerAsync(int containerId);
        Task<IEnumerable<StorageContentDTO>> GetItemsAndContainersCurrentlyInContainerAsync(int containerId);
        Task<IEnumerable<StorageContentDTO>> GetItemsAndContainersMissingFromContainerAsync(int containerId);
        Task<List<StorageContainer>> GetContainerListAsync();
        Task<StorageContainer> GetStorageContainerByIdAsync(int id);
        StorageContainer GetStorageContainerByName(string name);
        Task<bool> DoesContainerHaveContentAsync(int containerId);
    }
}

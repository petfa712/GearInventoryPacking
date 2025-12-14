using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using System.ComponentModel;

namespace GearInventoryPacking.Core.Interfaces.Repos
{
    public interface IInventoryRepository
    {
        Task<Item?> GetItemByIdAsync(int itemId);

        Task SaveItemAsync(Item item);

        Task<List<StorageLocation>> GetAllStorageLocationsAsync();
        Task<Item?> GetItemWithRelatedDataByIdAsync(int itemId);
        Task BulkUpdateDefaultLocationForItemInContainerAsync(int containerId, int newStorageLocationId);
        Task<StorageLocation> SaveLocationAsync(StorageLocation location);
        Task SaveContainerAsync(StorageContainer container);
        Task<string> DeleteLocationAsync(int locationId);
        Task<bool> IsLocationNameDuplicate(string locationName,int id);
        Task<StorageLocation> GetStorageLocationWithAllContentIncludedById(int id);
        Task<List<StorageContainer>> GetAllContainersAsync();
    }
}

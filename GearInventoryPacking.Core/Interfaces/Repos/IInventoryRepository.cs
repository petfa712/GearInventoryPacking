using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using System.ComponentModel;

namespace GearInventoryPacking.Core.Interfaces.Repos
{
    public interface IInventoryRepository
    {
        Task<Item?> GetItemByIdAsync(int itemId);

        Task SaveItemAsync(Item item);

        Task<List<Item>> GetItemsInContainerAsync(int containerId);

        Task<List<Item>> GetItemsInStorageLocationAsync(int locationId);

        Task<List<StorageContainer>> GetContainersInLocationAsync(int locationId);

        Task<List<Item>> GetDefaultItemsForContainerAsync(int containerId);

        Task<List<StorageLocation>> GetAllStorageLocationsAsync();
        Task<Item?> GetItemWithRelatedDataByIdAsync(int itemId);
        Task BulkUpdateDefaultLocationForItemInContainerAsync(int containerId, int newStorageLocationId);
        Task<StorageLocation> SaveLocationAsync(StorageLocation location);
        Task SaveContainerAsync(StorageContainer container);
        Task<string> DeleteLocationAsync(int locationId);
        Task<bool> IsLocationNameDuplicate(string locationName,int id);
        Task<StorageLocation> GetStorageLocationWithAllContentIncludedById(int id);
        Task<StorageLocation?> GetLocationWithContentsAsync(int locationId);
        Task<StorageLocation?> GetLocationWithMissingContentAsync(int locationId);
        Task<List<StorageContainer>> GetAllContainersAsync();
        Task<bool> HasAnyContentAsync(int locationId);
    }
}

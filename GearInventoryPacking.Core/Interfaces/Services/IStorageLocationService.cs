
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageLocationService
    {
        StorageLocation CreateLocation(string name, string description = "");
        Task DeleteLocationAsync(int locationId);
        Task GetItemsAndContainersCurrentlyInLocationAsync(int locationId);
        Task<List<StorageLocation>> GetLocationListAsync();
        Task<StorageLocation> GetStorageLocationByIdAsync(int id);
        StorageLocation GetStorageLocationByName(string name);
        Task<bool> IsLocationNameDuplicateAsync(string locationName, int id);
        Task SaveOrUpdateLocationAsync(StorageLocation location);
    }
}

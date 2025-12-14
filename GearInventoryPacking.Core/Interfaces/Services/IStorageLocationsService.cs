
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageLocationsService
    {
        StorageLocation CreateLocation(string name, string description = "");
        Task DeleteLocationAsync(int locationId);
        Task<bool> DoesLocationHaveContentAsync(int locationId);
        Task<IEnumerable<StorageContentDTO>> GetItemsAndContainersCurrentlyInLocationAsync(int locationId);
        Task<IEnumerable<StorageContentDTO>> GetItemsAndContainersMissingFromLocationAsync(int locationId);
        Task<List<StorageLocation>> GetLocationListAsync();
        Task<StorageLocation> GetStorageLocationByIdAsync(int id);
        StorageLocation GetStorageLocationByName(string name);
        Task<bool> IsLocationNameDuplicateAsync(string locationName, int id);
        Task<StorageLocation> SaveOrUpdateLocationAsync(StorageLocation location);
    }
}

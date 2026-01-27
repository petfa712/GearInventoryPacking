
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageLocationService
    {
        StorageLocation CreateLocation(string name, string description = "");
        Task DeleteLocationAsync(int locationId);
        Task<IEnumerable<StorageContentDTO>> GetContentMissingFromLocationAsync(StorageLocation location);
        Task<List<StorageLocation>> GetLocationListAsync();
        Task<StorageLocation> GetStorageLocationByIdAsync(int id);
        StorageLocation GetStorageLocationByName(string name);
        Task<bool> IsLocationNameDuplicateAsync(string locationName, int id);
        Task<StorageLocation> SaveOrUpdateLocationAsync(StorageLocation location);
        Task<List<StorageLocation>> GetFreshLocationListAsync();
        Task<bool> DoesLocationHaveContentAsync(int id);
        Task<IEnumerable<StorageContentDTO>> GetContentVisibleInLocationAsync(StorageLocation location);
    }
}

using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using Microsoft.EntityFrameworkCore.Storage;

namespace GearInventoryPacking.Core.Interfaces.Repos
{
    public interface IInventoryRepository
    {
        Task<Item?> GetItemByIdAsync(int itemId);
        Task<List<StorageLocation>> GetAllStorageLocationsAsync();
        Task<Item?> GetItemWithRelatedDataByIdAsync(int itemId);
        Task BulkUpdateDefaultLocationForItemInContainerAsync(int containerId, int newStorageLocationId);
        Task<StorageLocation> SaveLocationAsync(StorageLocation location);
        Task<string> DeleteLocationAsync(int locationId);
        Task<bool> IsLocationNameDuplicate(string locationName,int id);
        Task<StorageLocation> GetStorageLocationWithAllContentIncludedById(int id);
        Task<List<StorageContainer>> GetAllContainersAsync();
        Task UpdateItemsRangeAsync(IEnumerable<Item> items);
        Task UpdateContainersRangeAsync(IEnumerable<StorageContainer> containers);
        Task<List<Item>> GetItemDescendantsByPathAsync(string pathPrefix, bool isDefaultPath);
        Task<List<StorageContainer>> GetContainerDescendantsByPathAsync(string pathPrefix, bool isDefaultPath);
        Task<StorageContainer?> GetContainerByIdAsync(int id);
        Task<bool> IsContainerNameDuplicate(string containerName, int id);
        Task UpdateContainerAsync(StorageContainer container);
        Task<StorageContainer> GetStorageContainerWithAllContentIncludedById(int id);
        Task<StorageLocation?> GetStorageLocationLightByIdAsync(int id);
        Task<StorageContainer?> GetContainerWithTrackingByIdAsync(int id);
        void ClearTracker();
        Task<List<StorageContainer>> GetContainersByIdsAsync(List<int> ids);
        Task<string> DeleteContainerAsync(int containerId);
        Task<string> DeleteItemAsync(int itemId);
        Task<List<Item>> GetItemDescendantsWithTrackingByPathAsync(string pathPrefix, bool isDefaultPath);
        Task<List<StorageContainer>> GetContainerDescendantsWithTrackingByPathAsync(string pathPrefix, bool isDefaultPath);
        Task<List<Item>> GetAllItemsAsync();
        Task<StorageContainer> AddContainerAsync(StorageContainer container);
        Task<List<Tag>> GetAllTagsAsync();
        Task UpdateContainerTagsAsync(int containerId, IEnumerable<TagDTO> tags);
        Task<bool> IsItemNameDuplicate(string itemName, int id);
        Task<Item> AddItemAsync(Item item);
        Task UpdateItemAsync(Item item);
        Task<Item?> GetItemWithTrackingByIdAsync(int id);
        Task UpdateItemTagsAsync(int itemId, IEnumerable<TagDTO> tags);
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task SaveChangesAsync();
        Task<string> CreateTemporaryBackupAsync();
        Task ReplaceDatabaseFileAsync(string sourcePath);
        Task<bool> ValidateDatabaseSchemaAsync(string filePath);
        Task<bool> DoesLocationHaveContentAsync(int id);
        Task<bool> DoesContainerHaveContent(int id);
        Task<Dictionary<int, string>> GetContainerNamesByIdsAsync(IEnumerable<int> ids);
        Task<Dictionary<int, string>> GetLocationNamesByIdsAsync(IEnumerable<int> ids);
        Task<string?> GetLocationNameByIdAsync(int? id);
<<<<<<< Updated upstream
=======
        Task<Tag> GetTagByIdAsync(int id);
        Task<List<StorageContainer>> GetContainersByTagAsync(int tagId);
        Task<List<Item>> GetItemsByTagAsync(int tagId);
        Task<int> RemoveContainerTagAsync(int tagId, int containerId);
        Task<int> RemoveItemTagAsync(int tagId, int itemId);
        Task AddTagsBulkAsync(int tagId, IEnumerable<int> itemIds, IEnumerable<int> containerIds);
        Task<List<Item>> GetItemsWithTrackingByIdsAsync(List<int> ids);
        void UpdateItemsBulk(IEnumerable<Item> items);
        Task<List<StorageContainer>> GetContainersWithTrackingByIdsAsync(IEnumerable<int> ids);
        void UpdateContainersBulk(IEnumerable<StorageContainer> containers);
>>>>>>> Stashed changes
    }
}

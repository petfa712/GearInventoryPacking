using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Interfaces
{
    public interface IItemService
    {
        Task DeleteItemAsync(int itemId);
        Task<List<Item>> GetAllItemsAsync();
        Task<List<TagDTO>> GetAllTagsAsync();
        Task<Item> GetItemByIdAsync(int id);
        Task<string> GetReadableCurrentPathAsync(Item item);
        Task<string> GetReadableDefaultPathAsync(Item item);
        Task<bool> IsItemNameDuplicateAsync(string name, int id);
        Task MoveItemAsync(int itemId, int? newParentContainerId, int? newStorageLocationId);
        Task<Item> SaveOrUpdateItemAsync(Item item, IEnumerable<TagDTO> tags);
    }
}
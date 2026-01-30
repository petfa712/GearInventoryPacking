using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IItemService
    {
        Task DeleteItemAsync(int itemId);
        Task<List<Item>> GetAllItemsAsync();
        Task<List<TagDTO>> GetAllTagsAsync();
        Task<Item> GetItemByIdAsync(int id);
        Task<List<PathNode>> GetReadableCurrentPathAsync(Item item);
        Task<List<PathNode>> GetReadableDefaultPathAsync(Item item);
        Task<bool> IsItemNameDuplicateAsync(string name, int id);
        Task<Item> SaveOrUpdateItemAsync(Item item, IEnumerable<TagDTO> tags);
    }
}
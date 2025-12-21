using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Interfaces
{
    public interface IItemService
    {
        Task DeleteItemAsync(int itemId);
        Task<Item> GetItemByIdAsync(int id);
    }
}
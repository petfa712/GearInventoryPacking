
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class ItemService : IItemService
    {
        private readonly IInventoryRepository repository;
        private readonly ILogger<ItemService> logger;

        public ItemService(IInventoryRepository repository, ILogger<ItemService> logger)
        {
            this.repository = repository;
            this.logger = logger;
        }


        // =================================================================
        // PUBLIC API: WRITE OPERATIONS
        // =================================================================
        public async Task DeleteItemAsync(int itemId)
        {
            try
            {
                var containerName = await repository
                .DeleteItemAsync(itemId)
                .ConfigureAwait(false);

                logger.LogWarning($"Item {containerName} with ID: {itemId} successfully deleted.");
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, $"Attempted to delete non-exsisten item ID:{itemId}.");
                throw;
            }
            catch (CannotDeleteLocationException e)
            {
                logger.LogError(e, $"Failed to delete item ID: {itemId}");
                throw;
            }
        }

        // =================================================================
        // PUBLIC API: READ OPERATIONS
        // =================================================================

        public async Task<List<Item>> GetAllItemsAsync()
        {
            return await repository.GetAllItemsAsync();
        }

        public async Task<Item> GetItemByIdAsync(int id)
        {
            var item = await repository.GetItemByIdAsync(id).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Item with ID {id} not found.");
            return item;
        }
    }
}

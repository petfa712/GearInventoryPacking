
using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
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
        private readonly IMaterializedPathsService pathsService;

        public ItemService(IInventoryRepository repository, ILogger<ItemService> logger, IMaterializedPathsService materializedPathsService)
        {
            this.repository = repository;
            this.logger = logger;
            pathsService = materializedPathsService;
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

        public async Task<List<TagDTO>> GetAllTagsAsync()
        {
            var tags = await repository.GetAllTagsAsync();

            return tags.Select(t => TagFactory.Create(t)).ToList();
        }

        public async Task<string> GetReadableCurrentPathAsync(Item item)
        {
            if (item == null) throw new ArgumentNullException("GetReadableCurrentPathAsync called with null container.");

            return await pathsService.GetReadablePathAsync(item.CurrentStorageLocationId, item.CurrentPath, item.Id);
        }

        public async Task<string> GetReadableDefaultPathAsync(Item item)
        {
            if (item == null) throw new ArgumentNullException("GetReadableCurrentPathAsync called with null container.");

            return await pathsService.GetReadablePathAsync(item.DefaultStorageLocationId, item.DefaultPath, item.Id);
        }

        public async Task<bool> IsItemNameDuplicateAsync(string name, int id)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return await repository.IsItemNameDuplicate(name, id).ConfigureAwait(false);
        }
    }
}

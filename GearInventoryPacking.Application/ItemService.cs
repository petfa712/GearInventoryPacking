
using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using GearInventoryPacking.Core.Domain;

namespace GearInventoryPacking.Application
{
    public class ItemService(IInventoryRepository repository, ILogger<ItemService> logger, IMaterializedPathsService materializedPathsService) : IItemService
    {
        private readonly IInventoryRepository repository = repository;
        private readonly ILogger<ItemService> logger = logger;
        private readonly IMaterializedPathsService pathsService = materializedPathsService;

        // =================================================================
        // PUBLIC API: WRITE OPERATIONS
        // =================================================================
        public async Task<Item> SaveOrUpdateItemAsync(Item item, IEnumerable<TagDTO> tags)
        {
            if (string.IsNullOrWhiteSpace(item.Name))
                throw new ArgumentException("Item name is required.");

            using var transaction = await repository.BeginTransactionAsync();
            try
            {
                Item updatedItem;
                if (IsNewItem(item.Id))
                {
                    updatedItem = await CreateNewItemAsync(item).ConfigureAwait(false);
                }
                else
                {
                    updatedItem = await UpdateItemDefinitionAsync(item).ConfigureAwait(false);
                }

                await repository.UpdateItemTagsAsync(item.Id, tags).ConfigureAwait(false);

                await repository.SaveChangesAsync();
                await transaction.CommitAsync();
                return updatedItem;
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Database failure while saving item {Id}. Transaction rolled back.", item.Id);
                throw;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                logger.LogError(ex, "Unexpected error saving item {Id}. Transaction rolled back.", item.Id);
                throw;
            }
        }

        public async Task DeleteItemAsync(int itemId)
        {
            try
            {
                var containerName = await repository
                .DeleteItemAsync(itemId)
                .ConfigureAwait(false);

                logger.LogWarning("Item {containerName} with ID: {itemId} successfully deleted.", containerName, itemId);
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-exsisten item ID:{itemId}.", itemId);
                throw;
            }
            catch (CannotDeleteLocationException e)
            {
                logger.LogError(e, "Failed to delete item ID: {itemId}", itemId);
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

        public async Task<List<PathNode>> GetReadableCurrentPathAsync(Item item)
        {
            ArgumentNullException.ThrowIfNull(item);

            return await pathsService.GetReadablePathNodesAsync(item.CurrentStorageLocationId, item.CurrentPath, item.Id);
        }

        public async Task<List<PathNode>> GetReadableDefaultPathAsync(Item item)
        {
            ArgumentNullException.ThrowIfNull(item);

            return await pathsService.GetReadablePathNodesAsync(item.DefaultStorageLocationId, item.DefaultPath, item.Id);
        }

        public async Task<bool> IsItemNameDuplicateAsync(string name, int id)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return await repository.IsItemNameDuplicate(name, id).ConfigureAwait(false);
        }

        //============================
        //Private methods
        //============================
        private static bool IsNewItem(int itemId) => itemId == 0;
        private static bool IsFreeStanding(int? parentId) => parentId == null;


        private async Task<Item> CreateNewItemAsync(Item item)
        {
            var savedItem = await repository.AddItemAsync(item).ConfigureAwait(false);

            await GenerateAndSavePathsAsync(item).ConfigureAwait(false);

            return savedItem;
        }

        private async Task GenerateAndSavePathsAsync(Item item)
        {
            item.DefaultPath = await ConstructPathStringAsync(item.Id, item.DefaultContainerId, isDefaultPath: true);
            item.CurrentPath = await ConstructPathStringAsync(item.Id, item.CurrentContainerId, isDefaultPath: false);

            await repository.UpdateItemAsync(item).ConfigureAwait(false);
        }

        private async Task<string> ConstructPathStringAsync(int entityId, int? parentId, bool isDefaultPath)
        {
            if (IsFreeStanding(parentId)) return $"/{entityId}/";

#pragma warning disable CS8629 // That is what IsFreeStanding checks
            var parentContainer = await repository.GetContainerByIdAsync(parentId.Value).ConfigureAwait(false) ?? 
                throw new InvalidOperationException("Parent container not found.");

            string parentPath = isDefaultPath ? parentContainer.DefaultPath : parentContainer.CurrentPath;

            return $"{parentPath}{entityId}/";
        }

        private async Task<Item> UpdateItemDefinitionAsync(Item item)
        {
            var existingItem = await repository.GetItemWithTrackingByIdAsync(item.Id).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Item {item.Id} not found.");
            bool homeHasChanged = HasDefaultParentChanged(existingItem, item);

            UpdateItemProperties(existingItem, item);

            if (homeHasChanged)
            {
                existingItem.DefaultPath = await ConstructPathStringAsync(item.Id, item.DefaultContainerId, isDefaultPath: true);
            }

            await repository.UpdateItemAsync(existingItem).ConfigureAwait(false);

            return existingItem;
        }

#pragma warning disable CA1822 // Mark members as static
        private bool HasDefaultParentChanged(Item existing, Item updated)
        {
            return existing.DefaultContainerId != updated.DefaultContainerId;
        }

        private void UpdateItemProperties(Item target, Item source)
        {
            target.Name = source.Name;
            target.Description = source.Description;
            target.WeightGrams = source.WeightGrams;
            target.Amount = source.Amount;
            target.DefaultStorageLocationId = source.DefaultStorageLocationId;
            target.DefaultContainerId = source.DefaultContainerId;
        }
    }
}

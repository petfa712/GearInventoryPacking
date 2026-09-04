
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
    public class ItemService(IUnitOfWorkFactory unitOfWorkFactory, ILogger<ItemService> logger, IMaterializedPathsService materializedPathsService) : IItemService
    {
        private readonly ILogger<ItemService> logger = logger;
        private readonly IMaterializedPathsService pathsService = materializedPathsService;

        // =================================================================
        // PUBLIC API: WRITE OPERATIONS
        // =================================================================
        public async Task<Item> SaveOrUpdateItemAsync(Item item, IEnumerable<TagDTO> tags)
        {
            if (string.IsNullOrWhiteSpace(item.Name))
                throw new ArgumentException("Item name is required.");

            await using var unitOfWork = unitOfWorkFactory.Create();
            await using var transaction = await unitOfWork.BeginTransactionAsync();
            try
            {
                Item updatedItem;
                if (IsNewItem(item.Id))
                {
                    updatedItem = await CreateNewItemAsync(unitOfWork.Repository, item).ConfigureAwait(false);
                }
                else
                {
                    updatedItem = await UpdateItemDefinitionAsync(unitOfWork.Repository, item).ConfigureAwait(false);
                }

                await unitOfWork.Repository.UpdateItemTagsAsync(item.Id, tags).ConfigureAwait(false);

                await unitOfWork.SaveChangesAsync();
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
                await using var unitOfWork = unitOfWorkFactory.Create();
                var containerName = await unitOfWork.Repository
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
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.GetAllItemsAsync();
        }

        public async Task<Item> GetItemByIdAsync(int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var item = await unitOfWork.Repository.GetItemByIdAsync(id).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Item with ID {id} not found.");
            return item;
        }

        public async Task<List<TagDTO>> GetAllTagsAsync()
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var tags = await unitOfWork.Repository.GetAllTagsAsync();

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

            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.IsItemNameDuplicate(name, id).ConfigureAwait(false);
        }

        //============================
        //Private methods
        //============================
        private static bool IsNewItem(int itemId) => itemId == 0;
        private static bool IsFreeStanding(int? parentId) => parentId == null;


        private async Task<Item> CreateNewItemAsync(IInventoryRepository repository, Item item)
        {
            var savedItem = await repository.AddItemAsync(item).ConfigureAwait(false);

            await GenerateAndSavePathsAsync(repository, item).ConfigureAwait(false);

            return savedItem;
        }

        private async Task GenerateAndSavePathsAsync(IInventoryRepository repository, Item item)
        {
            item.DefaultPath = await ConstructPathStringAsync(repository, item.Id, item.DefaultContainerId, isDefaultPath: true);
            item.CurrentPath = await ConstructPathStringAsync(repository, item.Id, item.CurrentContainerId, isDefaultPath: false);

            await repository.UpdateItemAsync(item).ConfigureAwait(false);
        }

        private async Task<string> ConstructPathStringAsync(IInventoryRepository repository, int entityId, int? parentId, bool isDefaultPath)
        {
            if (IsFreeStanding(parentId)) return $"/{entityId}/";

#pragma warning disable CS8629 // That is what IsFreeStanding checks
            var parentContainer = await repository.GetContainerByIdAsync(parentId.Value).ConfigureAwait(false) ??
                throw new InvalidOperationException("Parent container not found.");

            string parentPath = isDefaultPath ? parentContainer.DefaultPath : parentContainer.CurrentPath;

            return $"{parentPath}{entityId}/";
        }

        private async Task<Item> UpdateItemDefinitionAsync(IInventoryRepository repository, Item item)
        {
            var existingItem = await repository.GetItemWithTrackingByIdAsync(item.Id).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Item {item.Id} not found.");
            bool homeHasChanged = HasDefaultParentChanged(existingItem, item);

            UpdateItemProperties(existingItem, item);

            if (homeHasChanged)
            {
                existingItem.DefaultPath = await ConstructPathStringAsync(repository, item.Id, item.DefaultContainerId, isDefaultPath: true);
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

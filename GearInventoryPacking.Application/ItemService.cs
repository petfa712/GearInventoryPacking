
using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Helpers;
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
            catch (ItemNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-existent item ID:{itemId}.", itemId);
                throw;
            }
            catch (CannotDeleteItemException e)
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
            var (defaultPath, defaultContainerLocationId) = await ResolveHomeFromContainerAsync(repository, item.DefaultContainerId, isDefaultPath: true);
            var (currentPath, currentContainerLocationId) = await ResolveHomeFromContainerAsync(repository, item.CurrentContainerId, isDefaultPath: false);

            item.DefaultPath = defaultPath;
            item.CurrentPath = currentPath;

            // Anything inside a container shares that container's location - a
            // container, once set, is the source of truth, not whatever the caller passed.
            if (item.DefaultContainerId.HasValue) item.DefaultStorageLocationId = defaultContainerLocationId;
            if (item.CurrentContainerId.HasValue) item.CurrentStorageLocationId = currentContainerLocationId;

            await repository.UpdateItemAsync(item).ConfigureAwait(false);
        }

        // Resolves an item's path and location from the container it sits in (or, for a
        // free-standing item, just the empty path and no location - the caller's own
        // location is left untouched by whoever calls this, since a free-standing
        // item's location isn't inherited from anything).
        private async Task<(string Path, int? LocationId)> ResolveHomeFromContainerAsync(IInventoryRepository repository, int? containerId, bool isDefaultPath)
        {
            if (IsFreeStanding(containerId)) return (MaterializedPath.ForItem(null), null);

#pragma warning disable CS8629 // That is what IsFreeStanding checks
            var (containerPath, containerLocationId) = await pathsService.GetContainerHomeAsync(repository, containerId.Value, isDefaultPath).ConfigureAwait(false);

            return (MaterializedPath.ForItem(containerPath), containerLocationId);
        }

        private async Task<Item> UpdateItemDefinitionAsync(IInventoryRepository repository, Item item)
        {
            var existingItem = await repository.GetItemWithTrackingByIdAsync(item.Id).ConfigureAwait(false) ?? throw new KeyNotFoundException($"Item {item.Id} not found.");

            UpdateItemProperties(existingItem, item);

            // Always re-derive the path (correctly empty when existingItem.DefaultContainerId
            // is now null) rather than gating on "did the container change" - an item has no
            // descendants, so there's no cascade cost to avoid, and this also corrects a
            // caller that changed the location without changing the container. The location
            // is only overridden when there's a container to inherit it from; a free-standing
            // item keeps whatever location UpdateItemProperties already copied from the caller.
            var (defaultPath, containerLocationId) = await ResolveHomeFromContainerAsync(repository, existingItem.DefaultContainerId, isDefaultPath: true);
            existingItem.DefaultPath = defaultPath;
            if (existingItem.DefaultContainerId.HasValue)
            {
                existingItem.DefaultStorageLocationId = containerLocationId;
            }

            await repository.UpdateItemAsync(existingItem).ConfigureAwait(false);

            return existingItem;
        }

        private static void UpdateItemProperties(Item target, Item source)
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


using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Interfaces.Repos;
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
                    updatedItem = await CreateNewItemAsync(unitOfWork, item).ConfigureAwait(false);
                }
                else
                {
                    updatedItem = await UpdateItemDefinitionAsync(unitOfWork.Repository, item).ConfigureAwait(false);
                }

                await unitOfWork.Repository.UpdateItemTagsAsync(item.Id, tags).ConfigureAwait(false);

                await unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                logger.LogInformation("Item {Id} ({Name}) saved.", updatedItem.Id, updatedItem.Name);
                return updatedItem;
            }
            catch (DataPersistenceException ex)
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
            await using var unitOfWork = unitOfWorkFactory.Create();

            string itemName;
            try
            {
                itemName = await unitOfWork.Repository.DeleteItemAsync(itemId).ConfigureAwait(false);
            }
            catch (ItemNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-existent item ID:{itemId}.", itemId);
                throw;
            }

            try
            {
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
            catch (DataPersistenceException e)
            {
                logger.LogError(e, "Failed to delete item ID: {itemId}", itemId);
                throw new CannotDeleteItemException(
                    $"Database error deleting item {itemName}. Likely due to foreign key constraint.", e);
            }

            logger.LogWarning("Item {itemName} with ID: {itemId} successfully deleted.", itemName, itemId);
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


        private async Task<Item> CreateNewItemAsync(IUnitOfWork unitOfWork, Item item)
        {
            var savedItem = await unitOfWork.Repository.AddItemAsync(item).ConfigureAwait(false);

            await AssignHomePathsAsync(unitOfWork.Repository, item).ConfigureAwait(false);

            // Flush now so item.Id is assigned before the tag links reference it.
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

            return savedItem;
        }

        // The item is already tracked (AddItemAsync just staged it), so setting its
        // properties is enough - EF picks the change up without a separate Update() call,
        // which would fail anyway while the item's key is still a pre-save temporary value.
        private async Task AssignHomePathsAsync(IInventoryRepository repository, Item item)
        {
            await ApplyResolvedHomeAsync(repository, item.DefaultContainerId, isDefaultPath: true,
                setPath: path => item.DefaultPath = path,
                setLocation: locationId => item.DefaultStorageLocationId = locationId).ConfigureAwait(false);
            await ApplyResolvedHomeAsync(repository, item.CurrentContainerId, isDefaultPath: false,
                setPath: path => item.CurrentPath = path,
                setLocation: locationId => item.CurrentStorageLocationId = locationId).ConfigureAwait(false);
        }

        // Resolves an item's path and location from the container it sits in, then applies
        // them: the path always (correctly empty for a free-standing item), the location
        // only when there's a container to inherit it from - a container, once set, is the
        // source of truth for location, not whatever the caller passed; a free-standing
        // item's location isn't inherited from anything, so it's left to the caller.
        private async Task ApplyResolvedHomeAsync(IInventoryRepository repository, int? containerId, bool isDefaultPath, Action<string> setPath, Action<int?> setLocation)
        {
            var (path, locationId) = await ResolveHomeFromContainerAsync(repository, containerId, isDefaultPath).ConfigureAwait(false);
            setPath(path);
            if (containerId.HasValue) setLocation(locationId);
        }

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

            // Always re-derive the default path/location rather than gating on "did the
            // container change" - an item has no descendants, so there's no cascade cost to
            // avoid, and this also corrects a caller that changed the location without
            // changing the container.
            await ApplyResolvedHomeAsync(repository, existingItem.DefaultContainerId, isDefaultPath: true,
                setPath: path => existingItem.DefaultPath = path,
                setLocation: locationId => existingItem.DefaultStorageLocationId = locationId).ConfigureAwait(false);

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

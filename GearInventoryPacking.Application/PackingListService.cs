using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class PackingListService(
        IUnitOfWorkFactory unitOfWorkFactory,
        IInventoryMovementService movementService,
        ILogger<PackingListService> logger) : IPackingListService
    {
        private readonly ILogger<PackingListService> logger = logger;

        // =================================================================
        // LISTS AND TEMPLATES
        // =================================================================
        public async Task<List<PackingList>> GetAllPackingListsAsync()
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.PackingRepository.GetAllPackingListsAsync().ConfigureAwait(false);
        }

        public async Task<PackingList> GetPackingListByIdAsync(int packingListId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.PackingRepository.GetPackingListByIdAsync(packingListId).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Packing list with ID {packingListId} not found.");
        }

        public async Task<PackingList> CreatePackingListAsync(string name, PackingListStatus status)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Packing list name is required.");

            await using var unitOfWork = unitOfWorkFactory.Create();
            var list = await unitOfWork.PackingRepository.AddPackingListAsync(new PackingList(name, status)).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

            logger.LogInformation("Packing list {Id} ({Name}) created.", list.Id, list.Name);
            return list;
        }

        // Templates are copied into new lists as snapshots: new rows under the new
        // PackingListId, inventory links kept but DisplayName re-copied from the
        // current Item name. Later template edits never affect lists already created
        // from it, because nothing but the initial values is shared.
        public async Task<PackingList> CreatePackingListFromTemplateAsync(int templateId, string newListName)
        {
            if (string.IsNullOrWhiteSpace(newListName))
                throw new ArgumentException("Packing list name is required.");

            await using var unitOfWork = unitOfWorkFactory.Create();
            await using var transaction = await unitOfWork.BeginTransactionAsync().ConfigureAwait(false);
            try
            {
                var template = await unitOfWork.PackingRepository.GetPackingListByIdAsync(templateId).ConfigureAwait(false)
                    ?? throw new PackingListNotFoundException($"Packing list template with ID {templateId} not found.");

                var newList = await unitOfWork.PackingRepository.AddPackingListAsync(
                    new PackingList(newListName, PackingListStatus.Draft)).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                var containerIdMap = await CopyContainersAsync(unitOfWork, template.Containers, newList.Id).ConfigureAwait(false);
                await CopyEntriesAsync(unitOfWork, template.Entries, newList.Id, containerIdMap).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                await transaction.CommitAsync().ConfigureAwait(false);

                logger.LogInformation("Packing list {Id} ({Name}) created from template {TemplateId}.", newList.Id, newList.Name, templateId);
                return newList;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync().ConfigureAwait(false);
                logger.LogError(ex, "Failed to create packing list from template {TemplateId}. Transaction rolled back.", templateId);
                throw;
            }
        }

        // Drives a list through Gathering -> Packing -> Returning -> Completed as the
        // owner finishes each step. BeginGatheringAsync is the one transition with its
        // own extra data (the packing spot), so it stays its own method.
        public async Task AdvanceStatusAsync(int packingListId, PackingListStatus newStatus)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            var list = await unitOfWork.PackingRepository.GetPackingListWithTrackingByIdAsync(packingListId).ConfigureAwait(false)
                ?? throw new PackingListNotFoundException($"Packing list with ID {packingListId} not found.");

            list.Status = newStatus;
            await unitOfWork.PackingRepository.UpdatePackingListAsync(list).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        public async Task DeletePackingListAsync(int packingListId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            string listName;
            try
            {
                listName = await unitOfWork.PackingRepository.DeletePackingListAsync(packingListId).ConfigureAwait(false);
            }
            catch (PackingListNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-existent packing list ID:{packingListId}.", packingListId);
                throw;
            }

            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            logger.LogInformation("Packing list {listName} with ID: {packingListId} deleted.", listName, packingListId);
        }

        // Parents must exist before their children can reference them, so template
        // containers are walked shallowest-path-first - MaterializedPath guarantees a
        // parent's path is always strictly shorter than any of its descendants'.
        private static async Task<Dictionary<int, PackingContainer>> CopyContainersAsync(
            IUnitOfWork unitOfWork, IEnumerable<PackingContainer> templateContainers, int newListId)
        {
            var containerIdMap = new Dictionary<int, PackingContainer>();

            foreach (var templateContainer in templateContainers.OrderBy(container => container.Path.Length))
            {
                var newParent = templateContainer.ParentPackingContainerId.HasValue
                    ? containerIdMap[templateContainer.ParentPackingContainerId.Value]
                    : null;

                var newContainer = await unitOfWork.PackingRepository.AddContainerAsync(
                    new PackingContainer(newListId, templateContainer.DisplayName, newParent?.Id, templateContainer.StorageContainerId)).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                newContainer.Path = MaterializedPath.ForContainer(newParent?.Path, newContainer.Id);
                await unitOfWork.PackingRepository.UpdateContainerAsync(newContainer).ConfigureAwait(false);

                containerIdMap[templateContainer.Id] = newContainer;
            }

            return containerIdMap;
        }

        private static async Task CopyEntriesAsync(
            IUnitOfWork unitOfWork, IEnumerable<PackingListEntry> templateEntries, int newListId, Dictionary<int, PackingContainer> containerIdMap)
        {
            foreach (var templateEntry in templateEntries)
            {
                var displayName = templateEntry.InventoryItemId.HasValue
                    ? await ResolveCurrentItemNameAsync(unitOfWork, templateEntry.InventoryItemId.Value, templateEntry.DisplayName).ConfigureAwait(false)
                    : templateEntry.DisplayName;

                var newContainerId = templateEntry.PackingContainerId.HasValue
                    ? containerIdMap[templateEntry.PackingContainerId.Value].Id
                    : (int?)null;

                var newEntry = new PackingListEntry(newListId, displayName, templateEntry.Quantity, templateEntry.InventoryItemId)
                {
                    PackingContainerId = newContainerId
                };

                await unitOfWork.PackingRepository.AddEntryAsync(newEntry).ConfigureAwait(false);
            }
        }

        // A link surviving only because of the template's own stale text is exactly
        // the "keep as name only" fallback HANDOFF.md asks for when a link is broken.
        private static async Task<string> ResolveCurrentItemNameAsync(IUnitOfWork unitOfWork, int inventoryItemId, string fallbackName)
        {
            var currentItem = await unitOfWork.Repository.GetItemByIdAsync(inventoryItemId).ConfigureAwait(false);
            return currentItem?.Name ?? fallbackName;
        }

        // =================================================================
        // STEP 1: SELECT
        // =================================================================

        // Saving step 1 makes the list's entries match the selection exactly. Entries that
        // stay selected are kept as they are, so re-opening Select mid-trip never resets
        // their gathered/packed progress.
        public async Task ReplaceEntriesAsync(int packingListId, IEnumerable<PackingEntrySelectionDTO> selectedEntries)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            var deselectedEntries = await unitOfWork.PackingRepository.GetEntriesWithTrackingByPackingListIdAsync(packingListId).ConfigureAwait(false);
            var newEntries = new List<PackingListEntry>();

            foreach (var selection in selectedEntries)
            {
                var existingEntry = deselectedEntries.FirstOrDefault(entry => IsSameSelection(entry, selection));
                if (existingEntry != null)
                {
                    deselectedEntries.Remove(existingEntry);
                    continue;
                }

                newEntries.Add(new PackingListEntry(packingListId, selection.DisplayName, selection.Quantity, selection.InventoryItemId));
            }

            await unitOfWork.PackingRepository.RemoveEntriesRangeAsync(deselectedEntries).ConfigureAwait(false);
            await unitOfWork.PackingRepository.AddEntriesRangeAsync(newEntries).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Inventory entries are identified by their item, packing-only entries by name.
        private static bool IsSameSelection(PackingListEntry entry, PackingEntrySelectionDTO selection)
            => selection.InventoryItemId.HasValue
                ? entry.InventoryItemId == selection.InventoryItemId
                : entry.InventoryItemId == null && entry.DisplayName == selection.DisplayName;

        // =================================================================
        // STEP 2: GATHER
        // =================================================================
        public async Task BeginGatheringAsync(int packingListId, int packingSpotLocationId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            _ = await unitOfWork.Repository.GetStorageLocationLightByIdAsync(packingSpotLocationId).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Storage location with ID {packingSpotLocationId} not found.");

            var list = await unitOfWork.PackingRepository.GetPackingListWithTrackingByIdAsync(packingListId).ConfigureAwait(false)
                ?? throw new PackingListNotFoundException($"Packing list with ID {packingListId} not found.");

            list.PackingSpotLocationId = packingSpotLocationId;
            list.Status = PackingListStatus.Gathering;
            await unitOfWork.PackingRepository.UpdatePackingListAsync(list).ConfigureAwait(false);

            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Packing-only entries (no InventoryItemId) never appear in the Gather view, so
        // marking one gathered is a caller error, not a state this method tolerates.
        public async Task MarkEntryGatheredAsync(int entryId)
        {
            int inventoryItemId;
            int packingSpotLocationId;

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                var entry = await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                    ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

                if (entry.InventoryItemId == null)
                    throw new InvalidOperationException("Packing-only entries have nothing to gather.");

                var list = await unitOfWork.PackingRepository.GetPackingListWithTrackingByIdAsync(entry.PackingListId).ConfigureAwait(false)
                    ?? throw new PackingListNotFoundException($"Packing list with ID {entry.PackingListId} not found.");

                packingSpotLocationId = list.PackingSpotLocationId
                    ?? throw new InvalidOperationException("Gathering hasn't started for this list yet - no packing spot is set.");

                inventoryItemId = entry.InventoryItemId.Value;
            }

            // The physical move runs before the entry is marked Gathered, so a failure
            // here never leaves the entry claiming to be gathered when it isn't.
            await movementService.MoveContentAsync(inventoryItemId, InventoryContentType.Item, null, packingSpotLocationId).ConfigureAwait(false);

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                var entry = await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                    ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

                entry.Status = PackingEntryStatus.Gathered;
                await unitOfWork.PackingRepository.UpdateEntryAsync(entry).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
        }

        // =================================================================
        // STEP 3: PACK
        // =================================================================
        public async Task<PackingContainer> AddPackingContainerAsync(int packingListId, string displayName, int? parentPackingContainerId, int? storageContainerId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            await using var transaction = await unitOfWork.BeginTransactionAsync().ConfigureAwait(false);
            try
            {
                string? parentPath = null;
                if (parentPackingContainerId.HasValue)
                {
                    var parent = await unitOfWork.PackingRepository.GetContainerWithTrackingByIdAsync(parentPackingContainerId.Value).ConfigureAwait(false)
                        ?? throw new PackingContainerNotFoundException($"Packing container with ID {parentPackingContainerId} not found.");
                    if (parent.PackingListId != packingListId)
                        throw new InvalidOperationException($"Packing container {parentPackingContainerId} belongs to a different packing list.");
                    parentPath = parent.Path;
                }

                var container = await unitOfWork.PackingRepository.AddContainerAsync(
                    new PackingContainer(packingListId, displayName, parentPackingContainerId, storageContainerId)).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                container.Path = MaterializedPath.ForContainer(parentPath, container.Id);
                await unitOfWork.PackingRepository.UpdateContainerAsync(container).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);

                await transaction.CommitAsync().ConfigureAwait(false);
                return container;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync().ConfigureAwait(false);
                logger.LogError(ex, "Failed to add packing container to list {packingListId}. Transaction rolled back.", packingListId);
                throw;
            }
        }

        // Packing into a container linked to real inventory moves the entry's item into
        // that real StorageContainer. Packing into a packing-only bag resolves up to the
        // nearest inventory-linked bag above it; with none anywhere above it, there's
        // nothing real to move the item into, so it's left wherever it already is.
        public async Task PackEntryIntoContainerAsync(int entryId, int packingContainerId)
        {
            int? inventoryItemId;
            int? resolvedStorageContainerId;

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                var entry = await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                    ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

                var container = await unitOfWork.PackingRepository.GetContainerWithTrackingByIdAsync(packingContainerId).ConfigureAwait(false)
                    ?? throw new PackingContainerNotFoundException($"Packing container with ID {packingContainerId} not found.");

                if (container.PackingListId != entry.PackingListId)
                    throw new InvalidOperationException($"Packing container {packingContainerId} belongs to a different packing list than entry {entryId}.");

                inventoryItemId = entry.InventoryItemId;
                resolvedStorageContainerId = await ResolveInventoryContainerIdAsync(unitOfWork, container).ConfigureAwait(false);
            }

            // The physical move runs before the entry is marked Packed, so a failure
            // here never leaves the entry claiming to be packed when it isn't.
            if (inventoryItemId.HasValue && resolvedStorageContainerId.HasValue)
            {
                await movementService.MoveContentAsync(inventoryItemId.Value, InventoryContentType.Item, resolvedStorageContainerId.Value, null).ConfigureAwait(false);
            }

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                var entry = await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                    ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

                entry.PackingContainerId = packingContainerId;
                entry.Status = PackingEntryStatus.Packed;
                await unitOfWork.PackingRepository.UpdateEntryAsync(entry).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
        }

        private static async Task<int?> ResolveInventoryContainerIdAsync(IUnitOfWork unitOfWork, PackingContainer container)
        {
            var current = container;
            while (current.StorageContainerId == null && current.ParentPackingContainerId.HasValue)
            {
                current = await unitOfWork.PackingRepository.GetContainerWithTrackingByIdAsync(current.ParentPackingContainerId.Value).ConfigureAwait(false)
                    ?? throw new PackingContainerNotFoundException($"Packing container with ID {current.ParentPackingContainerId} not found.");
            }

            return current.StorageContainerId;
        }

        // Removing an entry only ever affects this one list instance.
        public async Task RemoveEntryAsync(int entryId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            await unitOfWork.PackingRepository.DeleteEntryAsync(entryId).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // PackingContainer.ParentPackingContainerId is Restrict, so a container with
        // children must be deleted deepest-descendant-first, same reasoning as the
        // whole-list delete in PackingListRepository.
        public async Task RemovePackingContainerAsync(int packingContainerId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            var container = await unitOfWork.PackingRepository.GetContainerWithTrackingByIdAsync(packingContainerId).ConfigureAwait(false)
                ?? throw new PackingContainerNotFoundException($"Packing container with ID {packingContainerId} not found.");

            var descendants = await unitOfWork.PackingRepository.GetContainerDescendantsWithTrackingByPathAsync(container.Path).ConfigureAwait(false);
            var deepestDescendantsFirst = descendants
                .Where(descendant => descendant.Id != container.Id)
                .OrderByDescending(descendant => descendant.Path.Length);

            var removedContainerIds = descendants.Select(descendant => descendant.Id).Append(container.Id).ToHashSet();
            await ReturnEntriesToBePackedAsync(unitOfWork, container.PackingListId, removedContainerIds).ConfigureAwait(false);

            foreach (var descendant in deepestDescendantsFirst)
            {
                await unitOfWork.PackingRepository.DeleteContainerAsync(descendant.Id).ConfigureAwait(false);
            }

            await unitOfWork.PackingRepository.DeleteContainerAsync(container.Id).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Whether an entry was gathered before it was packed isn't recorded, so entries
        // from a removed bag go back to Pending rather than claiming to be gathered.
        private static async Task ReturnEntriesToBePackedAsync(IUnitOfWork unitOfWork, int packingListId, HashSet<int> removedContainerIds)
        {
            var listEntries = await unitOfWork.PackingRepository.GetEntriesWithTrackingByPackingListIdAsync(packingListId).ConfigureAwait(false);
            var entriesInRemovedContainers = listEntries
                .Where(entry => entry.PackingContainerId.HasValue && removedContainerIds.Contains(entry.PackingContainerId.Value))
                .ToList();

            foreach (var entry in entriesInRemovedContainers)
            {
                entry.PackingContainerId = null;
                entry.Status = PackingEntryStatus.Pending;
            }

            await unitOfWork.PackingRepository.UpdateEntriesRangeAsync(entriesInRemovedContainers).ConfigureAwait(false);
        }

        // =================================================================
        // STEP 4: RETURN
        // =================================================================

        // CLAUDE.md: "Return to home = move to the default container, or to the default
        // location when there is no default container." Packing-only entries never
        // appear in the Return view either.
        public async Task MarkEntryReturnedAsync(int entryId)
        {
            int inventoryItemId;
            int? defaultContainerId;
            int? defaultStorageLocationId;

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                var entry = await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                    ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

                if (entry.InventoryItemId == null)
                    throw new InvalidOperationException("Packing-only entries have nothing to return.");

                var inventoryItem = await unitOfWork.Repository.GetItemByIdAsync(entry.InventoryItemId.Value).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException($"Item with ID {entry.InventoryItemId} not found.");

                inventoryItemId = entry.InventoryItemId.Value;
                defaultContainerId = inventoryItem.DefaultContainerId;
                defaultStorageLocationId = inventoryItem.DefaultStorageLocationId;
            }

            // The physical move runs before the entry is marked Returned, so a failure
            // here never leaves the entry claiming to be returned when it isn't.
            await movementService.MoveContentAsync(inventoryItemId, InventoryContentType.Item, defaultContainerId, defaultStorageLocationId).ConfigureAwait(false);

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                var entry = await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                    ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

                entry.Status = PackingEntryStatus.Returned;
                await unitOfWork.PackingRepository.UpdateEntryAsync(entry).ConfigureAwait(false);
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
        }
    }
}

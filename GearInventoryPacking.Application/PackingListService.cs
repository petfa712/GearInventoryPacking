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
        // stay selected keep their gathered/packed progress, so re-opening Select mid-trip
        // only changes what is selected and how many.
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
                    existingEntry.Quantity = selection.Quantity;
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

        // A bag put inside another bag isn't packed in it until it is ticked, so moving a bag
        // unticks it. Whatever was packed in it follows it to wherever it now resolves.
        public async Task MovePackingContainerAsync(int packingContainerId, int? newParentPackingContainerId)
        {
            var list = await GetListOfContainerAsync(packingContainerId).ConfigureAwait(false);
            var bagsById = list.Containers.ToDictionary(container => container.Id);
            var bag = bagsById[packingContainerId];
            var newParentPath = PathOfNewParent(bag, newParentPackingContainerId, bagsById);

            await MoveInventoryToFollowAsync(list, () =>
            {
                bag.ParentPackingContainerId = newParentPackingContainerId;
                bag.Status = PackingEntryStatus.Pending;
            }).ConfigureAwait(false);

            await SaveContainerMoveAsync(packingContainerId, newParentPackingContainerId, newParentPath).ConfigureAwait(false);
        }

        // Ticking a bag inside another bag packs it there: its storage container, and whatever
        // is packed in a packing-only bag, go in the outer bag's real container.
        public async Task SetContainerPackedAsync(int packingContainerId, bool isPacked)
        {
            var list = await GetListOfContainerAsync(packingContainerId).ConfigureAwait(false);
            var bag = list.Containers.Single(container => container.Id == packingContainerId);
            if (bag.ParentPackingContainerId == null)
                throw new InvalidOperationException($"'{bag.DisplayName}' isn't inside another bag, so there is nothing to pack it in.");

            var newStatus = isPacked ? PackingEntryStatus.Packed : PackingEntryStatus.Pending;
            await MoveInventoryToFollowAsync(list, () => bag.Status = newStatus).ConfigureAwait(false);
            await SaveContainerStatusAsync(packingContainerId, newStatus).ConfigureAwait(false);
        }

        private static string? PathOfNewParent(PackingContainer bag, int? newParentPackingContainerId, Dictionary<int, PackingContainer> bagsById)
        {
            if (newParentPackingContainerId == null) return null;

            var newParent = BagOfTheSameList(newParentPackingContainerId.Value, bagsById);
            if (MaterializedPath.IsInside(newParent.Path, bag.Path))
                throw new InvalidOperationException($"'{bag.DisplayName}' can't go inside itself or a bag inside it.");

            return newParent.Path;
        }

        private async Task SaveContainerMoveAsync(int packingContainerId, int? newParentPackingContainerId, string? newParentPath)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var (bag, bagAndDescendants) = await LoadBagAndDescendantsAsync(unitOfWork, packingContainerId).ConfigureAwait(false);

            var oldPath = bag.Path;
            var newPath = MaterializedPath.ForContainer(newParentPath, bag.Id);
            foreach (var container in bagAndDescendants)
            {
                container.Path = MaterializedPath.Rebase(container.Path, oldPath, newPath);
            }

            bag.ParentPackingContainerId = newParentPackingContainerId;
            bag.Status = PackingEntryStatus.Pending;
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Placing an entry in a bag only plans where it goes; ticking it packed is what moves
        // its item there. A packed entry placed elsewhere takes its item along.
        public async Task PlaceEntryInContainerAsync(int entryId, int? packingContainerId)
        {
            var (list, entry) = await GetEntryWithItsListAsync(entryId).ConfigureAwait(false);
            var bagsById = list.Containers.ToDictionary(container => container.Id);
            if (packingContainerId.HasValue) BagOfTheSameList(packingContainerId.Value, bagsById);

            await MoveInventoryToFollowAsync(list, () => entry.PackingContainerId = packingContainerId).ConfigureAwait(false);

            await using var unitOfWork = unitOfWorkFactory.Create();
            var savedEntry = await GetEntryWithTrackingAsync(unitOfWork, entryId).ConfigureAwait(false);
            savedEntry.PackingContainerId = packingContainerId;
            await unitOfWork.PackingRepository.UpdateEntryAsync(savedEntry).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Unticking takes the item back out of the real container packing put it in.
        public async Task SetEntryPackedAsync(int entryId, bool isPacked)
        {
            var (list, entry) = await GetEntryWithItsListAsync(entryId).ConfigureAwait(false);

            await MoveInventoryToFollowAsync(list, () => entry.Status = isPacked ? PackingEntryStatus.Packed : PackingEntryStatus.Pending).ConfigureAwait(false);

            await using var unitOfWork = unitOfWorkFactory.Create();
            var savedEntry = await GetEntryWithTrackingAsync(unitOfWork, entryId).ConfigureAwait(false);
            savedEntry.Status = isPacked
                ? PackingEntryStatus.Packed
                : await NotPackedStatusAsync(unitOfWork, savedEntry, list.PackingSpotLocationId).ConfigureAwait(false);
            await unitOfWork.PackingRepository.UpdateEntryAsync(savedEntry).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Applies a change to the list in memory, then moves in inventory whatever the change
        // moved (see PackingPlacement). The physical moves run before the caller saves the
        // change, as in the other steps, so a failure never leaves the list claiming
        // something is somewhere it isn't.
        private async Task MoveInventoryToFollowAsync(PackingList list, Action applyChange)
        {
            var placementsBefore = PackingPlacement.Of(list);
            applyChange();
            var placementsAfter = PackingPlacement.Of(list);

            foreach (var (key, contentBefore) in placementsBefore)
            {
                await MoveContentToFollowPackingAsync(contentBefore, placementsAfter[key].RealContainerId, list.PackingSpotLocationId).ConfigureAwait(false);
            }
        }

        // Into the real container the content now belongs in, or, when it no longer belongs
        // in one, out of the one packing put it in to the packing spot. Something someone
        // has since moved elsewhere is left alone.
        private async Task MoveContentToFollowPackingAsync(PackedContent content, int? newContainerId, int? packingSpotLocationId)
        {
            if (content.RealContainerId == newContainerId) return;

            if (newContainerId.HasValue)
            {
                await movementService.MoveContentAsync(content.ContentId, content.ContentType, newContainerId.Value, null).ConfigureAwait(false);
                return;
            }

            var isStillWherePackingPutIt = content.CurrentContainerId == content.RealContainerId;
            if (isStillWherePackingPutIt && packingSpotLocationId.HasValue)
            {
                await movementService.MoveContentAsync(content.ContentId, content.ContentType, null, packingSpotLocationId.Value).ConfigureAwait(false);
            }
        }

        private static PackingContainer BagOfTheSameList(int packingContainerId, Dictionary<int, PackingContainer> bagsById)
            => bagsById.TryGetValue(packingContainerId, out var bag)
                ? bag
                : throw new InvalidOperationException($"Packing container {packingContainerId} belongs to a different packing list.");

        private static IEnumerable<PackingListEntry> EntriesInside(PackingContainer bag, PackingList list, Dictionary<int, PackingContainer> bagsById)
            => list.Entries.Where(entry =>
                entry.PackingContainerId.HasValue
                && MaterializedPath.IsInside(bagsById[entry.PackingContainerId.Value].Path, bag.Path));

        private async Task<PackingList> GetListOfContainerAsync(int packingContainerId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var container = await unitOfWork.PackingRepository.GetContainerByIdAsync(packingContainerId).ConfigureAwait(false)
                ?? throw new PackingContainerNotFoundException($"Packing container with ID {packingContainerId} not found.");

            return await unitOfWork.PackingRepository.GetPackingListByIdAsync(container.PackingListId).ConfigureAwait(false)
                ?? throw new PackingListNotFoundException($"Packing list with ID {container.PackingListId} not found.");
        }

        private async Task<(PackingList List, PackingListEntry Entry)> GetEntryWithItsListAsync(int entryId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var entry = await GetEntryWithTrackingAsync(unitOfWork, entryId).ConfigureAwait(false);

            var list = await unitOfWork.PackingRepository.GetPackingListByIdAsync(entry.PackingListId).ConfigureAwait(false)
                ?? throw new PackingListNotFoundException($"Packing list with ID {entry.PackingListId} not found.");

            return (list, list.Entries.Single(listEntry => listEntry.Id == entryId));
        }

        private static async Task<PackingListEntry> GetEntryWithTrackingAsync(IUnitOfWork unitOfWork, int entryId)
            => await unitOfWork.PackingRepository.GetEntryWithTrackingByIdAsync(entryId).ConfigureAwait(false)
                ?? throw new PackingListEntryNotFoundException($"Packing list entry with ID {entryId} not found.");

        // Removing an entry only ever affects this one list instance.
        public async Task RemoveEntryAsync(int entryId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            await unitOfWork.PackingRepository.DeleteEntryAsync(entryId).ConfigureAwait(false);
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        // Removing a bag puts everything packed in it back on the to-pack pile. Items and bags
        // that packing moved into a real container are taken back out to the packing spot.
        public async Task RemovePackingContainerAsync(int packingContainerId)
        {
            var list = await GetListOfContainerAsync(packingContainerId).ConfigureAwait(false);
            var bagsById = list.Containers.ToDictionary(container => container.Id);
            var removedBag = bagsById[packingContainerId];

            await MoveInventoryToFollowAsync(list, () =>
            {
                foreach (var entry in EntriesInside(removedBag, list, bagsById))
                {
                    entry.PackingContainerId = null;
                }

                foreach (var bag in list.Containers.Where(container => MaterializedPath.IsInside(container.Path, removedBag.Path)))
                {
                    bag.Status = PackingEntryStatus.Pending;
                }
            }).ConfigureAwait(false);

            await using var unitOfWork = unitOfWorkFactory.Create();
            var (bag, bagAndDescendants) = await LoadBagAndDescendantsAsync(unitOfWork, packingContainerId).ConfigureAwait(false);

            var removedContainerIds = bagAndDescendants.Select(container => container.Id).ToHashSet();
            await ReturnEntriesToBePackedAsync(unitOfWork, bag.PackingListId, removedContainerIds, list.PackingSpotLocationId).ConfigureAwait(false);

            // ParentPackingContainerId is Restrict, so children are deleted before parents.
            foreach (var container in bagAndDescendants.OrderByDescending(container => container.Path.Length))
            {
                await unitOfWork.PackingRepository.DeleteContainerAsync(container.Id).ConfigureAwait(false);
            }

            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }

        private static async Task<(PackingContainer Bag, List<PackingContainer> BagAndDescendants)> LoadBagAndDescendantsAsync(IUnitOfWork unitOfWork, int packingContainerId)
        {
            var bag = await unitOfWork.PackingRepository.GetContainerWithTrackingByIdAsync(packingContainerId).ConfigureAwait(false)
                ?? throw new PackingContainerNotFoundException($"Packing container with ID {packingContainerId} not found.");

            var bagAndDescendants = await unitOfWork.PackingRepository.GetContainerDescendantsWithTrackingByPathAsync(bag.Path).ConfigureAwait(false);
            return (bag, bagAndDescendants);
        }

        private static async Task ReturnEntriesToBePackedAsync(IUnitOfWork unitOfWork, int packingListId, HashSet<int> removedContainerIds, int? packingSpotLocationId)
        {
            var listEntries = await unitOfWork.PackingRepository.GetEntriesWithTrackingByPackingListIdAsync(packingListId).ConfigureAwait(false);
            var entriesInRemovedContainers = listEntries
                .Where(entry => entry.PackingContainerId.HasValue && removedContainerIds.Contains(entry.PackingContainerId.Value))
                .ToList();

            foreach (var entry in entriesInRemovedContainers)
            {
                entry.PackingContainerId = null;
                entry.Status = await NotPackedStatusAsync(unitOfWork, entry, packingSpotLocationId).ConfigureAwait(false);
            }

            await unitOfWork.PackingRepository.UpdateEntriesRangeAsync(entriesInRemovedContainers).ConfigureAwait(false);
        }

        // An entry that isn't packed is Gathered if its item sits at the packing spot, and
        // Pending otherwise (packing-only entries are never gathered).
        private static async Task<PackingEntryStatus> NotPackedStatusAsync(IUnitOfWork unitOfWork, PackingListEntry entry, int? packingSpotLocationId)
            => await IsAtPackingSpotAsync(unitOfWork, entry, packingSpotLocationId).ConfigureAwait(false)
                ? PackingEntryStatus.Gathered
                : PackingEntryStatus.Pending;

        private static async Task<bool> IsAtPackingSpotAsync(IUnitOfWork unitOfWork, PackingListEntry entry, int? packingSpotLocationId)
        {
            if (entry.InventoryItemId == null || packingSpotLocationId == null) return false;

            var item = await unitOfWork.Repository.GetItemByIdAsync(entry.InventoryItemId.Value).ConfigureAwait(false);
            return item != null && item.CurrentContainerId == null && item.CurrentStorageLocationId == packingSpotLocationId;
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

        // A bag ticked into another bag moved its storage container; returning it moves that
        // container back home, along with whatever is still in it.
        public async Task MarkContainerReturnedAsync(int packingContainerId)
        {
            var list = await GetListOfContainerAsync(packingContainerId).ConfigureAwait(false);
            var bag = list.Containers.Single(container => container.Id == packingContainerId);
            var storageContainer = bag.StorageContainer
                ?? throw new InvalidOperationException($"'{bag.DisplayName}' isn't linked to a storage container, so there is nothing to return.");

            await movementService.MoveContentAsync(storageContainer.Id, InventoryContentType.Container, storageContainer.DefaultParentContainerId, storageContainer.DefaultStorageLocationId).ConfigureAwait(false);
            await SaveContainerStatusAsync(packingContainerId, PackingEntryStatus.Returned).ConfigureAwait(false);
        }

        private async Task SaveContainerStatusAsync(int packingContainerId, PackingEntryStatus status)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            var bag = await unitOfWork.PackingRepository.GetContainerWithTrackingByIdAsync(packingContainerId).ConfigureAwait(false)
                ?? throw new PackingContainerNotFoundException($"Packing container with ID {packingContainerId} not found.");
            bag.Status = status;
            await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
        }
    }
}

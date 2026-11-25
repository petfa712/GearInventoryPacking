using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // Gather and Return both list a trip's inventory entries grouped by location, with the
    // ones already done collected in a final group; they differ only in which of the item's
    // locations they group by and which status counts as done. Packing-only entries never
    // appear in either.
    public static class PackingEntryGroups
    {
        public static List<PackingGroup<PackingEntryRow>> ByLocation(
            IEnumerable<PackingListEntry> entries,
            IEnumerable<StorageLocation> locations,
            Func<Item, int?> locationOf,
            PackingEntryStatus completedStatus,
            string completedGroupName)
        {
            var locationNamesById = locations.ToDictionary(location => location.Id, location => location.Name);
            var inventoryEntries = entries.Where(entry => entry.InventoryItemId.HasValue).ToList();
            var completedEntries = inventoryEntries.Where(entry => entry.Status == completedStatus).ToList();

            var groups = inventoryEntries
                .Where(entry => entry.Status != completedStatus)
                .GroupBy(entry => LocationNameOf(entry.InventoryItem, locationOf, locationNamesById))
                .OrderBy(group => group.Key, new NaturalStringComparer())
                .Select(group => new PackingGroup<PackingEntryRow>(group.Key, group.Select(entry => new PackingEntryRow(entry))))
                .ToList();

            if (completedEntries.Count > 0)
            {
                groups.Add(new PackingGroup<PackingEntryRow>(
                    completedGroupName,
                    completedEntries.Select(entry => new PackingEntryRow(entry) { IsComplete = true })));
            }

            return groups;
        }

        private static string LocationNameOf(Item? item, Func<Item, int?> locationOf, Dictionary<int, string> locationNamesById)
        {
            var locationId = item == null ? null : locationOf(item);

            return locationId.HasValue && locationNamesById.TryGetValue(locationId.Value, out var name)
                ? name
                : UserMessages.Packing.UnplacedGroupName;
        }
    }
}

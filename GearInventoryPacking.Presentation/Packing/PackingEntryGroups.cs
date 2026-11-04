using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // Gather and Return both list a trip's inventory entries grouped by location; they
    // differ only in which of the item's locations they group by and which status
    // counts as done. Packing-only entries never appear in either.
    public static class PackingEntryGroups
    {
        public static List<PackingGroup<PackingEntryRow>> ByLocation(
            IEnumerable<PackingListEntry> entries,
            IEnumerable<StorageLocation> locations,
            Func<Item, int?> locationOf,
            PackingEntryStatus completedStatus)
        {
            var locationNamesById = locations.ToDictionary(location => location.Id, location => location.Name);

            return entries
                .Where(entry => entry.InventoryItemId.HasValue)
                .GroupBy(entry => LocationNameOf(entry.InventoryItem, locationOf, locationNamesById))
                .OrderBy(group => group.Key)
                .Select(group => new PackingGroup<PackingEntryRow>(
                    group.Key,
                    group.Select(entry => new PackingEntryRow(entry) { IsComplete = entry.Status == completedStatus })))
                .ToList();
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

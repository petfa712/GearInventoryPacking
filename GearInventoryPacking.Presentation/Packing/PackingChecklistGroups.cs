using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // Gather and Return both list their checklist grouped by location, with the rows already
    // done collected in a final group; they differ only in which location they group by.
    public static class PackingChecklistGroups
    {
        public static List<PackingGroup<PackingChecklistRow>> ByLocation(
            IEnumerable<PackingChecklistRow> rows,
            IEnumerable<StorageLocation> locations,
            Func<PackingChecklistRow, int?> locationIdOf,
            string completedGroupName)
        {
            var locationNamesById = locations.ToDictionary(location => location.Id, location => location.Name);
            var allRows = rows.ToList();
            var completedRows = allRows.Where(row => row.IsComplete).ToList();

            var groups = allRows
                .Where(row => !row.IsComplete)
                .GroupBy(row => LocationNameOf(locationIdOf(row), locationNamesById))
                .OrderBy(group => group.Key, new NaturalStringComparer())
                .Select(group => new PackingGroup<PackingChecklistRow>(group.Key, group))
                .ToList();

            if (completedRows.Count > 0)
            {
                groups.Add(new PackingGroup<PackingChecklistRow>(completedGroupName, completedRows));
            }

            return groups;
        }

        private static string LocationNameOf(int? locationId, Dictionary<int, string> locationNamesById)
            => locationId.HasValue && locationNamesById.TryGetValue(locationId.Value, out var name)
                ? name
                : UserMessages.Packing.UnplacedGroupName;
    }
}

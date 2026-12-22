using GearInventoryPacking.Core.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // Gather and Return both list their checklist grouped by place, so each group is one
    // container to walk to, with the rows already done collected in a final group.
    public static class PackingChecklistGroups
    {
        public static List<PackingGroup<PackingChecklistRow>> ByPlace(IEnumerable<PackingChecklistRow> rows, string completedGroupName)
        {
            var allRows = rows.ToList();
            var completedRows = allRows.Where(row => row.IsComplete).ToList();

            var groups = allRows
                .Where(row => !row.IsComplete)
                .GroupBy(row => row.Place)
                .OrderBy(group => group.Key, new NaturalStringComparer())
                .Select(group => new PackingGroup<PackingChecklistRow>(group.Key, group))
                .ToList();

            if (completedRows.Count > 0)
            {
                groups.Add(new PackingGroup<PackingChecklistRow>(completedGroupName, completedRows));
            }

            return groups;
        }
    }
}

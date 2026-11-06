using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // What the Pack step's tree currently shows: which bags are folded away and which
    // entries are selected.
    public record PackingTreeViewState(IReadOnlySet<int> CollapsedBagIds, bool IsLoosePileCollapsed, IReadOnlySet<int> SelectedEntryIds);

    // Lays a packing list out as the Pack step's tree: each bag followed by the bags inside
    // it and then its entries, with the entries not in any bag last. A collapsed bag's
    // contents are left out of the rows but still counted on the bag.
    public class PackingTree(PackingList packingList)
    {
        private readonly ILookup<int?, PackingContainer> bagsByParentId = packingList.Containers.ToLookup(bag => bag.ParentPackingContainerId);
        private readonly ILookup<int?, PackingListEntry> entriesByBagId = packingList.Entries.ToLookup(entry => entry.PackingContainerId);

        public List<PackingTreeRow> Rows(PackingTreeViewState viewState)
        {
            var rows = new List<PackingTreeRow>();

            foreach (var bag in BagsInside(null))
            {
                AddBag(rows, bag, 0, viewState);
            }

            AddLoosePile(rows, viewState);
            return rows;
        }

        private void AddBag(List<PackingTreeRow> rows, PackingContainer bag, int depth, PackingTreeViewState viewState)
        {
            var isExpanded = !viewState.CollapsedBagIds.Contains(bag.Id);
            var entriesInside = EntriesAnywhereInside(bag).ToList();
            rows.Add(new PackingTreeBagRow(bag, depth, entriesInside.Count(IsPacked), entriesInside.Count, isExpanded));

            if (!isExpanded) return;

            foreach (var innerBag in BagsInside(bag.Id))
            {
                AddBag(rows, innerBag, depth + 1, viewState);
            }

            AddEntries(rows, entriesByBagId[bag.Id], depth + 1, viewState);
        }

        private void AddLoosePile(List<PackingTreeRow> rows, PackingTreeViewState viewState)
        {
            var looseEntries = entriesByBagId[null].ToList();
            var isExpanded = !viewState.IsLoosePileCollapsed;
            rows.Add(new PackingTreeBagRow(null, 0, looseEntries.Count(IsPacked), looseEntries.Count, isExpanded));

            if (isExpanded) AddEntries(rows, looseEntries, 1, viewState);
        }

        private static void AddEntries(List<PackingTreeRow> rows, IEnumerable<PackingListEntry> entries, int depth, PackingTreeViewState viewState)
        {
            rows.AddRange(entries
                .OrderBy(entry => entry.DisplayName, new NaturalStringComparer())
                .Select(entry => new PackingTreeEntryRow(entry, depth, viewState.SelectedEntryIds.Contains(entry.Id))));
        }

        private IEnumerable<PackingContainer> BagsInside(int? parentBagId)
            => bagsByParentId[parentBagId].OrderBy(bag => bag.Id);

        private IEnumerable<PackingListEntry> EntriesAnywhereInside(PackingContainer bag)
            => entriesByBagId[bag.Id].Concat(BagsInside(bag.Id).SelectMany(EntriesAnywhereInside));

        private static bool IsPacked(PackingListEntry entry) => entry.Status == PackingEntryStatus.Packed;
    }
}

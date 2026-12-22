using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // An entry's item on the Gather or Return checklist.
    public class PackingEntryRow(PackingListEntry entry, string place, bool isComplete)
        : PackingChecklistRow(entry.DisplayName, place, isComplete)
    {
        public PackingListEntry Entry { get; } = entry;
    }
}

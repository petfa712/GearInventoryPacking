using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // An entry's item on the Gather or Return checklist.
    public class PackingEntryRow(PackingListEntry entry, bool isComplete) : PackingChecklistRow(
        entry.DisplayName,
        entry.InventoryItem?.CurrentStorageLocationId,
        entry.InventoryItem?.DefaultStorageLocationId,
        isComplete)
    {
        public PackingListEntry Entry { get; } = entry;
    }
}

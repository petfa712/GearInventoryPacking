using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // A bag's storage container on the Return checklist: ticking the bag into another bag
    // moved it, so it has to go home too.
    public class PackingChecklistBagRow(PackingContainer bag, bool isComplete) : PackingChecklistRow(
        bag.DisplayName,
        bag.StorageContainer?.CurrentStorageLocationId,
        bag.StorageContainer?.DefaultStorageLocationId,
        isComplete)
    {
        public PackingContainer Bag { get; } = bag;
    }
}

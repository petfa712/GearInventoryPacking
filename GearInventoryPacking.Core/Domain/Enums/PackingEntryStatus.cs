namespace GearInventoryPacking.Core.Domain.Enums
{
    // Packing-only entries and containers (no linked inventory Item/StorageContainer)
    // skip Gathered and Returned - there's nothing in inventory to gather or return.
    public enum PackingEntryStatus
    {
        Unknown,

        Pending = 1,

        Gathered = 2,

        Packed = 3,

        Returned = 4,
    }
}

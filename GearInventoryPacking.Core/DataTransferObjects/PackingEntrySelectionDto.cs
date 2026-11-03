namespace GearInventoryPacking.Core.DataTransferObjects
{
    // One row chosen in step 1 (Select). InventoryItemId null means a packing-only
    // entry (e.g. snacks) that's never tracked in inventory.
    public class PackingEntrySelectionDTO
    {
        public string DisplayName { get; set; } = null!;
        public int Quantity { get; set; }
        public int? InventoryItemId { get; set; }
    }
}

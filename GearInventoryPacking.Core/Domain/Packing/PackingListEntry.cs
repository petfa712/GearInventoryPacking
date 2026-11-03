using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.Packing
{
    // One item to pack. InventoryItemId null means a packing-only entry (e.g. snacks)
    // that's never tracked in inventory and never appears in the Gather or Return steps.
    public class PackingListEntry
    {
        public int Id { get; set; }
        public int PackingListId { get; set; }
        public PackingList? PackingList { get; set; }
        public string DisplayName { get; set; } = null!;
        public int Quantity { get; set; }
        public PackingEntryStatus Status { get; set; }

        public int? PackingContainerId { get; set; }
        public PackingContainer? PackingContainer { get; set; }

        public int? InventoryItemId { get; set; }
        public Item? InventoryItem { get; set; }

        // The Restrict FK on InventoryItemId should make this unreachable in normal
        // use, but HANDOFF.md asks for it to be flagged defensively on load regardless.
        public bool IsBrokenLink => InventoryItemId.HasValue && InventoryItem == null;

        public PackingListEntry(int packingListId, string displayName, int quantity, int? inventoryItemId)
        {
            PackingListId = packingListId;
            DisplayName = displayName;
            Quantity = quantity;
            InventoryItemId = inventoryItemId;
            Status = PackingEntryStatus.Pending;
        }

        public PackingListEntry()
        {
        }
    }
}

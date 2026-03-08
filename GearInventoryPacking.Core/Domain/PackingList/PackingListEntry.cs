using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.PackingList
{
    public class PackingListEntry
    {
        public int Id { get; set; }
        public int PackingListId { get; set; }
        public PackingList? PackingList { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public int Quantity { get; set; }

        public PackingEntryStatus Status { get; set; }

        public int? PackingContainerId { get; set; }
        public PackingContainer? PackingContainer { get; set; }
        public int? InventoryItemId { get; set; }
        public Item? InventoryItem { get; set; }
    }
}

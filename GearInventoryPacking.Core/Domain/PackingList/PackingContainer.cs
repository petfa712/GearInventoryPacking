using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Domain.PackingList
{
    public class PackingContainer
    {
        public int Id { get; set; }
        public int PackingListId { get; set; }
        public PackingList? PackingList { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public int? ParentPackingContainerId { get; set; }

        public PackingContainer? ParentPackingContainer { get; set; }
        public ICollection<PackingContainer> ChildContainers { get; set; } = [];
        public ICollection<PackingListEntry> Entries { get; set; } = [];
        public PackingEntryStatus Status { get; set; }
        public int? StorageContainerId { get; set; }
        public StorageContainer? StorageContainer { get; set; }
    }
}

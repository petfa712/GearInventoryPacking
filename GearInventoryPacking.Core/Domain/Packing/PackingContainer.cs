using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Domain.Packing
{
    // A bag/box used for one packing list - like a StorageContainer, but scoped to this
    // list only. May optionally be linked to a real StorageContainer (StorageContainerId);
    // if not, it's a packing-only bag that exists only for the trip.
    public class PackingContainer
    {
        public int Id { get; set; }
        public int PackingListId { get; set; }
        public PackingList? PackingList { get; set; }
        public string DisplayName { get; set; } = null!;
        public string Path { get; set; } = string.Empty;
        public PackingEntryStatus Status { get; set; }

        public int? ParentPackingContainerId { get; set; }
        public PackingContainer? ParentPackingContainer { get; set; }
        public ICollection<PackingContainer> ChildContainers { get; set; } = [];

        public ICollection<PackingListEntry> Entries { get; set; } = [];

        public int? StorageContainerId { get; set; }
        public StorageContainer? StorageContainer { get; set; }

        // The Restrict FK on StorageContainerId should make this unreachable in normal
        // use, but HANDOFF.md asks for it to be flagged defensively on load regardless.
        public bool IsBrokenLink => StorageContainerId.HasValue && StorageContainer == null;

        public PackingContainer(int packingListId, string displayName, int? parentPackingContainerId, int? storageContainerId)
        {
            PackingListId = packingListId;
            DisplayName = displayName;
            ParentPackingContainerId = parentPackingContainerId;
            StorageContainerId = storageContainerId;
            Status = PackingEntryStatus.Pending;
        }

        public PackingContainer()
        {
        }
    }
}

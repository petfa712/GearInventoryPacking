using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Domain.Packing
{
    public class PackingList
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public PackingListStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

        // Chosen when gathering starts (HANDOFF.md step 2) - where entries get moved to
        // as they're checked off, before being packed into containers in step 3.
        public int? PackingSpotLocationId { get; set; }
        public StorageLocation? PackingSpotLocation { get; set; }

        public ICollection<PackingListEntry> Entries { get; set; } = [];
        public ICollection<PackingContainer> Containers { get; set; } = [];

        public PackingList(string name, PackingListStatus status)
        {
            Name = name;
            Status = status;
            CreatedAt = DateTime.UtcNow;
        }

        public PackingList()
        {
        }
    }
}

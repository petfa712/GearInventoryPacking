using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Domain.PackingList
{
    public class PackingList
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public PackingListStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }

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

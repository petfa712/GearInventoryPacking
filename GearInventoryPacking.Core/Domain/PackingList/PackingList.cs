using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Domain.PackingList
{
    public class PackingList
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public PackingListStatus Status { get; set; }


        public ICollection<PackingListEntry> Entries { get; set; } = [];
        public ICollection<PackingContainer> Containers { get; set; } = [];

        public DateTime CreatedAt { get; set; }
        public DateTime CompletedAt { get; set; }
    }
}

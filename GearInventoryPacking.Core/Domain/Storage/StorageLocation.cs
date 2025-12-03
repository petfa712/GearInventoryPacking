using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.Storage
{
    public class StorageLocation
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }

        public ICollection<Container> Containers { get; set; } = new List<Container>();
        public List<Item> Items { get; set; } = new List<Item>();
    }
}

using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.Storage
{
    public class StorageLocation
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }

        public ICollection<Container> CurrentContainers { get; set; } = new List<Container>();
        public ICollection<Container> DefaultContainers { get; set; } = new List<Container>();
        public List<Item> DefaultItems { get; set; } = new List<Item>();
        public List<Item> CurrentItems { get; set; } = new List<Item>();
    }
}

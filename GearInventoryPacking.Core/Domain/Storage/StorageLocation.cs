using GearInventoryPacking.Core.Domain.Items;
using System.ComponentModel;

namespace GearInventoryPacking.Core.Domain.Storage
{
    public class StorageLocation
    {
        public int Id { get; set; } = 0;
        public string Name { get; private set; }
        public string Description { get; private set; } = string.Empty;

        public ICollection<StorageContainer> CurrentContainers { get; set; } = new List<StorageContainer>();
        public ICollection<StorageContainer> DefaultContainers { get; set; } = new List<StorageContainer>();
        public List<Item> DefaultItems { get; set; } = new List<Item>();
        public List<Item> CurrentItems { get; set; } = new List<Item>();

        public StorageLocation(string name, string description)
        {
            Name = name;
            Description = description;
        }

        public void SetLocationName(string name)
        {
            this.Name = name;
        }
        public void SetLocationDescription(string description)
        {
            this.Description = description;
        }
    }
}

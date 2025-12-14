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

        public IEnumerable<StorageContainer> GetVisibleContainers()
        {
            return CurrentContainers
                .Where(container =>
                       container.CurrentParentContainerId == null || (container.CurrentParentContainer != null && 
                       container.CurrentParentContainer.CurrentStorageLocationId != this.Id)
            );
        }

        public IEnumerable<Item> GetVisibleItems()
        {
            return CurrentItems
                .Where(item =>
                       item.CurrentContainerId == null || (item.CurrentContainer != null && 
                       item.CurrentContainer.CurrentStorageLocationId != this.Id)
            );
        }

        public IEnumerable<StorageContainer> GetMissingContainers()
        {
            return DefaultContainers
                .Where(contianer => 
                       contianer.CurrentStorageLocationId != this.Id &&
                      (contianer.DefaultParentContainerId == null || (contianer.DefaultParentContainer != null && 
                       contianer.DefaultParentContainer.CurrentStorageLocationId == this.Id))
            );
        }

        public IEnumerable<Item> GetMissingItems()
        {
            return DefaultItems
                .Where(item => 
                       item.CurrentStorageLocationId != this.Id &&
                      (item.DefaultContainerId == null || (item.DefaultContainer != null && 
                       item.DefaultContainer.CurrentStorageLocationId == this.Id))
            );
        }
    }
}

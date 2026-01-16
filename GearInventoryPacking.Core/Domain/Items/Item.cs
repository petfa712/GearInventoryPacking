using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Domain.Items
{
    public class Item
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }

        public uint? Amount { get; set; }

        public double WeightGrams { get; set; }

        public string CurrentPath { get; set; } = string.Empty;
        public string DefaultPath { get; set; } = string.Empty;

        public int? DefaultStorageLocationId { get; set; }
        public StorageLocation? DefaultStorageLocation { get; set; }

        public int? CurrentStorageLocationId { get; set; }
        public StorageLocation? CurrentStorageLocation { get; set; }

        public int? DefaultContainerId { get; set; }
        public StorageContainer? DefaultContainer { get; set; }

        public int? CurrentContainerId { get; set; }
        public StorageContainer? CurrentContainer { get; set; }

        public bool IsInDefaultLocation { get; set; } = true;

        public List<ItemTag> ItemTags { get; set; } = new List<ItemTag>();

        public Item(string name, string description, uint? amount, double weightGrams, int? defaultContainerId, int? defaultStorageLocationId) 
        { 
            Name = name;
            Description = description;
            Amount = amount;
            WeightGrams = weightGrams;
            DefaultContainerId = defaultContainerId;
            CurrentContainerId = defaultContainerId;
            DefaultStorageLocationId = defaultStorageLocationId;
            CurrentStorageLocationId = defaultStorageLocationId;
        }

        public Item(string name, string description, uint? amount, double weightGrams, int? defaultContainerId, int? defaultStorageLocationId, int? currentStorageLocationId)
        {
            Name = name;
            Description = description;
            Amount = amount;
            WeightGrams = weightGrams;
            DefaultContainerId = defaultContainerId;
            CurrentContainerId = defaultContainerId;
            DefaultStorageLocationId = defaultStorageLocationId;
            CurrentStorageLocationId = defaultContainerId != null ? currentStorageLocationId : defaultStorageLocationId;

        }
    }

}

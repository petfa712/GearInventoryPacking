using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.Storage;

public class StorageContainer
{
    public int Id { get; set; }
    public string Label { get; set; } = null!;
    public string? Description { get; set; }

    public int? DefaultStorageLocationId { get; set; }
    public StorageLocation? DefaultStorageLocation { get; set; }

    public int? CurrentStorageLocationId { get; set; }
    public StorageLocation? CurrentStorageLocation { get; set; }

    public string? SecondaryLocationInfo { get; set; }

    public ICollection<Item> DefaultItems { get; set; } = new List<Item>();
    public ICollection<Item> CurrentItems { get; set; } = new List<Item>();

    public ICollection<StorageContainer> DefaultContainers { get; set; } = new List<StorageContainer>();
    public ICollection<StorageContainer> CurrentStorageContainers { get; set; } = new List<StorageContainer>();

    public int? DefaultParentContainerId { get; set; }
    public StorageContainer? DefaultParentContainer { get; set; }
    public int? CurrentParentContainerId { get; set; }
    public StorageContainer? CurrentParentContainer { get; set; }

    public ICollection<StorageContainer> DefaultChildContainers { get; set; } = new List<StorageContainer>();
    public ICollection<StorageContainer> CurrentChildContainers { get; set; } = new List<StorageContainer>();

    public StorageContainer() { }
}

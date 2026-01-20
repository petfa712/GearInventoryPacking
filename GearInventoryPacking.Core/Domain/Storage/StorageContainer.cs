using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.Storage;

public class StorageContainer
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int? DefaultStorageLocationId { get; set; }
    public ObjectSize? ContainerSize { get; set; }
    public string CurrentPath { get; set; } = string.Empty;
    public string DefaultPath { get; set; } = string.Empty;
    public StorageLocation? DefaultStorageLocation { get; set; }

    public int? CurrentStorageLocationId { get; set; }
    public StorageLocation? CurrentStorageLocation { get; set; }


    public ICollection<Item> DefaultItems { get; set; } = [];
    public ICollection<Item> CurrentItems { get; set; } = [];

    public ICollection<StorageContainer> DefaultContainers { get; set; } = [];
    public ICollection<StorageContainer> CurrentStorageContainers { get; set; } = [];

    public int? DefaultParentContainerId { get; set; }
    public StorageContainer? DefaultParentContainer { get; set; }
    public int? CurrentParentContainerId { get; set; }
    public StorageContainer? CurrentParentContainer { get; set; }

    public ICollection<StorageContainer> DefaultChildContainers { get; set; } = [];
    public ICollection<StorageContainer> CurrentChildContainers { get; set; } = [];
    public ICollection<ContainerTag> ContainerTags { get; set; } = [];
    public StorageContainer(string name, string? description, ObjectSize? size, int? parentContainerId, int? parentLocationId, int? currentLocationId)
    {
        Name = name;
        Description = description ?? string.Empty;
        DefaultParentContainerId = parentContainerId;
        CurrentParentContainerId = parentContainerId;
        DefaultStorageLocationId = parentLocationId;
        CurrentStorageLocationId = parentContainerId != null ? currentLocationId : parentLocationId;
        ContainerSize = size;
    }

    public StorageContainer()
    {

    }
}

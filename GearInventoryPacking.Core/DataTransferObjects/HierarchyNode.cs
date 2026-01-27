using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.DataTransferObjects
{
    public class HierarchyNode
    {
        public int Id { get; }
        public bool IsContainer { get; }
        public int? DefaultLocationId { get; }

        public int? DefaultParentId { get; }
        public int? CurrentLocationId { get; }
        public int? CurrentParentId { get; }
        public string? DefaultPath { get; }
        public string? CurrentPath { get; }

        public object Entity { get; }

        public HierarchyNode(StorageContainer c)
        {
            Id = c.Id;
            IsContainer = true;
            DefaultLocationId = c.DefaultStorageLocationId;
            DefaultParentId = c.DefaultParentContainerId;
            CurrentLocationId = c.CurrentStorageLocationId;
            CurrentParentId = c.CurrentParentContainerId;
            DefaultPath = c.DefaultPath;
            CurrentPath = c.CurrentPath;
            Entity = c;
        }

        public HierarchyNode(Item i)
        {
            Id = i.Id;
            IsContainer = false;
            DefaultLocationId = i.DefaultStorageLocationId;
            DefaultParentId = i.DefaultContainerId;
            CurrentLocationId = i.CurrentStorageLocationId;
            CurrentParentId = i.CurrentContainerId;
            DefaultPath = i.DefaultPath;
            CurrentPath = i.CurrentPath;
            Entity = i;
        }
    }
}
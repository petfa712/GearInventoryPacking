using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Core.Domain.Storage
{
    public class ContainerTag
    {
        public int ContainerId { get; set; }
        public StorageContainer Container { get; set; } = null!;

        public int TagId { get; set; }
        public Tag Tag { get; set; } = null!;
    }
}
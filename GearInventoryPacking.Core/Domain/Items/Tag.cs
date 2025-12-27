using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Domain.Items
{
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string ColorHex { get; set; } = "#2196F3";
        public ICollection<ItemTag> ItemTags { get; set; } = new List<ItemTag>();
        public ICollection<ContainerTag> ContainerTags { get; set; } = new List<ContainerTag>();
    }
}

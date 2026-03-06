using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Domain.Items
{
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string ColorHex { get; set; } = "TagRed";
        public ICollection<ItemTag> ItemTags { get; set; } = [];
        public ICollection<ContainerTag> ContainerTags { get; set; } = [];
    }
}

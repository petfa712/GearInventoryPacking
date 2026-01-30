using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Domain
{
    public record PathNode(int? Id, string Name, InventoryContentType Type)
    {
        public bool IsLast { get; set; } = false;
        public bool IsFirst { get; set; } = false;
        public override string ToString() => Name;
    }
}

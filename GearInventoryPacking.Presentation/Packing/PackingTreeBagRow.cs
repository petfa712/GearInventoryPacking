using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // A bag in the Pack step's tree, or, without a Container, the entries not in any bag.
    public class PackingTreeBagRow(PackingContainer? container, int depth, int packedCount, int entryCount, bool isExpanded)
        : PackingTreeRow(depth)
    {
        public PackingContainer? Container { get; } = container;
        public bool IsExpanded { get; } = isExpanded;
        public string DisplayName => Container?.DisplayName ?? UserMessages.Packing.NotInABag;
        public bool CanBeDragged => Container != null;
        public bool IsLinked => Container?.StorageContainer != null;
        public string LinkedText => IsLinked ? UserMessages.Packing.LinkedTo(Container!.StorageContainer!.Name) : string.Empty;
        public string ExpandGlyph => IsExpanded ? "▾" : "▸";
        public string ActionsGlyph => Container == null ? string.Empty : "⋮";
        public string CountText { get; } = UserMessages.Packing.BagCount(packedCount, entryCount);
    }
}

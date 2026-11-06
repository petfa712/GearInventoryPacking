using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // One choice of bag to put an entry or another bag in. Container null means no bag:
    // an entry not in any bag, or a bag not inside another.
    public class PackingContainerOption(PackingContainer? container, string label)
    {
        public PackingContainer? Container { get; } = container;
        public string Label { get; } = label;
    }
}

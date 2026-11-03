using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // One choice in a "pack into..." or "parent bag" picker. Container null means
    // "top level" - not inside any other packing container.
    public class PackingContainerOption(PackingContainer? container, string label)
    {
        public PackingContainer? Container { get; } = container;
        public string Label { get; } = label;
    }
}

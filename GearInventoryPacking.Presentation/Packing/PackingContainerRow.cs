using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // One row in the flattened, indented display of a packing list's container tree.
    public class PackingContainerRow(PackingContainer container, int indentLevel, IEnumerable<string> packedEntryNames)
    {
        public PackingContainer Container { get; } = container;
        public int IndentLevel { get; } = indentLevel;
        public double IndentWidth => IndentLevel * 20;
        public string DisplayName => Container.DisplayName;
        public bool IsInventoryLinked => Container.StorageContainerId.HasValue;
        public string Contents { get; } = string.Join(", ", packedEntryNames);
        public bool HasContents => Contents.Length > 0;
    }
}

using CommunityToolkit.Mvvm.ComponentModel;

namespace GearInventoryPacking.Presentation.Packing
{
    // One line of the Pack step's bag tree: a bag or an entry, indented by how deep it sits.
    public abstract partial class PackingTreeRow(int depth) : ObservableObject
    {
        public int Depth { get; } = depth;
        public double IndentWidth => Depth * 20;

        [ObservableProperty]
        private bool isDropTarget;
    }
}

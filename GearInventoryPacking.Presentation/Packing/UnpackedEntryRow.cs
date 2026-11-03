using CommunityToolkit.Mvvm.ComponentModel;
using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // One entry waiting to be packed into a container, with its own "pack into..."
    // selection so each row picks a target container independently.
    public partial class UnpackedEntryRow(PackingListEntry entry) : ObservableObject
    {
        public PackingListEntry Entry { get; } = entry;
        public string DisplayName => Entry.DisplayName;

        [ObservableProperty]
        private PackingContainerOption? selectedContainer;
    }
}

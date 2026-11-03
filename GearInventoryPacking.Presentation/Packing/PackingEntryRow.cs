using CommunityToolkit.Mvvm.ComponentModel;
using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Presentation.Packing
{
    // One entry on the Gather or Return checklist.
    public partial class PackingEntryRow(PackingListEntry entry) : ObservableObject
    {
        public PackingListEntry Entry { get; } = entry;
        public string DisplayName => Entry.DisplayName;

        [ObservableProperty]
        private bool isComplete;
    }
}

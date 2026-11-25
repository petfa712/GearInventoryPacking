using CommunityToolkit.Mvvm.ComponentModel;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // An entry in the Pack step's tree, ticked once it is packed.
    public partial class PackingTreeEntryRow(PackingListEntry entry, int depth, bool isSelected) : PackingTreeRow(depth)
    {
        public PackingListEntry Entry { get; } = entry;
        public string DisplayName => UserMessages.Packing.NameWithQuantity(Entry.DisplayName, Entry.Quantity);
        public bool IsPacked => Entry.Status == PackingEntryStatus.Packed;

        [ObservableProperty]
        private bool isSelected = isSelected;
    }
}

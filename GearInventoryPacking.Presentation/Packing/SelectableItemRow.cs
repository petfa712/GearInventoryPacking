using CommunityToolkit.Mvvm.ComponentModel;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Presentation.Packing
{
    // One inventory item in step 1 (Select). Selection lives here, not on Item itself,
    // so it survives search/filter changes - the same row instance stays selected
    // whether or not it's currently visible in the filtered list.
    public partial class SelectableItemRow(Item item) : ObservableObject
    {
        public Item Item { get; } = item;
        public string Name => Item.Name;
        public string? LocationName => Item.CurrentStorageLocation?.Name;
        public IEnumerable<string> TagNames => Item.ItemTags.Select(itemTag => itemTag.Tag.Name);

        [ObservableProperty]
        private bool isSelected;
    }
}

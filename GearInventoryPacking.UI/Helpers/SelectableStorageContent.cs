using CommunityToolkit.Mvvm.ComponentModel;
using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.UI.Helpers
{
    public partial class SelectableStorageContent(StorageContentDTO content) : ObservableObject
    {
        public StorageContentDTO Content { get; } = content;

        [ObservableProperty]
        private bool isSelected;
    }
}
using CommunityToolkit.Mvvm.ComponentModel;

namespace GearInventoryPacking.Presentation.Packing
{
    // A packing-only entry added directly in step 1 (e.g. snacks) - never tracked in
    // inventory, so there's no Item behind it, just a name and how many to bring.
    public partial class PackingOnlyRow(string displayName, int quantity) : ObservableObject
    {
        public string DisplayName { get; } = displayName;

        [ObservableProperty]
        private int quantity = quantity;
    }
}

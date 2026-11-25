using CommunityToolkit.Mvvm.ComponentModel;

namespace GearInventoryPacking.Presentation.Packing
{
    // One thing on the Gather or Return checklist, with where it is now (Gather groups by
    // that) and where it lives (Return groups by that).
    public abstract partial class PackingChecklistRow(string displayName, int? currentLocationId, int? homeLocationId, bool isComplete) : ObservableObject
    {
        public string DisplayName { get; } = displayName;
        public int? CurrentLocationId { get; } = currentLocationId;
        public int? HomeLocationId { get; } = homeLocationId;

        [ObservableProperty]
        private bool isComplete = isComplete;
    }
}

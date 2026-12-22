using CommunityToolkit.Mvvm.ComponentModel;

namespace GearInventoryPacking.Presentation.Packing
{
    // One thing on the Gather or Return checklist, with the place it's grouped under: where
    // it is now on Gather, where it lives on Return.
    public abstract partial class PackingChecklistRow(string displayName, string place, bool isComplete) : ObservableObject
    {
        public string DisplayName { get; } = displayName;
        public string Place { get; } = place;

        [ObservableProperty]
        private bool isComplete = isComplete;
    }
}

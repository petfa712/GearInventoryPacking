using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.Helpers;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Components
{
    public partial class LocationPickerViewModel : ObservableObject
    {
        private readonly IStorageLocationService locationService;
        private readonly INavigationService navigationService;
        private readonly SmartSelectionTracker<StorageLocation> tracker;

        [ObservableProperty]
        private ObservableCollection<StorageLocation> availableLocations = [];

        [ObservableProperty]
        private StorageLocation? selectedLocation;

        public LocationPickerViewModel(
            IStorageLocationService locationService,
            INavigationService navigationService)
        {
            this.locationService = locationService;
            this.navigationService = navigationService;

            tracker = new SmartSelectionTracker<StorageLocation>(l => l.Id);
        }

        public async Task InitializeAsync(int? initialLocationId)
        {
            await LoadDataAsync();

            if (initialLocationId.HasValue)
            {
                SelectedLocation = AvailableLocations.FirstOrDefault(location => location.Id == initialLocationId.Value);
            }
        }
        public async Task RefreshOnAppearingAsync()
        {
            await LoadDataAsync();

            var bestSelection = tracker.ResolveSelection(AvailableLocations);

            if (bestSelection != null)
            {
                SelectedLocation = bestSelection;
            }
            else if (SelectedLocation != null)
            {
                SelectedLocation = AvailableLocations.FirstOrDefault(location => location.Id == SelectedLocation.Id);
            }
        }

        [RelayCommand]
        private async Task QuickAdd()
        {
            tracker.BeginTracking(AvailableLocations, SelectedLocation);

            await navigationService.GoToAddNewLocationAsync();
        }

        private async Task LoadDataAsync()
        {
            var locations = await locationService.GetLocationListAsync();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                AvailableLocations = new ObservableCollection<StorageLocation>(locations);
            });
        }

        [RelayCommand]
        private void ClearLocation() => SelectedLocation = null;
    }
}
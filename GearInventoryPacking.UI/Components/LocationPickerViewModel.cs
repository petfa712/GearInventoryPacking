using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.Helpers;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Components
{
    public partial class LocationPickerViewModel : ObservableObject
    {
        private readonly IStorageLocationService locationService;
        private readonly INavigationService navigationService;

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

            if (SelectedLocation != null)
            {
                SelectedLocation = AvailableLocations.FirstOrDefault(location => location.Id == SelectedLocation.Id);
            }
        }

        private async Task LoadDataAsync()
        {
            var locations = await locationService.GetLocationListAsync();
            var sortedLocations = locations.OrderBy(l => l.Name, new NaturalStringComparer());

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                AvailableLocations = new ObservableCollection<StorageLocation>(sortedLocations);
            });
        }

        [RelayCommand]
        private void ClearLocation() => SelectedLocation = null;
    }
}
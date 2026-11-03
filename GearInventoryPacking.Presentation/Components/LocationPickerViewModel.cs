using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Presentation.Components
{
    public partial class LocationPickerViewModel : ObservableObject
    {
        private readonly IStorageLocationService locationService;
        private readonly INavigationService navigationService;
        private readonly IMainThreadDispatcher dispatcher;

        [ObservableProperty]
        private ObservableCollection<StorageLocation> availableLocations = [];

        private bool isExplicitClear = false;
        private StorageLocation? selectedLocation;

        public StorageLocation? SelectedLocation
        {
            get => selectedLocation;
            set
            {
                if (value == null)
                {
                    if (!isExplicitClear)
                    {
                        if (AvailableLocations.Any(x => x.Id == selectedLocation?.Id))
                        {
                            OnPropertyChanged(nameof(SelectedLocation));
                            return;
                        }
                    }
                }

                SetProperty(ref selectedLocation, value);
            }
        }
        public LocationPickerViewModel(
            IStorageLocationService locationService,
            INavigationService navigationService,
            IMainThreadDispatcher dispatcher)
        {
            this.locationService = locationService;
            this.navigationService = navigationService;
            this.dispatcher = dispatcher;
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

        public void HandleSelectionReturn(int? locationId)
        {
            if (locationId == null)
            {
                ClearLocation();
                return;
            }

            SelectedLocation = AvailableLocations.FirstOrDefault(location => location.Id == locationId);
        }

        private async Task LoadDataAsync()
        {
            var locations = await locationService.GetLocationListAsync();
            var sortedLocations = locations.OrderBy(l => l.Name, new NaturalStringComparer());

            await dispatcher.InvokeAsync(() =>
            {
                AvailableLocations = new ObservableCollection<StorageLocation>(sortedLocations);
            });
        }

        [RelayCommand]
        public void ClearLocation()
        {
            isExplicitClear = true;
            SelectedLocation = null;
            isExplicitClear = false;
        }
    }
}
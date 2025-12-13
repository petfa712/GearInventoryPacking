using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory.Locations
{
    public partial class LocationsListViewModel : ObservableObject
    {
        private readonly List<StorageLocation> allLocations = [];
        private readonly IDispatcherTimer? debounceTimer;
        private readonly IStorageLocationsService locationService;
        private readonly ILogger<LocationsListViewModel> logger;

        [ObservableProperty]
        private ObservableCollection<StorageLocation> filteredLocations = [];
        [ObservableProperty]
        private bool isBusy = false;
        [ObservableProperty]
        private string searchText = string.Empty;


        public LocationsListViewModel(IStorageLocationsService locationService,
            ILogger<LocationsListViewModel> logger,
            IDebounceService debouncerService)
        {
            this.locationService = locationService ?? throw new ArgumentNullException(nameof(locationService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            debounceTimer = debouncerService.CreateSyncDebounceTimer(TimeSpan.FromMilliseconds(250), ApplyFilter);
        }

        [RelayCommand]
        public async Task LoadLocations()
        {
            if (IsBusy) return;

            logger.LogInformation("Starting to load all storage locations.");
            try
            {
                IsBusy = true;
                var locationsList = await locationService.GetLocationListAsync();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    allLocations.Clear();
                    foreach (var location in locationsList)
                    {
                        allLocations.Add(location);
                        ApplyFilter();
                    }
                });
                logger.LogInformation($"Successfully loaded {locationsList.Count} locations.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load locations.");
                await Shell.Current.DisplayAlert("Error", "Failed to load locations: " + ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }

        partial void OnSearchTextChanged(string value)
        {
            debounceTimer?.Stop();
            ApplyFilter();
            debounceTimer?.Start();
        }

        [RelayCommand]
        private async Task DeleteLocation(StorageLocation location)
        {
            if (location == null) return;
            else if (location.CurrentContainers.Count != 0 || location.DefaultContainers.Count != 0 ||
                     location.CurrentItems.Count != 0 || location.DefaultItems.Count != 0)
            {
                await Shell.Current.DisplayAlert("Cannot delete", $"Location {location.Name} still has content. Cannot delete a location with contents.", "OK");
                return;
            }
            bool confirm = await Shell.Current.DisplayAlert(
                "Confirm delete",
                $"Are you sure you want to delete {location.Name}?",
                "Yes", "No");

            if (confirm)
            {
                try
                {
                    logger.LogInformation($"Attempting to delete location {location.Name} with ID: {location.Id}");
                    await locationService.DeleteLocationAsync(location.Id);
                    await LoadLocations();
                }
                catch (CannotDeleteLocationException ex)
                {
                    await Shell.Current.DisplayAlert("Cannot Delete", ex.Message, "OK");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Failed to delete location ID {location.Id}");
                    await Shell.Current.DisplayAlert("Error", "An unexpected error occured during deletion.", "OK");
                }
            }
        }
        [RelayCommand]
        private async Task GoBack()
        {
            await Shell.Current.GoToAsync("..");
        }
        [RelayCommand]
        private async Task GoToAddLocation()
        {
            await Shell.Current.GoToAsync($"{nameof(LocationsDetailPage)}?id={0}");
        }

        [RelayCommand]
        private async Task GoToLocationDetails(StorageLocation location)
        {
            await NavigateToLocation(location, forceEdit: false);
        }

            [RelayCommand]
        private async Task GoToEditLocation(StorageLocation location)
        {
            await NavigateToLocation(location, forceEdit: true);
        }

        private async Task NavigateToLocation(StorageLocation location, bool forceEdit)
        {
            if (location == null) return;

            // We pass a new query parameter: "edit"
            await Shell.Current.GoToAsync($"{nameof(LocationsDetailPage)}?id={location.Id}&edit={forceEdit}");
        }
        private void ApplyFilter()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                FilteredLocations = new ObservableCollection<StorageLocation>(allLocations);
            }

            var searchTerms = SearchText.Trim().ToLower();

            var filteredList = allLocations
                .Where(location => location.Name.ToLower().Contains(searchTerms) ||
                location.Description.ToLower().Contains(searchTerms))
                .ToList();

            FilteredLocations = new ObservableCollection<StorageLocation>(filteredList);
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory
{
    public partial class LocationsListViewModel : ObservableObject
    {
        private readonly IStorageLocationService locationService;
        private readonly ILogger<LocationsListViewModel> logger;
        private readonly IDebounceService debouncerService;

        private List<StorageLocation> AllLocations = [];
        [ObservableProperty]
        private ObservableCollection<StorageLocation> filteredLocations = [];
        [ObservableProperty]
        private string searchText = string.Empty;
        private readonly IDispatcherTimer? debounceTimer;


        public LocationsListViewModel(IStorageLocationService locationService,
            ILogger<LocationsListViewModel> logger,
            IDebounceService debouncerService)
        {
            this.locationService = locationService ?? throw new ArgumentNullException(nameof(locationService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.debouncerService = debouncerService ?? throw new ArgumentNullException(nameof(debouncerService));
            debounceTimer = debouncerService.CreateSyncDebounceTimer(TimeSpan.FromMilliseconds(250), ApplyFilter);
        }

        [RelayCommand]
        public async Task LoadLocations()
        {
            logger.LogInformation("Starting to load all storage locations.");
            try
            {
                var locationsList = await locationService.GetLocationListAsync();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    AllLocations.Clear();
                    foreach (var location in locationsList)
                    {
                        AllLocations.Add(location);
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
        }

        partial void OnSearchTextChanged(string value)
        {
            debounceTimer?.Stop();
            ApplyFilter();
            debounceTimer?.Start();
        }

        private void ApplyFilter()
        {
            if(string.IsNullOrWhiteSpace(SearchText))
            {
                FilteredLocations = new ObservableCollection<StorageLocation>(AllLocations);
            }

            var searchTerms = SearchText.Trim().ToLower();

            var filteredList = AllLocations
                .Where(location => location.Name.ToLower().Contains(searchTerms) ||
                location.Description.ToLower().Contains(searchTerms))
                .ToList();

            FilteredLocations = new ObservableCollection<StorageLocation>(filteredList);
        }

        [RelayCommand]
        private async Task GoToAddLocation()
        {
            await Shell.Current.GoToAsync($"{nameof(LocationsDetailPage)}?id={0}");
        }

        [RelayCommand]
        private async Task GoToEditLocation(StorageLocation location)
        {
            if (location == null) return;
            await Shell.Current.GoToAsync($"{nameof(LocationsDetailPage)}?id={location.Id}");

        }

        [RelayCommand]
        private async Task DeleteLocation(StorageLocation location)
        {
            if (location == null) return;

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
    }
}

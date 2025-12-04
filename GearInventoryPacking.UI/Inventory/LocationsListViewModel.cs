using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory
{
    public partial class LocationsListViewModel : ObservableObject
    {
        private readonly IStorageLocationService locationService;
        private readonly ILogger<LocationsListViewModel> logger;

        [ObservableProperty]
        private ObservableCollection<StorageLocation> locations = new();
        [ObservableProperty]
        private string searchText = string.Empty;

        public LocationsListViewModel(IStorageLocationService locationService, ILogger<LocationsListViewModel> logger)
        {
            this.locationService = locationService;
            this.logger = logger;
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
                    Locations.Clear();
                    foreach (var location in locationsList)
                    {
                        Locations.Add(location);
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

        [RelayCommand]
        private async Task GoToAddLocation()
        {
            //TODO: Implement
            //await Shell.Current.GoToAsync(nameof(LocationDetailPage));
            await Shell.Current.DisplayAlert("Not implemented","This feature has not been implemented yet",  "OK");
        }

        [RelayCommand]
        private async Task GoToEditLocation(StorageLocation location)
        {
            if (location == null) return;
            await Shell.Current.DisplayAlert("Not implemented", "This feature has not been implemented yet", "OK");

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

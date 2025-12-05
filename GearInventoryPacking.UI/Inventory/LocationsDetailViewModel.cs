using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using System.Timers;

namespace GearInventoryPacking.UI.Inventory
{
    [QueryProperty(nameof(LocationId), "id")]
    public partial class LocationsDetailViewModel : ObservableObject
    {
        private readonly IStorageLocationService locationService;
        private readonly ILogger<LocationsDetailViewModel> logger;
        private StorageLocation? currentLocation;

        [ObservableProperty]
        private int locationId;
        [ObservableProperty]
        private string locationName = string.Empty;
        [ObservableProperty]
        private string locationDescription = string.Empty;
        [ObservableProperty]
        private string pageTitle = "Add New Location";

        [ObservableProperty]
        private bool isNameDuplicateWarningsVisible = false;
        [ObservableProperty]
        private string nameValidationMessage = string.Empty;
        private readonly System.Timers.Timer debounceTimer; 

        public LocationsDetailViewModel(IStorageLocationService locationService, ILogger<LocationsDetailViewModel> logger)
        {
            this.locationService = locationService;
            this.logger = logger;

            debounceTimer = new System.Timers.Timer(500);
            debounceTimer.Elapsed += async (sender, e) => await CheckDuplicateNameAsync();
            debounceTimer.AutoReset = false;
        }

        public void Dispose()
        {
            debounceTimer.Dispose();
            GC.SuppressFinalize(this);
        }

        partial void OnLocationIdChanged(int oldValue, int newValue)
        {
            if (newValue > 0 )
            {
                _ = LoadLocation(newValue);
                PageTitle = "Edit Location";
            }
        }

        private async Task LoadLocation(int id)
        {
            try
            {
                var location = await locationService.GetStorageLocationByIdAsync(id);

                currentLocation = location;
                LocationName = location.Name;
                LocationDescription = location.Description;
            }
            catch (StorageLocationNotFoundException)
            {
                await Shell.Current.DisplayAlert("Error", "Could not load location data.", "OK");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error during LoadLocation");
                await Shell.Current.DisplayAlert("Error", "Could not load location data.", "OK");
            }
        }

        [RelayCommand]
        private async Task SaveLocation()
        {
            if (string.IsNullOrWhiteSpace(LocationName))
            {
                await Shell.Current.DisplayAlert("Error", "Location name cannot be empty.", "OK");
                return;
            }

            var locationToSave = currentLocation ?? new StorageLocation(LocationName.Trim(), LocationDescription.Trim());
            if (currentLocation != null)
            {
                locationToSave.SetLocationName(LocationName.Trim());
                locationToSave.SetLocationDescription(LocationDescription.Trim());
            }

            try
            {
                await locationService.SaveOrUpdateLocationAsync(locationToSave);

                await Shell.Current.GoToAsync("..");
            }
            catch (DuplicateLocationNameException)
            {
                await Shell.Current.DisplayAlert("Error", $"A location named '{LocationName}' already exists.", "OK");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to save location."); 
                await Shell.Current.DisplayAlert("Error", "Failed to save location: " + ex.Message, "OK");
            }
        }

        private async Task CheckDuplicateNameAsync()
        {
            if (string.IsNullOrWhiteSpace(LocationName)) return;

            bool isDuplicate = await locationService
                .IsLocationNameDuplicateAsync(LocationName.Trim(), LocationId);

            if (isDuplicate)
            {
                IsNameDuplicateWarningsVisible = true;
                NameValidationMessage = $"{LocationName} is already in use.";
            }
            else
            {
                IsNameDuplicateWarningsVisible = false;
                NameValidationMessage = string.Empty;
            }
        }
    }
}

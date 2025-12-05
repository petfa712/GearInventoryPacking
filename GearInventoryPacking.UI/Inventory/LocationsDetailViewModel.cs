using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Timers;

namespace GearInventoryPacking.UI.Inventory
{
    [QueryProperty(nameof(LocationId), "id")]
    public partial class LocationsDetailViewModel : ObservableValidator
    {
        private readonly IStorageLocationService locationService;
        private readonly ILogger<LocationsDetailViewModel> logger;
        private StorageLocation? currentLocation;

        [ObservableProperty]
        private int locationId;
        [ObservableProperty]
        [Required(ErrorMessage = "Location name is required.")]
        private string locationName = string.Empty;
        [ObservableProperty]
        private string locationDescription = string.Empty;
        [ObservableProperty]
        private string pageTitle = "Add New Location";

        [ObservableProperty]
        private bool isNameDuplicateWarningVisible = false;

        private IDispatcherTimer? debounceTimer; 

        public LocationsDetailViewModel(IStorageLocationService locationService, ILogger<LocationsDetailViewModel> logger)
        {
            this.locationService = locationService;
            this.logger = logger;

            //debounceTimer = new System.Timers.Timer(500);
            //debounceTimer.Elapsed += async (sender, e) => await CheckDuplicateNameAsync();
            //debounceTimer.AutoReset = false;
            var dispatcher = Microsoft.Maui.Controls.Application.Current?.Dispatcher;

            if(dispatcher != null)
            {
                debounceTimer = dispatcher.CreateTimer();
                debounceTimer.Interval = TimeSpan.FromMilliseconds(500);

                debounceTimer.Tick += (sender, e) =>
                {
#pragma warning disable CS4014 // Tick event handler designed for sync handlers
                    CheckDuplicateNameAsync();
#pragma warning restore CS4014 
                    debounceTimer?.Stop();
                };

            }

        }

        public void Dispose()
        {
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
                IsNameDuplicateWarningVisible = true;
            }
            else
            {
                IsNameDuplicateWarningVisible = false;
            }
        }
        partial void OnLocationNameChanged(string value)
        {
            debounceTimer?.Stop();

            if (string.IsNullOrWhiteSpace(value))
            {
                IsNameDuplicateWarningVisible = false;
                return;
            }

            debounceTimer?.Start();
        }
    }
}

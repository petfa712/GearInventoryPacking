using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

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
        //[NotifyDataErrorInfo]
        [Required(ErrorMessage = "Location name is required.")]
        [CustomValidation(typeof(LocationsDetailViewModel), nameof(ValidateName))]
        private string locationName = string.Empty;
        [ObservableProperty]
        private string locationDescription = string.Empty;
        [ObservableProperty]
        private string pageTitle = "Add New Location";
        public string LocationNameError => GetErrors(nameof(LocationName))?.FirstOrDefault()?.ToString() ?? string.Empty;
        public bool CanSave => !HasErrors;

        private bool isNameDuplicate = false;
        private IDispatcherTimer? debounceTimer; 

        public LocationsDetailViewModel(IStorageLocationService locationService, ILogger<LocationsDetailViewModel> logger)
        {
            this.locationService = locationService;
            this.logger = logger;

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

        public static ValidationResult? ValidateName(string name, ValidationContext context)
        {

           if (context.ObjectInstance is LocationsDetailViewModel vm)
            {
                if (vm.isNameDuplicate)

                {
                    return new ValidationResult($"{name} is already in use.", new[] {context.MemberName!});
                }
            }

            return ValidationResult.Success;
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

        partial void OnLocationNameChanged(string value)
        {
            debounceTimer?.Stop();
            ValidateName();
            debounceTimer?.Start();
        }

        private void ValidateName()
        {
            ValidateProperty(LocationName, nameof(LocationName));
            OnPropertyChanged(nameof(LocationNameError));
            OnPropertyChanged(nameof(CanSave));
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
            isNameDuplicate = false;

            if (string.IsNullOrWhiteSpace(LocationName)) return;

            bool isDuplicate = await locationService
                .IsLocationNameDuplicateAsync(LocationName.Trim(), LocationId);

            isNameDuplicate = isDuplicate;

            ValidateName();
        }
    }
}

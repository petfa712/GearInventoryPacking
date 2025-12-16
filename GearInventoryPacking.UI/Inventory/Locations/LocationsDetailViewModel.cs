using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.GUIServices;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

namespace GearInventoryPacking.UI.Inventory.Locations
{
    public partial class LocationsDetailViewModel : BaseContentDetailViewModel<StorageLocation>, IDisposable
    {
        private StorageLocation? currentLocation;
        private readonly IDispatcherTimer? debounceTimer;
        private bool isNameDuplicate = false;
        private readonly IStorageLocationsService locationService;
        private string originalDescription = string.Empty;
        private string originalName = string.Empty;

        public string LocationNameError => GetErrors(nameof(LocationName))?.FirstOrDefault()?.ToString() ?? string.Empty;

        protected override StorageLocation? Entity => currentLocation;
        protected override int EntityId
        {
            get => LocationId;
            set => LocationId = value;
        }
        protected override string EntityTypeName => "Location";
        protected override string EntityName => LocationName;
        protected override bool IsDirty =>
            LocationName != originalName ||
            LocationDescription != originalDescription;

        [ObservableProperty]
        private string locationDescription = string.Empty;

        [ObservableProperty]
        private int locationId = 0;

        [ObservableProperty]
        [Required(ErrorMessage = "Location name is required.")]
        [CustomValidation(typeof(LocationsDetailViewModel), nameof(ValidateName))]
        private string locationName = string.Empty;

        [ObservableProperty]
        private string pageTitle = string.Empty;

        public LocationsDetailViewModel(
            IStorageLocationsService locationService,
            ILogger<LocationsDetailViewModel> logger,
            IDebounceService debouncerService,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.locationService = locationService ?? throw new ArgumentNullException(nameof(locationService));
            debounceTimer = debouncerService.CreateAsyncDebounceTimer(TimeSpan.FromMilliseconds(250), CheckDuplicateNameAsync);
        }

        public void Dispose()
        {
            debounceTimer?.Stop();
            GC.SuppressFinalize(this);
        }

        public static ValidationResult? ValidateName(string name, ValidationContext context)
        {
            if (context.ObjectInstance is LocationsDetailViewModel vm)
            {
                if (vm.isNameDuplicate)
                {
                    return new ValidationResult($"{name} is already in use.", new[] { context.MemberName! });
                }
            }
            return ValidationResult.Success;
        }

        protected override void Edit()
        {
            originalName = LocationName;
            originalDescription = LocationDescription;
            base.Edit();
        }

        protected override string? EvaluateException(Exception ex)
        {
            if (ex is DuplicateLocationNameException)
            {
                return $"A location named '{LocationName}' already exists.";
            }
            return null;
        }

        protected override IEnumerable<StorageContentDTO> GetVisibleContent(StorageLocation location)
        {
            return locationService.GetContentVisibleInLocation(location);
        }

        protected override IEnumerable<StorageContentDTO> GetMissingContent(StorageLocation location)
        {
            return locationService.GetContentMissingFromLocationAsync(location);
        }

        protected override async Task LoadDataAsync(int id)
        {
            var location = await locationService.GetStorageLocationByIdAsync(id) ?? 
                throw new StorageLocationNotFoundException($"Location {id} not found");
             
            currentLocation = location;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                LocationName = currentLocation.Name;
                LocationDescription = currentLocation.Description;
            });

            LoadContentLists();
        }

        protected override void OnEditingModeSet(bool value)
        {
            base.OnEditingModeSet(value);
            UpdatePageTitle(IsEditing);
        }

        protected override async Task SaveAsync()
        {
            var locationToSave = currentLocation ?? new StorageLocation(LocationName.Trim(), LocationDescription.Trim());
            if (currentLocation != null)
            {
                locationToSave.SetLocationName(LocationName.Trim());
                locationToSave.SetLocationDescription(LocationDescription.Trim());
            }

            var savedLocation = await locationService.SaveOrUpdateLocationAsync(locationToSave);

            currentLocation = savedLocation;
            LocationId = savedLocation.Id;
        }

        protected override void UndoChanges()
        {
            LocationName = originalName;
            LocationDescription = originalDescription;
        }

        [RelayCommand]
        private async Task AddNewItem()
        {
#warning TODO: AddNewItem from location view once add item functionality is present in item detail view
            await Shell.Current.DisplayAlert("Error", "Not implemented see story [2:4] ", "OK");
        }

        [RelayCommand]
        private async Task DeleteContent()
        {
#warning TODO: Add content delete once item and container has delete functionality.
            await Shell.Current.DisplayAlert("Delete", $"Delete ContentName (Not Implemented Yet)", "OK");
        }

        [RelayCommand]
        private async Task DeleteLocation()
        {
            if (currentLocation == null)
            {
                await DialogService.ShowAlertAsync("Error", "Location not found.");
                await GoBack();
                return;
            }

            await DeleteEntityAsync(
                currentLocation,
                currentLocation.Name,
                currentLocation.Id,
                (location) => locationService.DoesLocationHaveContent(location),
                async (location) => await locationService.DeleteLocationAsync(location.Id),
                onSuccess: async () => await GoBack());
        }

        [RelayCommand]
        private async Task GoToContentDetails()
        {
            await Shell.Current.DisplayAlert("Go to", $"Go to ContentName (Not Implemented Yet)", "OK");
#warning add go to content once functionality is implemented
        }

        [RelayCommand]
        private async Task MoveContent()
        {
#warning add move content once functionality is implemented
            await Shell.Current.DisplayAlert("Move", $"Move ContentName (Not Implemented Yet)", "OK");
        }

        private async Task CheckDuplicateNameAsync()
        {
            isNameDuplicate = false;

            if (string.IsNullOrWhiteSpace(LocationName)) return;

            bool isDuplicate = await locationService
                .IsLocationNameDuplicateAsync(LocationName.Trim(), LocationId);

            isNameDuplicate = isDuplicate;

            ValidateName(true);
        }

        partial void OnLocationNameChanged(string value)
        {
            debounceTimer?.Stop();
            ValidateName(false);
            debounceTimer?.Start();
        }

        private void UpdatePageTitle(bool isEditing)
        {
            PageTitle = UserMessages.GetPageTitle(currentLocation, "location", isEditing, currentLocation?.Name);
        }

        private void ValidateName(bool fromDuplicateName)
        {
            if (string.IsNullOrEmpty(LocationName) || fromDuplicateName)
            {
                ValidateProperty(LocationName, nameof(LocationName));
                OnPropertyChanged(nameof(LocationNameError));
                OnPropertyChanged(nameof(CanSave));
            }
        }
    }
}
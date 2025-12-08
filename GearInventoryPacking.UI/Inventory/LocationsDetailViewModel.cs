using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace GearInventoryPacking.UI.Inventory
{
    [QueryProperty(nameof(LocationId), "id")]
    public partial class LocationsDetailViewModel : ObservableValidator
    {
        private readonly IStorageLocationService locationService;
        private readonly ILogger<LocationsDetailViewModel> logger;
        private StorageLocation? currentLocation;
        public string ToolbarButtonText => IsEditing ? "Save" : "Edit";
        public string ToolbarButtonIcon => IsEditing ? "save.png" : "pencil.png";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotEditing))]
        [NotifyPropertyChangedFor(nameof(CanToolbarAction))]
        [NotifyPropertyChangedFor(nameof(ToolbarButtonText))]
        [NotifyPropertyChangedFor(nameof(ToolbarButtonIcon))]
        private bool isEditing = true;
        public bool IsNotEditing => !IsEditing;

        [ObservableProperty]
        public bool isMissingTabActive = false;

        [ObservableProperty]
        private int locationId;
        [ObservableProperty]
        [Required(ErrorMessage = "Location name is required.")]
        [CustomValidation(typeof(LocationsDetailViewModel), nameof(ValidateName))]
        private string locationName = string.Empty;
        [ObservableProperty]
        private string locationDescription = string.Empty;
        [ObservableProperty]
        private bool isDescriptionExpanded = false;
        [ObservableProperty]
        private int descriptionMaxLines = 3;
        [ObservableProperty]
        private string pageTitle = "Add New Location";
        [ObservableProperty]
        private ObservableCollection<StorageContentDTO> displayContentList = [];
        private List<StorageContentDTO> currentContentList = [];
        private List<StorageContentDTO> missingContentList = [];
        public string LocationNameError => GetErrors(nameof(LocationName))?.FirstOrDefault()?.ToString() ?? string.Empty;
        //Can save if no errors, can always edit
        public bool CanToolbarAction => !HasErrors || !IsEditing;

        private bool isNameDuplicate = false;
        private IDispatcherTimer? debounceTimer; 

        public LocationsDetailViewModel(IStorageLocationService locationService,
            ILogger<LocationsDetailViewModel> logger,
            IDebounceService debouncerService)
        {
            this.locationService = locationService ?? throw new ArgumentNullException(nameof(locationService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

            debounceTimer = debouncerService.CreateAsyncDebounceTimer(TimeSpan.FromMilliseconds(250), CheckDuplicateNameAsync);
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
            debounceTimer?.Stop();
            GC.SuppressFinalize(this);
        }

        partial void OnLocationIdChanged(int oldValue, int newValue)
        {
            _ = InitializePage(newValue);
        }

        private async Task InitializePage(int id)
        {
            if (id == 0)
            {
                IsEditing = true;
                PageTitle = "Add new location";
            }
            else
            {
                await LoadLocationDetails();
                await LoadDataAsync();
                IsEditing = false;
            }
        }

        partial void OnLocationNameChanged(string value)
        {
            debounceTimer?.Stop();
            ValidateName(false);
            debounceTimer?.Start();
        }

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                if(LocationId == 0) return;

                logger.LogInformation($"Starting to load all content in {LocationName}.");
                Console.WriteLine($"Starting to load all content in {LocationName}.");

                currentContentList = (await locationService.GetItemsAndContainersCurrentlyInLocationAsync(LocationId)).ToList();
                missingContentList = (await locationService.GetItemsAndContainersMissingFromLocationAsync(LocationId)).ToList();
                UpdateContentList();
                logger.LogInformation($"Successfully loaded {LocationName} contents.");
                return;
            }
            catch(Exception e)
            {
                logger.LogError(e, $"Failed to load {LocationName} contents.");
                await Shell.Current.DisplayAlert("Error", "Failed to load contents.", "OK");
            }
        }

        public void UpdateContentList()
        {
            DisplayContentList = IsMissingTabActive ? new ObservableCollection<StorageContentDTO>(missingContentList) : new ObservableCollection<StorageContentDTO>(currentContentList);
            return;
        }

        private void ValidateName(bool fromDuplicateName)
        {
            if (string.IsNullOrEmpty(LocationName) || fromDuplicateName)
            { 
                ValidateProperty(LocationName, nameof(LocationName));
                OnPropertyChanged(nameof(LocationNameError));
                OnPropertyChanged(nameof(CanToolbarAction));
            }
        }

        private async Task LoadLocationDetails()
        {
            try
            {
                var location = await locationService.GetStorageLocationByIdAsync(LocationId);

                if (location != null)
                {
                    currentLocation = location;
                    LocationName = location.Name;
                    LocationDescription = location.Description;
                    PageTitle = $"Edit {location.Name}";
                }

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
        private async Task AddNewItem()
        {
            //TODO: Implement [2:1:7]
            await Shell.Current.DisplayAlert("Error", "Not implemented see story [2:4] ", "OK");
            //await LoadContent();
        }
        [RelayCommand]
        private async Task DeleteLocation()
        {
            await Shell.Current.DisplayAlert("Error", "Not implemented see story [2:1:7] ", "OK");
            //TODO: Implement Delete, see how it's done in list and reuse if possible?
        }

        [RelayCommand]
        private void SwitchTab(string tabName)
        {
            IsMissingTabActive = tabName == "Missing" ? true : false;
            UpdateContentList();
        }

        [RelayCommand]
        private async Task ToolbarAction()
        {
            if (IsEditing) await SaveLocation();
            
            IsEditing = !IsEditing;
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

        [RelayCommand]
        private void ToggleDescription()
        {
            IsDescriptionExpanded = !IsDescriptionExpanded;
            DescriptionMaxLines = IsDescriptionExpanded ? 100 : 3;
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
    }
}

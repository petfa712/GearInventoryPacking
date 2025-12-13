using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace GearInventoryPacking.UI.Inventory.Locations
{
    public partial class LocationsDetailViewModel : ObservableValidator, IQueryAttributable
    {
        private readonly IStorageLocationsService locationService;
        private readonly ILogger<LocationsDetailViewModel> logger;
        private List<StorageContentDTO> currentContentList = [];
        private StorageLocation? currentLocation;
        private IDispatcherTimer? debounceTimer;
        private bool isNameDuplicate = false;
        private List<StorageContentDTO> missingContentList = [];
        private string originalName = string.Empty;
        private string originalDescription = string.Empty;

        [ObservableProperty]
        private int descriptionMaxLines = 3;
        [ObservableProperty]
        private ObservableCollection<StorageContentDTO> displayContentList = [];
        [ObservableProperty]
        bool isBusy = false;
        [ObservableProperty]
        private bool isDescriptionExpanded = false;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotEditing))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        private bool isEditing = false;
        [ObservableProperty]
        private bool isMissingTabActive = false;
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

        public bool CanSave => !HasErrors;
        public bool IsNotEditing => !IsEditing;
        public string LocationNameError => GetErrors(nameof(LocationName))?.FirstOrDefault()?.ToString() ?? string.Empty;

        public LocationsDetailViewModel(IStorageLocationsService locationService,
            ILogger<LocationsDetailViewModel> logger,
            IDebounceService debouncerService)
        {
            this.locationService = locationService ?? throw new ArgumentNullException(nameof(locationService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

            debounceTimer = debouncerService.CreateAsyncDebounceTimer(TimeSpan.FromMilliseconds(250), CheckDuplicateNameAsync);
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            int id = 0;
            if (query.ContainsKey("id") && int.TryParse(query["id"].ToString(), out int parsedId))
            {
                id = parsedId;
                LocationId = id;
            }

            bool startEditing = false;
            if (query.ContainsKey("edit") && bool.TryParse(query["edit"].ToString(), out bool parsedEdit))
            {
                startEditing = parsedEdit;
            }

            _ = InitializePage(id, startEditing);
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

        //Probably doesn't need to be command?
        [RelayCommand]
        public async Task LoadDataAsync()
        {
            if(IsBusy) return;
            try
            {
                IsBusy = true;
                await LoadContentListInternal();
            }
            catch (Exception e)
            {
                logger.LogError(e, $"Failed to load {LocationName} contents.");
                await Shell.Current.DisplayAlert("Error", "Failed to load contents.", "OK");
            }
            finally { IsBusy = false; }
        }

        partial void OnLocationNameChanged(string value)
        {
            debounceTimer?.Stop();
            ValidateName(false);
            debounceTimer?.Start();
        }

        partial void OnIsEditingChanged(bool value)
        {
            UpdatePageTitle(IsEditing);
            UpdateContentList();
        }

        partial void OnIsMissingTabActiveChanged(bool value)
        {
            UpdateContentList();
        }

        [RelayCommand]
        private async Task AddNewItem()
        {
            #warning TODO: AddNewItem from location view once add item functionality is present in item detail view
            await Shell.Current.DisplayAlert("Error", "Not implemented see story [2:4] ", "OK");
            //await LoadContent();
        }

        [RelayCommand]
        private async Task DeleteContent()
        {
#warning TODO: Add content delete once item and container has delete functionality.
            await Shell.Current.DisplayAlert("Delete", $"Delete ContentName (Not Implemented Yet)", "OK");
            //Remember to still have a gui check, check contianer empty, ask and all of that. 
        }

        [RelayCommand]
        private async Task MoveContent()
        {
#warning add move content once functionality is implemented
            await Shell.Current.DisplayAlert("Move", $"Move ContentName (Not Implemented Yet)", "OK");
        }

        [RelayCommand]
        private async Task GoToContentDetails()
        {
            await Shell.Current.DisplayAlert("Go to", $"Go to ContentName (Not Implemented Yet)", "OK");
#warning add go to content once functionality is implemented
        }

        [RelayCommand]
        private async Task CancelEdit()
        {
            bool isDirty = LocationName != originalName ||
                   LocationDescription != originalDescription;

            if (isDirty)
            {
                bool discard = await Shell.Current.DisplayAlert(
                    "Discard Changes?",
                    "You have unsaved changes. Are you sure you want to discard them?",
                    "Discard",
                    "Keep Editing");

                if (!discard) return;
            }

            if(IsNewLocation(LocationId))
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            LocationName = originalName ?? string.Empty;
            LocationDescription = originalDescription ?? string.Empty;

            IsEditing = false;
        }

        [RelayCommand]
        private async Task DeleteLocation()
        {
            if (currentLocation == null)
            {
                logger.LogError($"Delete called on locaiton {LocationName} with a null pointer");
                await Shell.Current.DisplayAlert("Error", "An unexpected error occured during delete.", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }
            else if (currentLocation.CurrentContainers.Count != 0 || currentLocation.DefaultContainers.Count != 0 ||
                currentLocation.CurrentItems.Count != 0 || currentLocation.DefaultItems.Count != 0)
            {
                await Shell.Current.DisplayAlert("Cannot delete", $"Location {currentLocation.Name} still has content. Cannot delete a location with contents.", "OK");
                return;
            }

            bool confirm = await Shell.Current.DisplayAlert("Confirm delete", $"Are you sure you want to delete {currentLocation.Name}?", "Yes", "No");

            if (confirm)
            {
                try
                {
                    logger.LogInformation($"Attempting to delete location {currentLocation.Name} with ID: {currentLocation.Id}");
                    await locationService.DeleteLocationAsync(currentLocation.Id);
                    await Shell.Current.GoToAsync(nameof(LocationsListPage));
                }
                catch (CannotDeleteLocationException ex)
                {
                    await Shell.Current.DisplayAlert("Cannot Delete", ex.Message, "OK");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Failed to delete location ID {currentLocation.Id}");
                    await Shell.Current.DisplayAlert("Error", "An unexpected error occured during deletion.", "OK");
                }
            }
        }

        [RelayCommand]
        private void Edit()
        {
            originalName = LocationName;
            originalDescription = LocationDescription;

            IsEditing = true;
        }

        [RelayCommand]
        private async Task GoBack()
        {
            await Shell.Current.GoToAsync("..");
        }

        [RelayCommand]
        private async Task Save()
        {
            await SaveLocation();
            IsEditing = false;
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
        private void SwitchTab(string tabName)
        {
            IsMissingTabActive = tabName == "Missing";
        }

        [RelayCommand]
        private void ToggleDescription()
        {
            IsDescriptionExpanded = !IsDescriptionExpanded;
            DescriptionMaxLines = IsDescriptionExpanded ? 100 : 3;
        }

        private async Task LoadContentListInternal()
        {
            if (currentLocation == null || IsNewLocation(currentLocation.Id)) return;

            logger.LogInformation($"Starting to load all content in {currentLocation.Id}.");

            currentContentList = (await locationService.GetItemsAndContainersCurrentlyInLocationAsync(currentLocation.Id)).ToList();
            missingContentList = (await locationService.GetItemsAndContainersMissingFromLocationAsync(currentLocation.Id)).ToList();
            logger.LogInformation($"Successfully loaded {LocationName} contents.");
            return;
        }

        private async Task InitializePage(int id, bool startEditing)
        {
            if (IsNewLocation(id))
            {
                IsEditing = true;
            }
            else
            {
                IsBusy = true;
                try
                {
                    await LoadLocationDetailsInternal(id);
                    await LoadContentListInternal();

                    if (startEditing) Edit();
                    else
                    {
                        IsEditing = startEditing;
                        OnIsEditingChanged(IsEditing);
                    }

                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Initialization failed");
                    await Shell.Current.DisplayAlert("Error", "Could not load location.", "OK");
                    await Shell.Current.GoToAsync("..");
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private bool IsNewLocation(int id)
        {
            var newLocationId = 0;
            return id == newLocationId;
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

        private void UpdateContentList()
        {
            if(IsEditing)
            {
                DisplayContentList = [];
                return;
            }

            DisplayContentList = IsMissingTabActive ? new ObservableCollection<StorageContentDTO>(missingContentList) : 
                                                      new ObservableCollection<StorageContentDTO>(currentContentList);
            return;
        }

        private async Task LoadLocationDetails(int id)
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                await LoadLocationDetailsInternal(id);

            }
            catch (StorageLocationNotFoundException)
            {
                await Shell.Current.DisplayAlert("Error", "Could not load location data.", "OK");
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error during LoadLocation");
                await Shell.Current.DisplayAlert("Error", "Could not load location data.", "OK");
                await Shell.Current.GoToAsync("..");
            }
            finally { IsBusy = false; }
        }

        private async Task LoadLocationDetailsInternal(int id)
        {
            var location = await locationService.GetStorageLocationByIdAsync(id);

            if (location != null)
            {
                currentLocation = location;
                LocationName = location.Name;
                LocationDescription = location.Description;
            }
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

        private void UpdatePageTitle(bool isEditing)
        {
            if (currentLocation == null) PageTitle = "Add new location";
            else
            {
                PageTitle = isEditing ? $"Edit {currentLocation.Name}" : string.Empty;
            }
        }
    }
}

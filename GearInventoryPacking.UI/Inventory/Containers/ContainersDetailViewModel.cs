using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.UI.Components;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.UI.Inventory.Containers
{
    public partial class ContainersDetailViewModel : BaseContentDetailViewModel<StorageContainer>, IDisposable
    {
        private StorageContainer? currentContainer;
        private readonly IStorageContainerService containerService;
        private string originalDescription = string.Empty;
        private string originalName = string.Empty;

        public string ContainerNameError => GetErrors(nameof(ContainerName))?.FirstOrDefault()?.ToString() ?? string.Empty;
        public ContainerPickerViewModel ParentContainerPicker { get; }
        public LocationPickerViewModel HomeLocationPicker { get; }
        protected override StorageContainer? Entity => currentContainer;
        protected override int EntityId
        {
            get => ContainerId;
            set => ContainerId = value;
        }
        protected override string EntityTypeName => "Container";
        protected override string EntityName => ContainerName;
        protected override bool IsDirty =>
            ContainerName != originalName ||
            ContainerDescription != originalDescription;

        public bool IsInCorrectLocation => DefaultLocationPathDisplay == CurrentLocationPathDisplay;


        // --- Observable Properties ---

        [ObservableProperty]
        private int containerId = 0;

        [ObservableProperty]
        [Required(ErrorMessage = "Container name is required.")]
        private string containerName = string.Empty;

        [ObservableProperty]
        private string containerDescription = string.Empty;

        [ObservableProperty]
        private ObjectSize? containerSize;
        [ObservableProperty]
        private StorageLocation? selectedDefaultLocation;

        [ObservableProperty]
        private string pageTitle = string.Empty;

        [ObservableProperty]
        private string duplicateNameWarning = string.Empty;
        
        [ObservableProperty]
        private string defaultLocationPathDisplay = string.Empty;
        [ObservableProperty]
        private string currentLocationPathDisplay = string.Empty;
        [ObservableProperty]
        private Color statusBackgroundColor = Colors.Transparent;

        // --- Constructor ---
        public ContainersDetailViewModel(
            IStorageContainerService containerService,
            IStorageLocationService locationService,
            ILogger<ContainersDetailViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));

            ParentContainerPicker = new ContainerPickerViewModel(containerService, navigationService);
            HomeLocationPicker = new LocationPickerViewModel(locationService, navigationService);

            ParentContainerPicker.PropertyChanged += ParentContainerPicker_PropertyChanged;
        }

        public override void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            base.ApplyQueryAttributes(query);
            if (query.TryGetValue(NavigationKeys.ParentContainerId, out var parentObj) &&
                int.TryParse(parentObj?.ToString(), out int parentId))
            {
                _ = ParentContainerPicker.HandleSelectionReturnAsync(parentId);

                query.Remove(NavigationKeys.ParentContainerId);
            }

            if (query.TryGetValue(NavigationKeys.ParentLocationId, out var locObj) &&
                int.TryParse(locObj?.ToString(), out int locId))
            {
                // _ = HomeLocationPicker.HandleSelectionReturnAsync(locId); 
                query.Remove(NavigationKeys.ParentLocationId);
            }
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            ParentContainerPicker.PropertyChanged -= ParentContainerPicker_PropertyChanged;
        }
        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();
            if (IsEditing)
            {
                await HomeLocationPicker.RefreshOnAppearingAsync();
            }
        }

        // --- Lifecycle Overrides ---
        protected override void Edit()
        {
            originalName = ContainerName;
            originalDescription = ContainerDescription;
            base.Edit();
        }

        protected override void UndoChanges()
        {
            ContainerName = originalName;
            ContainerDescription = originalDescription;
            DuplicateNameWarning = string.Empty;
        }

        protected override string? EvaluateException(Exception ex)
        {
            return null;
        }

        protected override void OnEditingModeSet(bool value)
        {
            base.OnEditingModeSet(value);
            UpdatePageTitle(IsEditing);
            if (!value) DuplicateNameWarning = string.Empty;
        }

        // --- Data Loading ---
        protected override async Task LoadDataAsync(int id)
        {
            var container = await containerService.GetContainerWithContentAsync(id) ??
                throw new StorageContainerNotFoundException($"Container {id} not found");

            currentContainer = container;
            var currentLocationPath = await containerService.GetReadableCurrentPathAsync(container);
            var defaultLocationPath = await containerService.GetReadableDefaultPathAsync(container);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                ContainerName = currentContainer.Name;
                ContainerDescription = currentContainer.Description;
                ContainerSize = currentContainer.ContainerSize;
                CurrentLocationPathDisplay = currentLocationPath;
                DefaultLocationPathDisplay = defaultLocationPath;
                OnPropertyChanged(nameof(IsInCorrectLocation));
            });

#warning ToDo: [2:2:1]-3
            await LoadContentListsAsync();
            await InitializePickers();
        }

        private async Task InitializePickers()
        {
            await ParentContainerPicker.InitializeAsync(currentContainer?.DefaultParentContainerId, currentContainer?.Id);
            await Task.Delay(1); //Dumb solution to native maui issues. Without this, the IsEnable in the gui will null the homelocation selection. This way it does so before.
            await HomeLocationPicker.InitializeAsync(currentContainer?.DefaultStorageLocationId);
        }

        // --- Content Lists ---
        protected override IEnumerable<StorageContentDTO> GetVisibleContent(StorageContainer container)
        {
            return containerService.GetContentVisibleInContainer(container);
        }

        protected override async Task<IEnumerable<StorageContentDTO>> GetMissingContentAsync(StorageContainer container)
        {
            return await containerService.GetContentMissingFromContainerAsync(container);
        }

        // --- CRUD Operations ---

        [RelayCommand]
        private async Task CheckNameOnBlur()
        {
            if (string.IsNullOrWhiteSpace(ContainerName)) return;

            bool isDuplicate = await containerService.IsContainerNameDuplicateAsync(ContainerName.Trim(), ContainerId);

            if (isDuplicate)
            {
                DuplicateNameWarning = "This name is already in use (but you can still save)";
            }
        }

        protected override async Task SaveAsync()
        {
            // 1. Snapshot
#warning Save Container not implemented
            //var snapshot = currentContainer ?? new StorageContainer(ContainerName.Trim(), ContainerDescription.Trim());

            //if (HomeLocationPicker.SelectedLocation == null)
            //{
            //    await DialogService.ShowAlertAsync("Validation Error", "A Home Location is required.");
            //    return;
            //}

            // 2. SOFT VALIDATION: Check for duplicates before saving
            //bool isDuplicate = await containerService.IsContainerNameDuplicateAsync(ContainerName.Trim(), ContainerId);

            //if (isDuplicate)
            //{
            //    // Ask for permission instead of blocking
            //    bool confirm = await DialogService.ConfirmAsync(
            //        UserMessages.ConfirmTitle,
            //        $"'{ContainerName}' is already in use. Save anyway?");

            //    if (!confirm) return; // User cancelled
            //}

            //// 3. Continue with Save
            //snapshot.Id = ContainerId;
            //snapshot.Name = ContainerName.Trim();
            //snapshot.Description = ContainerDescription.Trim();
            //snapshot.DefaultLocationId = HomeLocationPicker.SelectedLocation.Id;

            //var savedContainer = await containerService.SaveOrUpdateContainerAsync(snapshot);

            //currentContainer = savedContainer;
            //ContainerId = savedContainer.Id;
            //DuplicateNameWarning = string.Empty; // Clear warning on success
        }

        // --- Commands ---

        [RelayCommand]
        private void ClearSize() => ContainerSize = null;

        //[RelayCommand]
        //private void ClearLocation() => HomeLocationPicker.SelectedLocation = null;

        [RelayCommand]
        private async Task DeleteContainer()
        {
            if (currentContainer == null)
            {
                await DialogService.ShowAlertAsync("Error", UserMessages.EntityNotFound("Container"));
                await GoBack();
                return;
            }

            await DeleteEntityAsync(
                currentContainer,
                currentContainer.Name,
                currentContainer.Id,
                (c) => containerService.DoesContainerHaveContent(c),
                async (c) => await containerService.DeleteContainerAsync(c.Id),
                onSuccess: async () => await GoBack());
        }

        [RelayCommand]
        private async Task MoveContainer()
        {
            if (currentContainer == null) return;

            await NavigationService.GoToMoveContainerAsync(currentContainer.Id);
        }

        [RelayCommand]
        private async Task ReturnToHome()
        {
            if (currentContainer == null) return;

            if (!await DialogService.ConfirmAsync("Return Home?", $"Move '{ContainerName}' back to its default location?"))
                return;

            await SafeExecuteAsync(async () =>
            {
                await containerService.MoveContainerAsync(
                    currentContainer.Id,
                    currentContainer.DefaultParentContainerId,
                    currentContainer.DefaultStorageLocationId);

                await NotificationService.ShowSnackbarAsync("Returned to Home location.");

                await LoadDataAsync(currentContainer.Id);

            }, "Failed to return container to home.");
        }


        // --- Placeholder Commands ---
        [RelayCommand]
        private async Task AddNewItem() => await Shell.Current.DisplayAlert("Error", "Not implemented yet", "OK");

        [RelayCommand]
        private async Task DeleteContent(StorageContentDTO content) => await Shell.Current.DisplayAlert("Delete", "Not Implemented", "OK");
        //if success remove(content) from allContainers and Observable collection. 

        [RelayCommand]
        private async Task GoToContentDetails(StorageContentDTO content) => await Shell.Current.DisplayAlert("Go to", "Not Implemented", "OK");
        
        [RelayCommand]
        private async Task MoveContent(StorageContentDTO content)
        {
            if(content == null) return;
            await NavigationService.GoToMoveContentAsync(content.Id, content.ContentType);
        }

        [RelayCommand]
        private async Task BringContentHere(StorageContentDTO content) => await Shell.Current.DisplayAlert("Move", "Not Implemented", "OK");
        //if success add content to list
        // --- Helpers ---
        partial void OnContainerNameChanged(string value)
        {
            if (!string.IsNullOrEmpty(DuplicateNameWarning))
            {
                DuplicateNameWarning = string.Empty;
            }

            ValidateProperty(value, nameof(ContainerName));
            OnPropertyChanged(nameof(ContainerNameError));
            OnPropertyChanged(nameof(CanSave));
        }
        private void OnParentContainerChanged()
        {
            var parent = ParentContainerPicker.SelectedContainer;

            if (parent != null)
            {
                int? parentLocationId = parent.DefaultStorageLocationId;

                if (parentLocationId.HasValue)
                {
                    var location = HomeLocationPicker.AvailableLocations
                                    .FirstOrDefault(l => l.Id == parentLocationId);
                    HomeLocationPicker.SelectedLocation = location;
                }
                else
                {
                    HomeLocationPicker.SelectedLocation = null;
                }
            }
        }

        private void ParentContainerPicker_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ContainerPickerViewModel.SelectedContainer))
            {
                OnParentContainerChanged();
            }
        }

        private void UpdatePageTitle(bool isEditing)
        {
            PageTitle = UserMessages.GetPageTitle(currentContainer, "Container", isEditing, currentContainer?.Name);
        }

    }
}
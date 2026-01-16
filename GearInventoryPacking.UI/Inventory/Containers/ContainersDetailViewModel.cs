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
using GearInventoryPacking.Core.Interfaces;

namespace GearInventoryPacking.UI.Inventory.Containers
{
    public partial class ContainersDetailViewModel : BaseContentDetailViewModel<StorageContainer>, IDisposable
    {
        private StorageContainer? currentContainer;
        private readonly IStorageContainerService containerService;
        private readonly IInventoryMovementService movementService;
        private string originalDescription = string.Empty;
        private string originalName = string.Empty;
        private ObjectSize? originalSize = null;
        private int? originalDefaultStorageLocationId = null;
        private StorageContainer? originalDefaultParentContainer = null;
        private bool goBackAfterSave = false;

        public string ContainerNameError => GetErrors(nameof(ContainerName))?.FirstOrDefault()?.ToString() ?? string.Empty;
        public ContainerPickerViewModel ParentContainerPicker { get; }
        public LocationPickerViewModel HomeLocationPicker { get; }
        protected override StorageContainer? Entity => currentContainer;
        protected override int EntityId
        {
            get => ContainerId;
            set => ContainerId = value;
        }
        protected override InventoryContentType EntityType => InventoryContentType.Container;
        protected override string EntityName => ContainerName;
        protected override bool IsDirty =>
            ContainerName != originalName ||
            ContainerDescription != originalDescription ||
            ContainerSize != originalSize ||
            ParentContainerPicker.SelectedContainer != originalDefaultParentContainer ||
            HomeLocationPicker.SelectedLocation?.Id != originalDefaultStorageLocationId ||
            TagHelper.HasChanges;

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
        [ObservableProperty]
        private TagLogicHelper tagHelper = new();

        // --- Constructor ---
        public ContainersDetailViewModel(
            IStorageContainerService containerService,
            IStorageLocationService locationService,
            ILogger<ContainersDetailViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService,
            IInventoryMovementService inventoryMovementService,
            IItemService itemService)
            : base(logger, dialogService, navigationService, notificationService, inventoryMovementService, containerService, itemService)
        {
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));
            this.movementService = inventoryMovementService ?? throw new ArgumentNullException(nameof(inventoryMovementService));

            ParentContainerPicker = new ContainerPickerViewModel(containerService, navigationService);
            HomeLocationPicker = new LocationPickerViewModel(locationService, navigationService);
        }

        public override void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            base.ApplyQueryAttributes(query);
            if (query.TryGetValue(NavigationKeys.ParentContainerId, out var parentObj) &&
                int.TryParse(parentObj?.ToString(), out int parentId))
            {
                _ = ParentContainerPicker.HandleSelectionReturnAsync(parentId);

                var containerLocationId = ParentContainerPicker?.SelectedContainer?.DefaultStorageLocationId;
                HomeLocationPicker.HandleSelectionReturnAsync(containerLocationId);

                query.Remove(NavigationKeys.ParentContainerId);

                goBackAfterSave |= currentContainer == null;
            }

            if (query.TryGetValue(NavigationKeys.ParentLocationId, out var locObj) &&
                int.TryParse(locObj?.ToString(), out int parentLocationId))
            {
                HomeLocationPicker.HandleSelectionReturnAsync(parentLocationId);

                query.Remove(NavigationKeys.ParentLocationId);
                goBackAfterSave |= currentContainer == null;
            }
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
        }
        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();

        }

        // --- Lifecycle Overrides ---
        protected override void Edit()
        {
            originalName = ContainerName;
            originalDescription = ContainerDescription;
            originalSize = ContainerSize;
            originalDefaultParentContainer = ParentContainerPicker.SelectedContainer;
            originalDefaultStorageLocationId = HomeLocationPicker.SelectedLocation?.Id;
            TagHelper.CreateSnapshot();
            base.Edit();
        }

        protected override void UndoChanges()
        {
            ContainerName = originalName;
            ContainerDescription = originalDescription;
            ContainerSize = originalSize;
            ParentContainerPicker.SelectedContainer = originalDefaultParentContainer;
            HomeLocationPicker.HandleSelectionReturnAsync(originalDefaultStorageLocationId);
            TagHelper.UndoChanges();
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
            var globalTags = await containerService.GetAllTagsAsync();

            if (!IsNewItem)
            {
                var container = await containerService.GetContainerWithContentAsync(id) ??
                    throw new StorageContainerNotFoundException($"Container {id} not found");

                currentContainer = container;
                var currentLocationPath = await containerService.GetReadableCurrentPathAsync(container);
                var defaultLocationPath = await containerService.GetReadableDefaultPathAsync(container);

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    ContainerName = currentContainer.Name;
                    ContainerDescription = currentContainer.Description ?? string.Empty;
                    ContainerSize = currentContainer.ContainerSize;
                    CurrentLocationPathDisplay = currentLocationPath;
                    DefaultLocationPathDisplay = defaultLocationPath;
                    OnPropertyChanged(nameof(IsInCorrectLocation));
                });

                await LoadContentListsAsync();

                var entityTags = currentContainer.ContainerTags.Select(ct => new TagDTO
                {
                    Id = ct.Tag.Id,
                    Name = ct.Tag.Name,
                    ColorHex = ct.Tag.ColorHex
                });

                TagHelper.Initialize(entityTags, globalTags);
            }

            else
            {
                TagHelper.Initialize(new List<TagDTO>(), globalTags);
            }

            await InitializePickers();
        }

        private async Task InitializePickers()
        {
            await ParentContainerPicker.InitializeAsync(currentContainer?.DefaultParentContainerId, currentContainer?.Id);
            var selectedContainer = ParentContainerPicker?.SelectedContainer;
            await HomeLocationPicker.InitializeAsync(selectedContainer == null ?
                currentContainer?.DefaultStorageLocationId :
                selectedContainer.CurrentStorageLocationId);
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
        private void BringExisting()
        {
            NavigationService.GoToBringContentHereAsync(ContainerId, EntityType);
        }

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
            ValidateAllProperties();
            if (HasErrors) return;

            bool isDuplicate = await containerService.IsContainerNameDuplicateAsync(ContainerName.Trim(), ContainerId);

            if (isDuplicate)
            {
                bool confirm = await DialogService.ConfirmAsync(
                    "Confirm name",
                    $"'{ContainerName}' is already in use. Save anyway?");

                if (!confirm) return;
            }

            var containerName = ContainerName.Trim();
            var containerDescription = ContainerDescription.Trim();
            var parentContainerId = ParentContainerPicker.SelectedContainer?.Id;
            var parentLocationId = HomeLocationPicker.SelectedLocation?.Id;

            StorageContainer snapshot;

            if (currentContainer == null)
            {
                snapshot = new StorageContainer(
                    containerName,
                    containerDescription,
                    ContainerSize,
                    parentContainerId,
                    parentLocationId);
            }
            else
            {
                snapshot = currentContainer;
                snapshot.Name = containerName;
                snapshot.Description = containerDescription;
                snapshot.DefaultStorageLocationId = parentLocationId;
                snapshot.ContainerSize = ContainerSize;
                snapshot.DefaultParentContainerId = parentContainerId;
            }

            var savedContainer = await containerService.SaveOrUpdateContainerAsync(snapshot, TagHelper.Tags);

            if (currentContainer == null)
            {
                CurrentLocationPathDisplay = await containerService.GetReadableCurrentPathAsync(savedContainer);
            }

            DefaultLocationPathDisplay = await containerService.GetReadableDefaultPathAsync(savedContainer);
            OnPropertyChanged(nameof(IsInCorrectLocation));
            currentContainer = savedContainer;
            ContainerId = savedContainer.Id;

            DuplicateNameWarning = string.Empty;

            if (goBackAfterSave)
            {
                await NavigationService.GoBackAsync();
            }
        }

        // --- Commands ---


        [RelayCommand]
        private void ClearSize() => ContainerSize = null;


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

            if (!await DialogService.ReturnContainerToHomeAsync(currentContainer.Name, currentContainer.DefaultPath))
                return;

            await SafeExecuteAsync(async () =>
            {
                await movementService.MoveContentAsync(
                    currentContainer.Id,
                    EntityType,
                    currentContainer.DefaultParentContainerId,
                    currentContainer.DefaultStorageLocationId);

                await NotificationService.ShowSnackbarAsync("Returned to Home location.");

                await LoadDataAsync(currentContainer.Id);

            }, "Failed to return container to home.");
        }


        // --- Placeholder Commands ---
        [RelayCommand]
        private async Task AddNewItem() => await Shell.Current.DisplayAlert("Error", "Not implemented yet", "OK");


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

        private void UpdatePageTitle(bool isEditing)
        {
            PageTitle = UserMessages.GetPageTitle(currentContainer, "Container", isEditing, currentContainer?.Name);
        }
    }
}
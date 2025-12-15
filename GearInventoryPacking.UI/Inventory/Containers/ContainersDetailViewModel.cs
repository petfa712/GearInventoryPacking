using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.GUIServices;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Graphics;
using System.ComponentModel.DataAnnotations;

namespace GearInventoryPacking.UI.Inventory.Containers
{
    public partial class ContainersDetailViewModel : BaseContentDetailViewModel<StorageContainer>, IDisposable
    {
        private StorageContainer? currentContainer;
        private readonly IStorageContainerService containerService;
        private string originalDescription = string.Empty;
        private string originalName = string.Empty;

        public string ContainerNameError => GetErrors(nameof(ContainerName))?.FirstOrDefault()?.ToString() ?? string.Empty;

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

        // --- Observable Properties ---

        [ObservableProperty]
        private int containerId = 0;

        [ObservableProperty]
        [Required(ErrorMessage = "Container name is required.")]
        // REMOVED: [CustomValidation] for duplicates. We now handle this softly.
        private string containerName = string.Empty;

        [ObservableProperty]
        private string containerDescription = string.Empty;

        [ObservableProperty]
        private string pageTitle = string.Empty;

        // NEW: Soft Warning Text (Bind this to a Label with TextColor="Orange")
        [ObservableProperty]
        private string duplicateNameWarning = string.Empty;

        // --- Status Card Properties ---
        [ObservableProperty]
        private string statusIcon = string.Empty;
        [ObservableProperty]
        private string statusText = string.Empty;
        [ObservableProperty]
        private string currentLocationPathDisplay = string.Empty;
        [ObservableProperty]
        private Color statusBackgroundColor = Colors.Transparent;

        // --- Constructor ---
        public ContainersDetailViewModel(
            IStorageContainerService containerService,
            ILogger<ContainersDetailViewModel> logger,
            // REMOVED: IDebounceService (not needed for blur/save checks)
            IDialogService dialogService,
            INotificationService notificationService)
            : base(logger, dialogService, notificationService)
        {
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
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
            DuplicateNameWarning = string.Empty; // Clear warning on undo
        }

        protected override string? EvaluateException(Exception ex)
        {
            // We no longer catch duplicate exceptions as errors here, 
            // since we allow saving them with confirmation.
            return null;
        }

        protected override void OnEditingModeSet(bool value)
        {
            base.OnEditingModeSet(value);
            UpdatePageTitle(IsEditing);
            if (!value) DuplicateNameWarning = string.Empty; // Clear warning when leaving edit mode
        }

        // --- Data Loading ---
        protected override async Task LoadDataAsync(int id)
        {
            var container = await containerService.GetStorageContainerByIdAsync(id) ??
                throw new StorageContainerNotFoundException($"Container {id} not found");

            currentContainer = container;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                ContainerName = currentContainer.Name;
                ContainerDescription = currentContainer.Description;
                UpdateStatusDisplay();
            });

            LoadContentLists();
        }

        private void UpdateStatusDisplay()
        {
            if (currentContainer == null) return;

            // Placeholder logic for In Place / Misplaced
            bool isInPlace = true;
            CurrentLocationPathDisplay = "Garage › Top Shelf";

            if (isInPlace)
            {
                StatusIcon = "✅";
                StatusText = "In Place";
                StatusBackgroundColor = Color.FromRgba("#E8F5E9");
            }
            else
            {
                StatusIcon = "⚠️";
                StatusText = "Misplaced";
                StatusBackgroundColor = Color.FromRgba("#FFF3E0");
            }
        }

        // --- Content Lists ---
        protected override IEnumerable<StorageContentDTO> GetVisibleContent(StorageContainer container)
        {
            return containerService.GetContentVisibleInContainer(container);
        }

        protected override IEnumerable<StorageContentDTO> GetMissingContent(StorageContainer container)
        {
            return containerService.GetContentMissingFromContainer(container);
        }

        // --- CRUD Operations ---

        // NEW: Check for duplicate when the user leaves the text field
        [RelayCommand]
        private async Task CheckNameOnBlur()
        {
            if (string.IsNullOrWhiteSpace(ContainerName)) return;

            // The user left the field. Check DB now.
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

            //var savedContainer = await containerService.SaveOrUpdateContainerAsync(snapshot);

            //currentContainer = savedContainer;
            //ContainerId = savedContainer.Id;
            //DuplicateNameWarning = string.Empty; // Clear warning on success
        }

        // --- Commands ---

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
            await Shell.Current.DisplayAlert("Move", $"Moving {ContainerName}...", "OK");
        }

        // --- Placeholder Commands ---
        [RelayCommand]
        private async Task AddNewItem() => await Shell.Current.DisplayAlert("Error", "Not implemented yet", "OK");

        [RelayCommand]
        private async Task DeleteContent(StorageContentDTO content) => await Shell.Current.DisplayAlert("Delete", "Not Implemented", "OK");

        [RelayCommand]
        private async Task GoToContentDetails(StorageContentDTO content) => await Shell.Current.DisplayAlert("Go to", "Not Implemented", "OK");

        [RelayCommand]
        private async Task MoveContent(StorageContentDTO content) => await Shell.Current.DisplayAlert("Move", "Not Implemented", "OK");

        // --- Helpers ---
        partial void OnContainerNameChanged(string value)
        { // 1. Clear the warning immediately on any keystroke.
            // The user is changing the name, so the old warning is no longer relevant.
            if (!string.IsNullOrEmpty(DuplicateNameWarning))
            {
                DuplicateNameWarning = string.Empty;
            }

            // 2. Validate [Required] rule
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
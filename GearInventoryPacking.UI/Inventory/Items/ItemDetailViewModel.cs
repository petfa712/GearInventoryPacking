using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using GearInventoryPacking.UI.Components;
using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Extensions;

namespace GearInventoryPacking.UI.Inventory.Items
{
    public partial class ItemDetailViewModel(
        IItemService itemService,
        IStorageContainerService containerService,
        IStorageLocationService locationService,
        IInventoryMovementService movementService,
        ILogger<ItemDetailViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService) : BaseDetailViewModel(logger, dialogService, navigationService, notificationService), IDisposable
    {
        private Item? currentItem;
        private readonly IItemService itemService = itemService;
        private readonly IInventoryMovementService movementService = movementService;

        private bool goBackAfterSave = false;
        private string originalName = string.Empty;
        private string originalDescription = string.Empty;
        private StorageContainer? originalParentContainer;
        private int? originalLocationId;
        private uint? originalAmount;
        private double originalWeight;

        [ObservableProperty]
        private string duplicateNameWarning = string.Empty;

        [ObservableProperty]
        private int itemId;

        [ObservableProperty]
        [Required(ErrorMessage = "Item name is required.")]
        private string itemName = string.Empty;

        public string ItemNameError => GetErrors(nameof(ItemName))?.FirstOrDefault()?.ToString() ?? string.Empty;

        [ObservableProperty]
        private string itemDescription = string.Empty;

        [ObservableProperty]
        private uint? itemAmount = 1;

        [ObservableProperty]
        private double itemWeight = 0;

        [ObservableProperty]
        private TagLogicHelper tagHelper = new();

        [ObservableProperty]
        private List<PathNode> currentLocationPathDisplay = [];
        [ObservableProperty]
        private List<PathNode> defaultLocationPathDisplay = [];

        [ObservableProperty]
        private string pageTitle = string.Empty;

        public bool IsInCorrectLocation => currentItem is not null && 
            (currentItem.CurrentContainerId.HasValue?
            currentItem?.CurrentContainerId == currentItem?.DefaultContainerId :
            currentItem?.DefaultContainerId == null && currentItem?.CurrentStorageLocationId == currentItem?.DefaultStorageLocationId);

        public ContainerPickerViewModel ParentContainerPicker { get; } = new ContainerPickerViewModel(containerService, navigationService);
        public LocationPickerViewModel HomeLocationPicker { get; } = new LocationPickerViewModel(locationService, navigationService);

        // --- Base Class Overrides ---
        protected override int EntityId { get => ItemId; set => ItemId = value; }
        protected override InventoryContentType EntityType => InventoryContentType.Item;
        protected override string EntityName => ItemName;
        protected override bool IsDirty =>
            ItemName != originalName ||
            ItemDescription != originalDescription ||
            ParentContainerPicker.SelectedContainer != originalParentContainer ||
            HomeLocationPicker.SelectedLocation?.Id != originalLocationId ||
            ItemAmount != originalAmount ||
            ItemWeight != originalWeight ||
            TagHelper.HasChanges;

        // Called by the page's IQueryAttributable implementation when returning from the
        // "pick a parent container/location" sub-flow - independent of LoadAsync, since
        // the two can arrive in the same navigation (e.g. "add item inside this container").
        public async Task ApplyParentSelectionAsync(int? parentContainerId, int? parentLocationId)
        {
            // Not wrapped in SafeExecuteAsync: this runs concurrently with LoadAsync's own
            // fire-and-forget call from the same ApplyQueryAttributes (both are called
            // without awaiting each other), and SafeExecuteAsync's IsBusy guard is set
            // synchronously before LoadAsync's first real await - wrapping this call too
            // would make it see IsBusy already true and silently no-op.
            if (parentContainerId.HasValue)
            {
                await ParentContainerPicker.HandleSelectionReturnAsync(parentContainerId.Value);

                var containerLocationId = ParentContainerPicker.SelectedContainer?.DefaultStorageLocationId;
                HomeLocationPicker.HandleSelectionReturn(containerLocationId);

                goBackAfterSave |= currentItem == null;
            }

            if (parentLocationId.HasValue)
            {
                HomeLocationPicker.HandleSelectionReturn(parentLocationId);

                goBackAfterSave |= currentItem == null;
            }
        }

        protected override async Task LoadDataAsync(int id)
        {
            var globalTags = await itemService.GetAllTagsAsync();

            if (!IsNewItem)
            {
                var item = await itemService.GetItemByIdAsync(id) ??
                           throw new ItemNotFoundException($"Item with ID: {id} not found.");

                currentItem = item;

                var currentPath = await itemService.GetReadableCurrentPathAsync(item);
                var defaultPath = await itemService.GetReadableDefaultPathAsync(item);

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    ItemName = item.Name;
                    ItemDescription = item.Description ?? string.Empty;
                    CurrentLocationPathDisplay = currentPath;
                    DefaultLocationPathDisplay = defaultPath;
                    ItemWeight = item.WeightGrams;
                    ItemAmount = item.Amount;
                    OnPropertyChanged(nameof(IsInCorrectLocation));
                });

                var entityTags = item.ItemTags.Select(it => TagFactory.Create(it.Tag));
                TagHelper.Initialize(entityTags, globalTags);
            }
            else
            {
                TagHelper.Initialize(currentTags: [], globalTags);
            }

            await InitializePickers();
        }

        private async Task InitializePickers()
        {
            await ParentContainerPicker.InitializeAsync(currentItem?.DefaultContainerId, isDefaultContainer: true);

            var selectedContainer = ParentContainerPicker.SelectedContainer;
            await HomeLocationPicker.InitializeAsync(selectedContainer == null ?
                currentItem?.DefaultStorageLocationId :
                selectedContainer.DefaultStorageLocationId);
        }

        protected override void Edit()
        {
            originalName = ItemName;
            originalDescription = ItemDescription;
            originalParentContainer = ParentContainerPicker.SelectedContainer;
            originalLocationId = HomeLocationPicker.SelectedLocation?.Id;
            originalAmount = ItemAmount;
            originalWeight = ItemWeight;
            TagHelper.CreateSnapshot();
            base.Edit();
        }

        protected override void UndoChanges()
        {
            ItemName = originalName;
            ItemDescription = originalDescription;
            ParentContainerPicker.SelectedContainer = originalParentContainer;
            HomeLocationPicker.HandleSelectionReturn(originalLocationId);
            ItemAmount = originalAmount;
            ItemWeight = originalWeight;
            TagHelper.UndoChanges();
            DuplicateNameWarning = string.Empty;
        }

        protected override void OnEditingModeSet(bool value)
        {
            base.OnEditingModeSet(value);
            PageTitle = UserMessages.GetPageTitle(currentItem, "Item", IsEditing, currentItem?.Name);
            if (!value) DuplicateNameWarning = string.Empty;
        }

        partial void OnItemNameChanged(string value)
        {
            if (!string.IsNullOrEmpty(DuplicateNameWarning))
            {
                DuplicateNameWarning = string.Empty;
            }

            ValidateProperty(value, nameof(ItemName));
            OnPropertyChanged(nameof(ItemNameError));
            OnPropertyChanged(nameof(CanSave));
        }

        protected override async Task SaveAsync()
        {
            ValidateAllProperties();
            if (HasErrors) return;

            bool isDuplicate = await itemService.IsItemNameDuplicateAsync(ItemName.Trim(), ItemId);

            if (isDuplicate)
            {
                bool confirm = await DialogService.ConfirmAsync(
                    "Confirm name",
                    $"'{ItemName}' is already in use. Save anyway?");

                if (!confirm) return;
            }

            Item snapshot = CaptureItemSnapshot();

            var savedItem = await itemService.SaveOrUpdateItemAsync(snapshot, TagHelper.Tags);

            currentItem = savedItem;
            ItemId = savedItem.Id;

            CurrentLocationPathDisplay = await itemService.GetReadableCurrentPathAsync(savedItem);
            DefaultLocationPathDisplay = await itemService.GetReadableDefaultPathAsync(savedItem);
            OnPropertyChanged(nameof(IsInCorrectLocation));
            DuplicateNameWarning = string.Empty;

            if (goBackAfterSave)
            {
                await NavigationService.GoBackAsync();
            }
        }

        private Item CaptureItemSnapshot()
        {
            var name = ItemName.Trim();
            var description = ItemDescription.Trim();
            var parentContainerId = ParentContainerPicker.SelectedContainer?.Id;
            var locationId = HomeLocationPicker.SelectedLocation?.Id;

            Item snapshot;
            if (currentItem == null)
            {
                snapshot = new Item(
                    name,
                    description,
                    ItemAmount,
                    ItemWeight,
                    parentContainerId,
                    locationId,
                    ParentContainerPicker.SelectedContainer?.CurrentStorageLocationId);
            }
            else
            {
                snapshot = currentItem;
                snapshot.Name = name;
                snapshot.Description = description;
                snapshot.DefaultContainerId = parentContainerId;
                snapshot.DefaultStorageLocationId = locationId;
                snapshot.Amount = ItemAmount;
                snapshot.WeightGrams = ItemWeight;
            }

            return snapshot;
        }

        [RelayCommand]
        private async Task CheckNameOnBlur()
        {
            if (string.IsNullOrWhiteSpace(ItemName)) return;

            bool isDuplicate = await itemService.IsItemNameDuplicateAsync(ItemName.Trim(), ItemId);

            if (isDuplicate)
            {
                DuplicateNameWarning = "This name is already in use (but you can still save)";
            }
        }

        [RelayCommand]
        private async Task DeleteItem()
        {
            if (currentItem == null) return;
            var itemId = currentItem.Id;

            await DeleteEntityAsync(
                currentItem.Name,
                itemId,
                EntityType.GetDescription(),
                null,
                id => itemService.DeleteItemAsync(id),
                onSuccess: async () => await GoBack());
        }

        [RelayCommand]
        private async Task MoveItem()
        {
            if (currentItem == null) return;
            await NavigationService.GoToMoveItemAsync(currentItem.Id);
        }

        [RelayCommand]
        private async Task ReturnToHome()
        {
            if (currentItem == null) return;

            var defaultLocationPathString = string.Join(" > ", DefaultLocationPathDisplay.Select(n => n.Name));

            if (!await DialogService.ReturnItemToHomeAsync(currentItem.Name, defaultLocationPathString))
                return;

            await SafeExecuteAsync(async () =>
            {
                await movementService.MoveContentAsync(
                    currentItem.Id,
                    InventoryContentType.Item,
                    currentItem.DefaultContainerId,
                    currentItem.DefaultStorageLocationId);

                await NotificationService.ShowSnackbarAsync("Returned to Home.");
                await LoadDataAsync(currentItem.Id);
            }, "Failed to return item home");
        }

        public void Dispose() => GC.SuppressFinalize(this);
    }
}
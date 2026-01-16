using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.UI.Components;

namespace GearInventoryPacking.UI.Inventory.Items
{
    public partial class ItemDetailViewModel : BaseDetailViewModel, IDisposable
    {
        private Item? currentItem;
        private readonly IItemService itemService;
        private readonly IStorageContainerService containerService;
        private readonly IStorageLocationService locationService;
        private readonly IInventoryMovementService movementService;

        private bool goBackAfterSave = false;
        private string originalName = string.Empty;
        private string originalDescription = string.Empty;
        private StorageContainer? originalParentContainer;
        private int? originalLocationId;
        private uint? originalAmount;
        private double originalWeight;

        // --- Properties ---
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
        private string currentLocationPathDisplay = string.Empty;
        [ObservableProperty]
        private string defaultLocationPathDisplay = string.Empty;

        [ObservableProperty]
        private string pageTitle = string.Empty;

        public bool IsInCorrectLocation => DefaultLocationPathDisplay == CurrentLocationPathDisplay;

        // Pickers
        public ContainerPickerViewModel ParentContainerPicker { get; }
        public LocationPickerViewModel HomeLocationPicker { get; }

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

        public ItemDetailViewModel(
            IItemService itemService,
            IStorageContainerService containerService,
            IStorageLocationService locationService,
            IInventoryMovementService movementService,
            ILogger<ItemDetailViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.itemService = itemService;
            this.containerService = containerService;
            this.locationService = locationService;
            this.movementService = movementService;

            ParentContainerPicker = new ContainerPickerViewModel(containerService, navigationService);
            HomeLocationPicker = new LocationPickerViewModel(locationService, navigationService);
        }

        // --- Lifecycle ---

        public override async Task OnAppearingAsync()
        {
            // For items, we usually just load data once or when navigation params change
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

                goBackAfterSave |= currentItem == null;
            }

            if (query.TryGetValue(NavigationKeys.ParentLocationId, out var locObj) &&
                int.TryParse(locObj?.ToString(), out int parentLocationId))
            {
                HomeLocationPicker.HandleSelectionReturnAsync(parentLocationId);

                query.Remove(NavigationKeys.ParentLocationId);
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

                // Paths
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

                // Tags
                var entityTags = item.ItemTags.Select(it => new TagDTO
                {
                    Id = it.Tag.Id,
                    Name = it.Tag.Name,
                    ColorHex = it.Tag.ColorHex
                });
                TagHelper.Initialize(entityTags, globalTags);
            }
            else
            {
                // New Item Defaults
                TagHelper.Initialize(new List<TagDTO>(), globalTags);
            }

            await InitializePickers();
        }

        private async Task InitializePickers()
        {
            await ParentContainerPicker.InitializeAsync(currentItem?.DefaultContainerId, null); // No excluded ID for items

            var selectedContainer = ParentContainerPicker.SelectedContainer;
            await HomeLocationPicker.InitializeAsync(selectedContainer == null ?
                currentItem?.DefaultStorageLocationId :
                selectedContainer.CurrentStorageLocationId);
        }

        // --- Edit Mode ---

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
            HomeLocationPicker.HandleSelectionReturnAsync(originalLocationId);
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

        // --- CRUD ---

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

            var name = ItemName.Trim() ?? "";
            var description = ItemDescription.Trim() ?? "";
            var parentContainerId = ParentContainerPicker.SelectedContainer?.Id;
            var locationId  = HomeLocationPicker.SelectedLocation?.Id;

            // Snapshot
            Item snapshot;
            if (currentItem == null)
            {
                snapshot = new Item(
                    name,
                    description,
                    ItemAmount,
                    ItemWeight,
                    parentContainerId,
                    locationId);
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

            //Save via Service
            //Important: Ensure ItemService has SaveOrUpdateItemAsync(Item, IEnumerable<TagDTO>)
            var savedItem = await itemService.SaveOrUpdateItemAsync(snapshot, TagHelper.Tags);

            currentItem = savedItem;
            ItemId = savedItem.Id;

            // Refresh Paths
            CurrentLocationPathDisplay = await itemService.GetReadableCurrentPathAsync(savedItem);
            DefaultLocationPathDisplay = await itemService.GetReadableDefaultPathAsync(savedItem);
            OnPropertyChanged(nameof(IsInCorrectLocation));
            DuplicateNameWarning = string.Empty;

            if (goBackAfterSave)
            {
                await NavigationService.GoBackAsync();
            }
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

            await DeleteEntityAsync(
                currentItem,
                currentItem.Name,
                currentItem.Id,
                null,
                async (i) => await itemService.DeleteItemAsync(i.Id),
                onSuccess: async () => await GoBack());
        }

        [RelayCommand]
        private async Task MoveItem()
        {
            if (currentItem == null) return;
            //await NavigationService.GoToMoveItemAsync(currentItem.Id);
        }

        [RelayCommand]
        private async Task ReturnToHome()
        {
            if (currentItem == null) return;

            // Logic similar to container return...
            if (!await DialogService.ReturnToHomeAsync(currentItem.Name, DefaultLocationPathDisplay))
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
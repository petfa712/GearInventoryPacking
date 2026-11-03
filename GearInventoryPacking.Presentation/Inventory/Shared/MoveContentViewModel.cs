using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Components;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Inventory.Shared
{
    public partial class MoveContentViewModel : AppViewModel, IDisposable
    {
        private readonly IStorageContainerService containerService;
        private readonly IItemService itemService;
        private readonly IInventoryMovementService movementService;

        [ObservableProperty]
        private string pageTitle = "Move";

        [ObservableProperty]
        private string itemName = string.Empty;

        [ObservableProperty]
        private InventoryContentType contentType;

        [ObservableProperty]
        private int entityId;

        public ContainerPickerViewModel TargetContainerPicker { get; }
        public LocationPickerViewModel TargetLocationPicker { get; }

        public MoveContentViewModel(
            IStorageContainerService containerService,
            IStorageLocationService storageLocationService,
            IItemService itemService,
            ILogger<MoveContentViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService,
            IInventoryMovementService movementService,
            IMainThreadDispatcher dispatcher)
            : base(logger, dialogService, navigationService, notificationService, dispatcher)
        {
            this.containerService = containerService;
            this.itemService = itemService;
            this.movementService = movementService;

            TargetContainerPicker = new ContainerPickerViewModel(containerService, navigationService);
            TargetLocationPicker = new LocationPickerViewModel(storageLocationService, navigationService, dispatcher);

            TargetContainerPicker.PropertyChanged += TargetContainerPicker_PropertyChanged;
        }

        // Called by the page's IQueryAttributable implementation on the initial
        // navigation to this page (not on returning from the target-container picker -
        // that's ApplyTargetContainerSelectionAsync instead).
        public async Task LoadAsync(int entityId, InventoryContentType contentType)
        {
            EntityId = entityId;
            ContentType = contentType;
            await InitializeAsync();
        }

        // Called by the page's IQueryAttributable implementation when returning from the
        // target-container picker - does not reload the move details, same as before.
        public async Task ApplyTargetContainerSelectionAsync(int containerId)
        {
            await TargetContainerPicker.HandleSelectionReturnAsync(containerId);
        }

        private async Task InitializeAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                if (ContentType == InventoryContentType.Container)
                {
                    var container = await containerService.GetStorageContainerByIdAsync(EntityId);
                    ItemName = container.Name;

                    await TargetContainerPicker.InitializeAsync(container.CurrentParentContainerId, isDefaultContainer: false, excludedId: container.Id);
                    await TargetLocationPicker.InitializeAsync(container.CurrentStorageLocationId);
                }
                else if (ContentType == InventoryContentType.Item) 
                { 
                    var item = await itemService.GetItemByIdAsync(EntityId);
                    ItemName = item.Name;

                    await TargetContainerPicker.InitializeAsync(item.CurrentContainerId, isDefaultContainer: false);
                    await TargetLocationPicker.InitializeAsync(item.CurrentStorageLocationId);
                }

                PageTitle = $"Move {ItemName}";
            }, "Failed to load move details");
        }

        [RelayCommand]
        private async Task Move()
        {
            await SafeExecuteAsync(async () =>
            {
                int? targetContainerId = TargetContainerPicker.SelectedContainer?.Id;
                int? targetLocationId = TargetLocationPicker.SelectedLocation?.Id;

                await movementService.MoveContentAsync(EntityId, ContentType, targetContainerId, targetLocationId);

                await NotificationService.ShowSnackbarAsync($"{ItemName} moved successfully.");
                await NavigationService.GoBackAsync();

            }, "Error moving content");
        }

        [RelayCommand]
        private async Task Cancel()
        {
            await NavigationService.GoBackAsync();
        }

        private void TargetContainerPicker_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ContainerPickerViewModel.SelectedContainer))
            {
                OnTargetContainerChanged();
            }
        }

        private void OnTargetContainerChanged()
        {
            var parent = TargetContainerPicker.SelectedContainer;

            if (parent != null)
            {
                int? parentLocationId = parent.CurrentStorageLocationId;

                if (parentLocationId.HasValue)
                {
                    var location = TargetLocationPicker.AvailableLocations
                                    .FirstOrDefault(l => l.Id == parentLocationId);
                    TargetLocationPicker.SelectedLocation = location;
                }
                else
                {
                    TargetLocationPicker.ClearLocation();
                }
            }
        }

        public void Dispose()
        {
            TargetContainerPicker.PropertyChanged -= TargetContainerPicker_PropertyChanged;
            GC.SuppressFinalize(this);
        }
    }
}
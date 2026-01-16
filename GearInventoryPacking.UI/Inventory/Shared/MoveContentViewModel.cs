using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Components;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.UI.Inventory.Shared
{
    public partial class MoveContentViewModel : AppViewModel, IDisposable, IQueryAttributable
    {
        private readonly IStorageContainerService containerService;
        private readonly IItemService itemService; 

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
            INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.containerService = containerService;
            this.itemService = itemService;

            TargetContainerPicker = new ContainerPickerViewModel(containerService, navigationService);
            TargetLocationPicker = new LocationPickerViewModel(storageLocationService, navigationService);

            TargetContainerPicker.PropertyChanged += TargetContainerPicker_PropertyChanged;
        }

        public async void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue(NavigationKeys.ParentContainerId, out var parentObj) &&
                int.TryParse(parentObj?.ToString(), out int parentId))
            {
                await TargetContainerPicker.HandleSelectionReturnAsync(parentId);
                query.Remove(NavigationKeys.ParentContainerId);
                return;
            }

            if (query.TryGetValue(NavigationKeys.EntityId, out var idObj) && int.TryParse(idObj.ToString(), out int id))
            {
                EntityId = id;
            }

            if (query.TryGetValue(NavigationKeys.ContentType, out var typeObj) && Enum.TryParse(typeObj.ToString(), out InventoryContentType type))
            {
                ContentType = type;
            }

            await InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                if (ContentType == InventoryContentType.Container)
                {
                    var container = await containerService.GetStorageContainerByIdAsync(EntityId);
                    ItemName = container.Name;

                    await TargetContainerPicker.InitializeAsync(container.CurrentParentContainerId, excludedId: container.Id);
                    await TargetLocationPicker.InitializeAsync(container.CurrentStorageLocationId);
                }
                else if (ContentType == InventoryContentType.Item) 
                { 
                    var item = await itemService.GetItemByIdAsync(EntityId);
                    ItemName = item.Name;

                    await TargetContainerPicker.InitializeAsync(item.CurrentContainerId);
                    await TargetLocationPicker.InitializeAsync(item.CurrentStorageLocationId);
                }

                PageTitle = $"Move {ItemName}";
            }, "Failed to load move details");
        }

        [RelayCommand]
        private async Task Move()
        {
            if (TargetContainerPicker.SelectedContainer == null && TargetLocationPicker.SelectedLocation == null)
            {
                await DialogService.ShowAlertAsync("Selection Required", "Please select a destination Container or Location.");
                return;
            }

            await SafeExecuteAsync(async () =>
            {
                int? targetContainerId = TargetContainerPicker.SelectedContainer?.Id;
                int? targetLocationId = TargetLocationPicker.SelectedLocation?.Id;

                if (ContentType == InventoryContentType.Container)
                {
                    await containerService.MoveContainerAsync(EntityId, targetContainerId, targetLocationId);
                }
                else if (ContentType == InventoryContentType.Item)
                {
                    await itemService.MoveItemAsync(EntityId, targetContainerId, targetLocationId);
                }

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
            }
        }

        public void Dispose()
        {
            TargetContainerPicker.PropertyChanged -= TargetContainerPicker_PropertyChanged;
            GC.SuppressFinalize(this);
        }
    }
}
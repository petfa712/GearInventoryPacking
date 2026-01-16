using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.Converters;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class BaseContentDetailViewModel<TEntity> : BaseDetailViewModel
        where TEntity : class
    {
        private readonly IInventoryMovementService movementService;
        private readonly IStorageContainerService containerService;
        private readonly IItemService itemService;
        protected abstract TEntity? Entity { get; }

        private List<StorageContentDTO> visibleContentList = [];
        private List<StorageContentDTO> missingContentList = [];

        public bool IsFabVisible => !IsEditing && !IsMissingTabActive;

        [ObservableProperty]
        private ObservableCollection<StorageContentDTO> displayContentList = [];
        [ObservableProperty]
        private string emptyStateMessage = string.Empty;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsFabVisible))]
        private bool isMissingTabActive = false;
        [ObservableProperty]
        private bool isListEmpty;

        protected BaseContentDetailViewModel(ILogger logger, IDialogService dialogService,
            INavigationService navigationService, INotificationService notificationService, 
            IInventoryMovementService inventoryMovementService,
            IStorageContainerService storageContainerService,
            IItemService itemService)
            : base(logger, dialogService, navigationService, notificationService) 
        {
            this.movementService = inventoryMovementService ?? throw new ArgumentNullException(nameof(inventoryMovementService));
            this.containerService = storageContainerService ?? throw new ArgumentNullException(nameof(storageContainerService));
            this.itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
        }

        protected abstract IEnumerable<StorageContentDTO> GetVisibleContent(TEntity entity);
        protected abstract Task<IEnumerable<StorageContentDTO>> GetMissingContentAsync(TEntity entity);

        [RelayCommand]
        private async Task AddNewContainer()
        {
            await NavigationService.GoToAddNewContainerAsync(EntityId, EntityType);
        }

        [RelayCommand]
        private async Task AddNewItem()
        {
            await NavigationService.GoToAddNewItemAsync(EntityId, EntityType);
        }

        [RelayCommand]
        private void BringExisting()
        {
            NavigationService.GoToBringContentHereAsync(EntityId, EntityType);
        }

        [RelayCommand]
        protected async Task DeleteContent(StorageContentDTO content)
        {
            if (content == null) return;

            if (content.ContentType == InventoryContentType.Container)
            {
                var container = await containerService.GetContainerWithContentAsync(content.Id);

                await DeleteEntityAsync(
                    container,
                    container.Name,
                    container.Id,
                    c => containerService.DoesContainerHaveContent(c),
                    async c => await containerService.DeleteContainerAsync(c.Id),
                    onSuccess: () =>
                    {
                        SyncListsAfterAction(content, shouldBeVisible: false);
                        NotificationService.ShowSnackbarAsync($"{content.Name} successfully deleted.");
                    });
            }
            else if(content.ContentType == InventoryContentType.Item) 
            {
                var item = await itemService.GetItemByIdAsync(content.Id);
                await DeleteEntityAsync(
                    item,
                    item.Name,
                    item.Id,
                    hasContentCheck: null,
                    deleteAction: async i => await itemService.DeleteItemAsync(i.Id),
                    onSuccess: () =>
                    {
                        SyncListsAfterAction(content, shouldBeVisible: false);
                        NotificationService.ShowSnackbarAsync($"{content.Name} successfully deleted.");
                    });                    
            }
        }

        [RelayCommand]
        private async Task GoToContentDetails(StorageContentDTO content)
        {
            if (content == null) return;

            await NavigationService.GoToContentDetailsAsync(content.Id, content.ContentType);
        }


        [RelayCommand]
        private async Task MoveContent(StorageContentDTO content)
        {
            if (content == null) return;
            await NavigationService.GoToMoveContentAsync(content.Id, content.ContentType);
        }

        [RelayCommand]
        private async Task ReturnContentHome(StorageContentDTO content)
        {
            if (content == null) return;

            if (!await DialogService.ReturnContainerToHomeAsync(content.Name, content.LocationPath))
                return;

            await SafeExecuteAsync(async () =>
            {
                await movementService.MoveContentAsync(
                    content.Id,
                    content.ContentType,
                    content.DefaultContainer,
                    content.DefaultLocation);

                await NotificationService.ShowSnackbarAsync("Returned to Home location.");

                bool shouldBecomeVisible = content.DefaultContainer == EntityId;

                SyncListsAfterAction(content, shouldBecomeVisible);

            }, "Failed to return container to home.");
        }

        [RelayCommand]
        protected void SwitchTab(string tabName)
        {
            IsMissingTabActive = tabName == "Missing";
        }

        // --- Helpers ---

        protected async Task LoadContentListsAsync()
        {
            if (IsNewItem || Entity == null) return;

            var entityTypeName = EnumDescriptionConverter.Convert(EntityType) ?? string.Empty;
            Logger.LogInformation($"Loading content for {entityTypeName} {EntityId}.");

            var visibleRaw = GetVisibleContent(Entity);
            var missingRaw = await GetMissingContentAsync(Entity);

            var naturalSort = new NaturalStringComparer();

            var sortedVisible = visibleRaw.OrderBy(x => x.Name, naturalSort).ToList();
            var sortedMissing = missingRaw.OrderBy(x => x.Name, naturalSort).ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                visibleContentList = sortedVisible;
                missingContentList = sortedMissing;

                UpdateContentList();
            });

            Logger.LogInformation($"Loaded {visibleContentList.Count} items.");
        }

        partial void OnIsMissingTabActiveChanged(bool value) => UpdateContentList();

        protected override void OnEditingModeSet(bool value)
        {
            base.OnEditingModeSet(value);
            UpdateContentList();
            OnPropertyChanged(nameof(IsFabVisible));
        }

        private void UpdateContentList()
        {
            if (IsEditing)
            {
                DisplayContentList.Clear();
                IsListEmpty = false;
                return;
            }

            if(IsMissingTabActive)
            {
                DisplayContentList = new ObservableCollection<StorageContentDTO>(missingContentList);
            }
            else
            {
                DisplayContentList = new ObservableCollection<StorageContentDTO>(visibleContentList);
            }

            EmptyStateMessage = UserMessages.GetEmptyStateMessage("contents", IsMissingTab: IsMissingTabActive);
            IsListEmpty = DisplayContentList.Count == 0;
        }

        private void SyncListsAfterAction(StorageContentDTO content, bool shouldBeVisible)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (shouldBeVisible) visibleContentList.Add(content);
                else visibleContentList.Remove(content);

                missingContentList.Remove(content);
                DisplayContentList.Remove(content);
                IsListEmpty = DisplayContentList.Count == 0;
            });
        }
    }
}
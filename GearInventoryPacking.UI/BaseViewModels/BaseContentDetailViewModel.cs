using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.Converters;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class BaseContentDetailViewModel<TEntity>(ILogger logger, IDialogService dialogService,
        INavigationService navigationService, INotificationService notificationService,
        IInventoryMovementService inventoryMovementService,
        IStorageContainerService storageContainerService,
        IItemService itemService) : BaseDetailViewModel(logger, dialogService, navigationService, notificationService)
        where TEntity : class
    {
        private readonly IInventoryMovementService movementService = inventoryMovementService ?? throw new ArgumentNullException(nameof(inventoryMovementService));
        private readonly IStorageContainerService containerService = storageContainerService ?? throw new ArgumentNullException(nameof(storageContainerService));
        private readonly IItemService itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
        protected abstract TEntity? Entity { get; }

        private List<StorageContentDTO> visibleContentList = [];
        private List<StorageContentDTO> missingContentList = [];

        public bool HasMissingContent => missingContentList.Count > 0;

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

        protected abstract Task<IEnumerable<StorageContentDTO>> GetVisibleContentAsync(TEntity entity);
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

            Func<int, Task<bool>>? hasContentCheck = null;
            Func<int, Task> deleteAction;
            string contentType = string.Empty;

            switch (content.ContentType)
            {
                case InventoryContentType.Container:
                    hasContentCheck = id => containerService.DoesContainerHaveContentAsync(id);
                    deleteAction = id => containerService.DeleteContainerAsync(id);
                    contentType = InventoryContentType.Container.GetDescription();
                    break;

                case InventoryContentType.Item:
                    deleteAction = id => itemService.DeleteItemAsync(id);
                    contentType = InventoryContentType.Item.GetDescription();
                    break;
                default:
                    return;
            }

            await DeleteEntityAsync(
                content.Name,  
                content.Id,
                contentType,
                hasContentCheck,
                deleteAction,
                onSuccess: () =>
                {
                    SyncListsAfterAction(content, shouldBeVisible: false);
                    NotificationService.ShowSnackbarAsync($"{content.Name} successfully deleted.");
                });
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

            if (!await DialogService.ReturnContainerToHomeAsync(content.Name, content.DefaultPath))
                return;

            await SafeExecuteAsync(async () =>
            {
                await movementService.MoveContentAsync(
                    content.Id,
                    content.ContentType,
                    content.DefaultContainerId,
                    content.DefaultLocationId);

                await NotificationService.ShowSnackbarAsync("Returned to Home location.");
                
                bool shouldBecomeVisible = (EntityType == InventoryContentType.Container && content.DefaultContainerId == EntityId) || 
                (EntityType == InventoryContentType.Location && content.DefaultContainerId == null && content.DefaultLocationId == EntityId);

                SyncListsAfterAction(content, shouldBecomeVisible);

            }, "Failed to return container to home.");
        }

        [RelayCommand]
        private async Task SendMisplacedContentHome(StorageContentDTO content)
        {
            if (content == null) return;

            if (!await DialogService.ReturnContainerToHomeAsync(content.Name, content.DefaultPath))
                return;

            var defaultContainerId = content.DefaultContainerId;

            await SafeExecuteAsync(async () =>
            {
                await movementService.MoveContentAsync(
                content.Id,
                content.ContentType,
                content.DefaultContainerId,
                defaultContainerId == null ? content.DefaultLocationId : null);

                await NotificationService.ShowSnackbarAsync($"{content.Name} returned home.");

                SyncListsAfterAction(content, shouldBeVisible: false);
            }, "Failed to return container to home.");
        }

        [RelayCommand]
        protected void SwitchTab(string tabName)
        {
            IsMissingTabActive = tabName == "Missing";
        }


        protected async Task LoadContentListsAsync()
        {
            if (IsNewItem || Entity == null) return;

            var entityTypeName = EnumDescriptionConverter.Convert(EntityType) ?? string.Empty;
            Logger.LogInformation("Loading content for {entityTypeName} {EntityId}.", entityTypeName, EntityId);

            var visibleRaw = await GetVisibleContentAsync(Entity);
            var missingRaw = await GetMissingContentAsync(Entity);

            var naturalSort = new NaturalStringComparer();

            var sortedVisible = visibleRaw.OrderBy(x => x.Name, naturalSort).ToList();
            var sortedMissing = missingRaw.OrderBy(x => x.Name, naturalSort).ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                visibleContentList = sortedVisible;
                missingContentList = sortedMissing;
                OnPropertyChanged(nameof(HasMissingContent));

                UpdateContentList();
            });

            Logger.LogInformation("Loaded {visibleContentList.Count} items.", visibleContentList.Count);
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
                OnPropertyChanged(nameof(IsFabVisible));
                OnPropertyChanged(nameof(HasMissingContent));
                IsListEmpty = DisplayContentList.Count == 0;
            });
        }
    }
}
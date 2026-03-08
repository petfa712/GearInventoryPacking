using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory.Shared
{
    public partial class GlobalSearchViewModel : BaseListViewModel<StorageContentDTO>
    {
        private readonly ISharedInventoryService inventoryService;
        private readonly IStorageLocationService locationService;
        private readonly IStorageContainerService containerService;
        private readonly IItemService itemService;

        [ObservableProperty]
        private BulkObservableCollection<StorageContentDTO> filteredContent = [];
        protected override BulkObservableCollection<StorageContentDTO> FilteredItemsTarget
        {
            get => FilteredContent;
            set => FilteredContent = value;
        }

        private readonly List<StorageContentDTO> allContent = [];
        protected override List<StorageContentDTO> AllItemsTarget => allContent;

        public GlobalSearchViewModel(
            ISharedInventoryService inventoryService,
            ILogger<GlobalSearchViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService,
            IStorageLocationService locationService,
            IStorageContainerService containerService,
            IItemService itemService) :
            base(logger, dialogService, navigationService, notificationService)
        {
            this.inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
            this.locationService = locationService;
            this.containerService = containerService;
            this.itemService = itemService;
            EmptyStateMessage = "Search for gear, containers, or locations...";
        }

        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();
            await LoadGlobalContentCommand.ExecuteAsync(null);
        }

        [RelayCommand]
        private async Task LoadGlobalContent()
        {
            await SafeExecuteAsync(async () =>
            {
                var results = await inventoryService.GetAllGlobalInventoryAsync();

                SetData(results, x => x.Name, new NaturalStringComparer());

            }, "Failed to load global inventory.");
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
                case InventoryContentType.Location:
                    hasContentCheck = id => locationService.DoesLocationHaveContentAsync(id);
                    deleteAction = id => locationService.DeleteLocationAsync(id);
                    contentType = InventoryContentType.Location.GetDescription();
                    break;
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
                    SyncListsAfterDelete(content);
                    NotificationService.ShowSnackbarAsync($"{content.Name} successfully deleted.");
                });
        }

        protected override bool FilterCriterion(StorageContentDTO item, string searchTerms)
        {
            if (string.IsNullOrWhiteSpace(searchTerms)) return true;

            bool nameMatch = item.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool subtitleMatch = !string.IsNullOrEmpty(item.Subtitle) &&
                                 item.Subtitle.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool tagMatch = item.Tags != null &&
                            item.Tags.Any(t => t.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase));

            return nameMatch || subtitleMatch || tagMatch;
        }


        [RelayCommand]
        private async Task GoToEntityDetail(StorageContentDTO entity)
        {
            if (entity == null) return;

            await NavigationService.CloseModalAsync();

            await (entity.ContentType switch
            {
                InventoryContentType.Item => NavigationService.GoToViewItemAsync(entity.Id),
                InventoryContentType.Container => NavigationService.GoToViewContainerAsync(entity.Id),
                InventoryContentType.Location => NavigationService.GoToViewLocationAsync(entity.Id),
                _ => Task.CompletedTask
            });
        }

        [RelayCommand]
        private async Task MoveEntity(StorageContentDTO entity)
        {
            if (entity == null) return;
            await NavigationService.GoToMoveContentAsync(entity.Id, entity.ContentType);
        }

        [RelayCommand]
        private async Task GoToEditLocation(StorageContentDTO entity)
        {
            if (entity == null) return;
            await NavigationService.GoToEditLocationAsync(entity.Id);
        }

        protected override async Task GoBack()
        {
            await NavigationService.CloseModalAsync();
        }

        private void SyncListsAfterDelete(StorageContentDTO content)
        {
            allContent.Remove(content);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                FilteredContent.Remove(content);
            });
        }
    }
}
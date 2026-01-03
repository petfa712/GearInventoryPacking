using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.Core.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.Core.Interfaces;

namespace GearInventoryPacking.UI.Inventory.Items
{
    public partial class ItemsListViewModel : BaseListViewModel<Item>
    {
        private readonly IItemService itemService;

        [ObservableProperty]
        private ObservableCollection<Item> filteredItems = [];

        protected override ObservableCollection<Item> FilteredItemsTarget
        {
            get => FilteredItems;
            set => FilteredItems = value;
        }

        private readonly List<Item> allItems = [];
        protected override List<Item> AllItemsTarget => allItems;

        public ItemsListViewModel(
            IItemService itemService,
            ILogger<ItemsListViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));
        }

        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();
            await LoadItemsCommand.ExecuteAsync(null);
        }

        [RelayCommand]
        private async Task LoadItems()
        {
            await SafeExecuteAsync(async () =>
            {
                Logger.LogInformation("Loading items...");

                var itemList = await itemService.GetAllItemsAsync();

                EmptyStateMessage = UserMessages.GetEmptyStateMessage("items", itemList.Count());

                SetData(itemList, x => x.Name, new NaturalStringComparer());

                Logger.LogInformation($"Loaded {allItems.Count} items.");

            }, "Failed to load items.");
        }

        protected override bool FilterCriterion(Item item, string searchTerms)
        {
            if (string.IsNullOrWhiteSpace(searchTerms)) return true;

            bool nameMatch = item.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool descMatch = item.Description != null &&
                             item.Description.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool tagMatch = item.ItemTags != null &&
                            item.ItemTags.Any(it => it.Tag.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase));

            return nameMatch || descMatch || tagMatch;
        }

        [RelayCommand]
        private async Task DeleteItem(Item item)
        {
            if (item == null) return;

            await DeleteEntityAsync(
                item,
                item.Name,
                item.Id,
                hasContentCheck: (_) => false,
                deleteAction: async (i) => await itemService.DeleteItemAsync(i.Id),
                onSuccess: () =>
                {
                    allItems.Remove(item);
                    ApplyFilter();
                });
        }

        // --- Navigation Commands ---
        // Note: Ensure these methods exist in your INavigationService, 
        // or use the generic NavigateToAsync("ItemDetailPage", ...)

        [RelayCommand]
        private async Task GoToAddItem()
        {
            //await NavigationService.GoToAddNewItemAsync();
        }

        [RelayCommand]
        private async Task GoToEditItem(Item item)
        {
            if (item == null) return;
            //await NavigationService.GoToEditItemAsync(item.Id);
        }

        [RelayCommand]
        private async Task GoToViewItem(Item item)
        {
            if (item == null) return;
            //await NavigationService.GoToViewItemAsync(item.Id);
        }

        [RelayCommand]
        private async Task MoveItem(Item item)
        {
            if (item == null) return;
            //await NavigationService.GoToMoveItemAsync(item.Id);
        }
    }
}
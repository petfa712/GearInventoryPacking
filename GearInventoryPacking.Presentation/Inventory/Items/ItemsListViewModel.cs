using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Core.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using GearInventoryPacking.Presentation.Helpers;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;

namespace GearInventoryPacking.Presentation.Inventory.Items
{
    public partial class ItemsListViewModel(
        IItemService itemService,
        ILogger<ItemsListViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher) : BaseListViewModel<Item>(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        private readonly IItemService itemService = itemService ?? throw new ArgumentNullException(nameof(itemService));

        [ObservableProperty]
        private BulkObservableCollection<Item> filteredItems = [];

        protected override BulkObservableCollection<Item> FilteredItemsTarget
        {
            get => FilteredItems;
            set => FilteredItems = value;
        }

        private readonly List<Item> allItems = [];
        protected override List<Item> AllItemsTarget => allItems;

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

                EmptyStateMessage = UserMessages.GetEmptyStateMessage("items", itemList.Count);

                SetData(itemList, x => x.Name, new NaturalStringComparer());

                Logger.LogInformation("Loaded {allItems.Count} items.", allItems.Count);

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
            var itemId = item.Id;

            await DeleteEntityAsync(
                item.Name,
                itemId,
                InventoryContentType.Item.GetDescription(),
                null,
                deleteAction: id => itemService.DeleteItemAsync(id),
                onSuccess: () =>
                {
                    allItems.Remove(item);
                    ApplyFilter();
                });
        }

        [RelayCommand]
        private async Task GoToAddItem()
        {
            await NavigationService.GoToAddNewItemAsync();
        }

        [RelayCommand]
        private async Task GoToEditItem(Item item)
        {
            if (item == null) return;
            await NavigationService.GoToEditItemAsync(item.Id);
        }

        [RelayCommand]
        private async Task GoToViewItem(Item item)
        {
            if (item == null) return;
            await NavigationService.GoToViewItemAsync(item.Id);
        }

        [RelayCommand]
        private async Task MoveItem(Item item)
        {
            if (item == null) return;
            await NavigationService.GoToMoveItemAsync(item.Id);
        }
    }
}
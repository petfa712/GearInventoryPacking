using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using GearInventoryPacking.UI.BaseViewModels;
using Microsoft.Extensions.Logging;
using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.Menus
{
    public partial class InventoryMenuViewModel : AppViewModel
    {
        private readonly IDatabaseService databaseService;

        [ObservableProperty]
        private ObservableCollection<MenuItem> menuOptions;

        [ObservableProperty]
        private string searchText = string.Empty;

        public InventoryMenuViewModel(ILogger<InventoryMenuView> logger, IDialogService dialogService, INavigationService navigationService, INotificationService notificationService,
            IDatabaseService databaseService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.databaseService = databaseService;

            MenuOptions =
            [
                new("Locations" , "📍", "LOCATIONS"),
                new("Containers" , "📦", "CONTAINERS"),
                new("Items", "🥾", "ITEMS")
            ];
        }


        [RelayCommand]
        private async Task HandleSelection(MenuItem item)
        {
            if (item == null) return;

            await SafeExecuteAsync(async () =>
            {
                switch (item.Action.ToUpper())
                {
                    case "LOCATIONS":
                        await NavigationService.GoToLocationListAsync();
                        break;
                    case "CONTAINERS":
                        await NavigationService.GoToContainerListAsync();
                        break;
                    case "ITEMS":
                        await NavigationService.GoToItemListAsync();
                        break;
                }
            }, "Failed to navigate to category");
        }

        [RelayCommand]
        private async Task AddLocation() => await NavigationService.GoToAddNewLocationAsync();

        [RelayCommand]
        private async Task AddContainer() => await NavigationService.GoToAddNewContainerAsync();

        [RelayCommand]
        private async Task AddItem() => await NavigationService.GoToAddNewItemAsync();

        partial void OnSearchTextChanged(string value)
        {
            // You could implement "search as you type" here, 
            // or wait for the SearchCommand to trigger a global search page.
        }

        [RelayCommand]
        private async Task GoToGlobalSearch()
        {
            if (string.IsNullOrWhiteSpace(SearchText)) return;
            //await NavigationService.GoToGlobalSearchAsync(SearchText);
        }
    }
}

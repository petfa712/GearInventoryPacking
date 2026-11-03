using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using GearInventoryPacking.Presentation.BaseViewModels;
using Microsoft.Extensions.Logging;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;

namespace GearInventoryPacking.Presentation.Menus
{
    public partial class InventoryMenuViewModel : AppViewModel
    {
        [ObservableProperty]
        private ObservableCollection<MenuItem> menuOptions;

        [ObservableProperty]
        private string searchText = string.Empty;

        public InventoryMenuViewModel(ILogger<InventoryMenuViewModel> logger, IDialogService dialogService, INavigationService navigationService, INotificationService notificationService, IMainThreadDispatcher dispatcher)
            : base(logger, dialogService, navigationService, notificationService, dispatcher)
        {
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

        [RelayCommand]
        private async Task AddNew(MenuItem menuOption)
        {
            if (menuOption == null) return;

            await SafeExecuteAsync(async () =>
            {
                switch (menuOption.Action.ToUpper())
                {
                    case "LOCATIONS":
                        await NavigationService.GoToAddNewLocationAsync();
                        break;
                    case "CONTAINERS":
                        await NavigationService.GoToAddNewContainerAsync();
                        break;
                    case "ITEMS":
                        await NavigationService.GoToAddNewItemAsync();
                        break;
                }
            }, "Failed to navigate to category");
        }

        [RelayCommand]
        private async Task GoToGlobalSearch()
        {
            await NavigationService.GoToGlobalSearchAsync();
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Containers;
using System.Collections.ObjectModel;
using GearInventoryPacking.UI.Inventory.Items;
using CommunityToolkit.Maui.Storage;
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

        public InventoryMenuViewModel(ILogger<InventoryMenuView> logger, IDialogService dialogService, INavigationService navigationService, INotificationService notificationService,
            IDatabaseService databaseService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.databaseService = databaseService;

            MenuOptions = new ObservableCollection<MenuItem>
            {
                new("Add new", "plus.png", "ADD"),
                new("Locations" , "location.png", "LOCATIONS"),
                new("Containers" , "box.png", "CONTAINERS"),
                new("Items", "gear.png", "ITEMS"),
                new("Search All Inventory", "search.png", "SEARCH"),
                new("Export", "", "EXPORT"),
                new("Import", "", "IMPORT")
            };
        }

        [RelayCommand]
        private async Task HandleSelection(MenuItem item)
        {
            switch (item.Action)
            {
                case "SEARCH":
                    // TODO: Implement
                    Console.WriteLine("Global Search..");
                    break;
                case "LOCATIONS":
                    await Shell.Current.GoToAsync(nameof(LocationsListPage));
                    break;
                case "CONTAINERS":
                    await Shell.Current.GoToAsync(nameof(ContainersListPage));
                    break;
                case "ITEMS":
                    await Shell.Current.GoToAsync(nameof(ItemsListPage));
                    break;
                case "EXPORT":
                    await ExportData();
                    break;
                case "IMPORT":
                    await ImportData();
                    break;
                default:
                    await Shell.Current.DisplayAlert("Coming Soon", $"{item.Title} is not yet implemented", "OK");
                    break;
            }
        }

        private async Task GoToAddNew()
        {
            string action = await Shell.Current.DisplayActionSheet(
                "Add new",
                "Cancel",
                null,
                "Item", "Container", "Location");
            switch (action)
            {
                case "Location":
                    await Shell.Current.GoToAsync(nameof(LocationsDetailPage));
                    break;
                default:
                    await Shell.Current.DisplayAlert("Coming Soon", $"Not implemented yet", "OK");
                    break;
            }
        }

        [RelayCommand]
        public async Task ExportData()
        {
            await SafeExecuteAsync(async () =>
            {
                using var stream = await databaseService.GenerateExportStreamAsync();

                var fileName = $"Loadout{DateTime.Now:yyyyMMdd}.db";
                var result = await FileSaver.Default.SaveAsync(fileName, stream, CancellationToken.None);

                if (result.IsSuccessful)
                {
                    await NotificationService.ShowSnackbarAsync($"Exported to {result.FilePath}");
                }
            }, "Failed to export database");
        }

        [RelayCommand]
        public async Task ImportData()
        {
            bool isConfirmed = await Shell.Current.DisplayAlert("Confirm Import",
                "This will delete ALL current data and replace it with the imported database. Continue?", "Yes", "Cancel");

            if (!isConfirmed) return;

            var filename = string.Empty;
            await SafeExecuteAsync(async () =>
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Select a database to import (.db)"
                });

                if (result == null) return;

                filename = result.FileName ?? string.Empty;
                using var stream = await result.OpenReadAsync();
                await databaseService.RestoreDatabaseAsync(stream);

                await Shell.Current.DisplayAlert("Success", "Import complete. The app will now close, please restart the app.", "OK");

                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }, "The file you selected is not a Gear Inventory backup.", $"Could not import file {filename}." );
        }
    }
}

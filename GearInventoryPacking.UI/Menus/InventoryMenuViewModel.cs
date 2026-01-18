using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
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

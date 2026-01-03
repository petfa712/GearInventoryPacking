using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Containers;
using System.Collections.ObjectModel;
using GearInventoryPacking.UI.Inventory.Items;

namespace GearInventoryPacking.UI.Menus
{
    public partial class InventoryMenuViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<MenuItem> menuOptions;

        public InventoryMenuViewModel()
        {
            MenuOptions = new ObservableCollection<MenuItem>
            {
                new("Add new", "plus.png", "ADD"),
                new("Locations" , "location.png", "LOCATIONS"),
                new("Containers" , "box.png", "CONTAINERS"),
                new("Items", "gear.png", "ITEMS"),
                new("Search All Inventory", "search.png", "SEARCH")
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
                    //Ändra till en form direkt i den här rutan?
                    await Shell.Current.GoToAsync(nameof(LocationsDetailPage));
                    break;
                default:
                    await Shell.Current.DisplayAlert("Coming Soon", $"Not implemented yet", "OK");
                    break;
            }
        }

    }
}

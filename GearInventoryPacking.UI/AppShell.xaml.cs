using GearInventoryPacking.UI.Inventory.Containers;
using GearInventoryPacking.UI.Inventory.Items;
using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Shared;
using GearInventoryPacking.UI.Inventory.Tags;

namespace GearInventoryPacking.UI
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(LocationsDetailPage), typeof(LocationsDetailPage));
            Routing.RegisterRoute(nameof(LocationsListPage), typeof(LocationsListPage));
            Routing.RegisterRoute(nameof(ContainersListPage), typeof(ContainersListPage));
            Routing.RegisterRoute(nameof(ContainersDetailPage), typeof(ContainersDetailPage));
            Routing.RegisterRoute(nameof(ContainerSelectionPage), typeof(ContainerSelectionPage));
            Routing.RegisterRoute(nameof(MoveContentPage), typeof(MoveContentPage));
            Routing.RegisterRoute(nameof(InventorySelectionPage), typeof(InventorySelectionPage));
            Routing.RegisterRoute(nameof(ItemsListPage), typeof(ItemsListPage));
            Routing.RegisterRoute(nameof(ItemDetailPage), typeof(ItemDetailPage));
            Routing.RegisterRoute(nameof(GlobalSearchPage), typeof(GlobalSearchPage));
            Routing.RegisterRoute(nameof(TagContentPage), typeof(TagContentPage));
            Routing.RegisterRoute(nameof(AddTagToGearPage), typeof(AddTagToGearPage));
        }
    }
}

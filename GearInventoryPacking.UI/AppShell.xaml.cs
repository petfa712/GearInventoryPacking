using GearInventoryPacking.UI.Inventory.Containers;
using GearInventoryPacking.UI.Inventory.Items;
using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Shared;
using GearInventoryPacking.UI.Inventory.Tags;
using GearInventoryPacking.UI.Packing;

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
            Routing.RegisterRoute(nameof(PackingSelectPage), typeof(PackingSelectPage));
            Routing.RegisterRoute(nameof(PackingGatherPage), typeof(PackingGatherPage));
            Routing.RegisterRoute(nameof(PackingBagsPage), typeof(PackingBagsPage));
            Routing.RegisterRoute(nameof(PackingPackPage), typeof(PackingPackPage));
            Routing.RegisterRoute(nameof(PackingReturnPage), typeof(PackingReturnPage));
        }
    }
}

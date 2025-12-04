using GearInventoryPacking.UI.Inventory;

namespace GearInventoryPacking.UI
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            //Routing.RegisterRoute(nameof(LocationDetailPage), typeof(LocationDetailPage));
            Routing.RegisterRoute(nameof(LocationsListPage), typeof(LocationsListPage));
        }
    }
}


namespace GearInventoryPacking.UI.Menus;

public partial class InventoryMenuView : ContentPage
{
    private readonly InventoryMenuViewModel viewModel;
    public InventoryMenuView(InventoryMenuViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    //private void MenuItem_Tapped(object sender, TappedEventArgs e)
    //{
    //    var itemText = e.Parameter as string;

    //    if (itemText == "📍 Manage Locations")
    //    {
    //        viewModel.GoToLocationsCommand.Execute(null);
    //    }
    //    else if (itemText == "+ Add new")
    //    {
    //        viewModel.GoToAddNewCommand.Execute(null);
    //    }
    //}
}
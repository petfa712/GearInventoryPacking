namespace GearInventoryPacking.UI.Inventory.Shared;

public partial class MoveContentPage : ContentPage
{
    public MoveContentPage(MoveContentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
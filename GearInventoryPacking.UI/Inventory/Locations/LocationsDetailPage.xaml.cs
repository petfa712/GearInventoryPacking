namespace GearInventoryPacking.UI.Inventory.Locations;

public partial class LocationsDetailPage : ContentPage
{
	private readonly LocationsDetailViewModel viewModel;
	public LocationsDetailPage(LocationsDetailViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		this.viewModel = viewModel;
	}
    protected override bool OnBackButtonPressed()
    {
        if (viewModel.IsEditing)
        {
            MainThread.BeginInvokeOnMainThread(() => viewModel.CancelEditCommand.Execute(null));
        }
        else
        {
            viewModel.GoBackCommand.Execute(null);
        }
        return true;
    }
}


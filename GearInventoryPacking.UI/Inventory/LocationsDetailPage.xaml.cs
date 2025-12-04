namespace GearInventoryPacking.UI.Inventory;

public partial class LocationsDetailPage : ContentPage
{
	//private readonly LocationsDetailViewModel viewModel;
	public LocationsDetailPage(LocationsDetailViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		//this.viewModel = viewModel;
	}
}
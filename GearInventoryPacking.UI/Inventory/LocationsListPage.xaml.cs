namespace GearInventoryPacking.UI.Inventory;

public partial class LocationsListPage : ContentPage
{
	private readonly LocationsListViewModel viewModel;
	public LocationsListPage(LocationsListViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		this.viewModel = viewModel;
	}

    protected override void OnAppearing()
    {
        base.OnAppearing();
		viewModel.LoadLocationsCommand.Execute(null);
    }
}
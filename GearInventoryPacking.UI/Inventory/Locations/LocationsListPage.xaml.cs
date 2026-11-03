using GearInventoryPacking.Presentation.Inventory.Locations;
namespace GearInventoryPacking.UI.Inventory.Locations;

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
        if (viewModel.LoadLocationsCommand.CanExecute(null) && !viewModel.IsBusy)
        {
            viewModel.LoadLocationsCommand.Execute(null);
        }
    }

    protected override bool OnBackButtonPressed()
    {
        viewModel.GoBackCommand.Execute(null);
        return true;
    }
}
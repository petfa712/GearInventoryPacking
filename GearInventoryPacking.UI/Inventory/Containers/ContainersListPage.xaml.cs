using GearInventoryPacking.Presentation.Inventory.Containers;
namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainersListPage : ContentPage
{
	private readonly ContainersListViewModel viewModel;
	public ContainersListPage(ContainersListViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		this.viewModel = viewModel;
	}
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (viewModel != null)
        {
            await viewModel.OnAppearingAsync();
        }
    }

    protected override bool OnBackButtonPressed()
    {
        if (viewModel == null) return false;

        viewModel.GoBackCommand.Execute(null);
        return true;
    }
}
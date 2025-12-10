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
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (viewModel.LoadContainersCommand.CanExecute(null) && !viewModel.IsBusy)
        {
            viewModel.LoadContainersCommand.Execute(null);
        }
    }
}
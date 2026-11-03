using GearInventoryPacking.Presentation.Inventory.Items;
namespace GearInventoryPacking.UI.Inventory.Items;

public partial class ItemsListPage : ContentPage
{
	private readonly ItemsListViewModel viewModel;
	public ItemsListPage(ItemsListViewModel viewModel)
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
        viewModel.GoBackCommand.Execute(null);
        return true;
    }
}
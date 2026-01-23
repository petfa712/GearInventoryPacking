namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainersDetailPage : ContentPage
{
    private readonly ContainersDetailViewModel viewModel;
	public ContainersDetailPage(ContainersDetailViewModel viewModel)
	{
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await viewModel.OnAppearingAsync();

    }
    protected override bool OnBackButtonPressed()
    {
        if (viewModel == null) return false;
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
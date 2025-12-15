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
    protected override bool OnBackButtonPressed()
    {
        if (viewModel != null && viewModel.IsEditing)
        {
            MainThread.BeginInvokeOnMainThread(() => viewModel.CancelEditCommand.Execute(null));

            return true;
        }

        return base.OnBackButtonPressed();
    }
}
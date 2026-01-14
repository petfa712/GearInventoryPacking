namespace GearInventoryPacking.UI.Inventory.Items;

public partial class ItemDetailPage : ContentPage
{
    private readonly ItemDetailViewModel viewModel;

    public ItemDetailPage(ItemDetailViewModel viewModel)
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
        if (viewModel != null && viewModel.IsEditing)
        {
            MainThread.BeginInvokeOnMainThread(() => viewModel.CancelEditCommand.Execute(null));
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
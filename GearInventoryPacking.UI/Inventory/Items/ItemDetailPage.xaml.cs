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
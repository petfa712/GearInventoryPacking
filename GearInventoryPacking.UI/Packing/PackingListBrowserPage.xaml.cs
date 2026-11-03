using GearInventoryPacking.Presentation.Packing;

namespace GearInventoryPacking.UI.Packing;

public partial class PackingListBrowserPage : ContentPage
{
    private readonly PackingListBrowserViewModel viewModel;

    public PackingListBrowserPage(PackingListBrowserViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (viewModel.LoadPackingListsCommand.CanExecute(null) && !viewModel.IsBusy)
        {
            viewModel.LoadPackingListsCommand.Execute(null);
        }
    }
}

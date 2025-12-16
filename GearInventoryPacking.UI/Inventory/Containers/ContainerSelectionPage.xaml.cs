namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainerSelectionPage : ContentPage
{
    private readonly ContainerSelectionViewModel viewModel;
    public ContainerSelectionPage(ContainerSelectionViewModel viewModel)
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
}
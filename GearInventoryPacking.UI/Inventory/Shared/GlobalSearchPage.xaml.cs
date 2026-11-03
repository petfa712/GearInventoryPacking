using GearInventoryPacking.Presentation.Inventory.Shared;
namespace GearInventoryPacking.UI.Inventory.Shared;

public partial class GlobalSearchPage : ContentPage
{
    private readonly GlobalSearchViewModel viewModel;

    public GlobalSearchPage(GlobalSearchViewModel viewModel)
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

        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(300), () =>
        {
            var searchBar = SearchHeaderView.FindByName<SearchBar>("InternalSearchBar");
            searchBar?.Focus();
        });
    }

    protected override bool OnBackButtonPressed()
    {
        viewModel.GoBackCommand.Execute(null);
        return true;
    }
}
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Tags;

public partial class TagContentPage : ContentPage, IQueryAttributable
{
    private readonly TagContentViewModel viewModel;
	public TagContentPage(TagContentViewModel viewModel)
	{
		InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    // Replaces [QueryProperty] (a MAUI attribute, not allowed on the view model itself
    // per CLAUDE.md) - the page sets the plain property directly instead.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavigationKeys.EntityId, out var idObj) &&
            int.TryParse(idObj?.ToString(), out int id))
        {
            viewModel.TagId = id;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        viewModel.LoadTagContentCommand.Execute(null);
    }

}
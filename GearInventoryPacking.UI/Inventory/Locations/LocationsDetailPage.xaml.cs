using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Locations;

public partial class LocationsDetailPage : ContentPage, IQueryAttributable
{
	private readonly LocationsDetailViewModel viewModel;

	public LocationsDetailPage(LocationsDetailViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		this.viewModel = viewModel;
	}

    // MAUI's navigation query dictionary never leaves the UI layer - this page parses it
    // and calls a typed method on the view model instead of the view model implementing
    // IQueryAttributable itself (CLAUDE.md: Presentation has no MAUI references).
    // A key absent from this particular navigation falls back to the view model's own
    // current value rather than a page-cached one.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var startEditing = query.TryGetBool(NavigationKeys.StartEditing, out bool editMode) ? editMode : viewModel.IsEditing;
        var entityId = query.TryGetInt(NavigationKeys.EntityId, out int id) ? id : viewModel.CurrentEntityId;

        _ = viewModel.LoadAsync(entityId, startEditing);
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


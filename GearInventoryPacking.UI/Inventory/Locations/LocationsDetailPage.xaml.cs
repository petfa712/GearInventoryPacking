using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Locations;

public partial class LocationsDetailPage : ContentPage, IQueryAttributable
{
	private readonly LocationsDetailViewModel viewModel;
	private int entityId;
	private bool startEditing;

	public LocationsDetailPage(LocationsDetailViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
		this.viewModel = viewModel;
	}

    // MAUI's navigation query dictionary never leaves the UI layer - this page parses it
    // and calls a typed method on the view model instead of the view model implementing
    // IQueryAttributable itself (CLAUDE.md: Presentation has no MAUI references).
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavigationKeys.StartEditing, out var editObj) &&
            bool.TryParse(editObj?.ToString(), out bool editMode))
        {
            startEditing = editMode;
        }

        if (query.TryGetValue(NavigationKeys.EntityId, out var idObj) &&
            int.TryParse(idObj?.ToString(), out int id))
        {
            entityId = id;
        }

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


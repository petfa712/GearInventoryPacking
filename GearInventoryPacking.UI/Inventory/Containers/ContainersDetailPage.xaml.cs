using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainersDetailPage : ContentPage, IQueryAttributable
{
    private readonly ContainersDetailViewModel viewModel;

	public ContainersDetailPage(ContainersDetailViewModel viewModel)
	{
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    // MAUI's navigation query dictionary never leaves the UI layer - this page parses it
    // and calls typed methods on the view model instead of the view model implementing
    // IQueryAttributable itself (CLAUDE.md: Presentation has no MAUI references).
    // A key absent from this particular navigation (e.g. returning from the parent-
    // container picker, which doesn't resend an entity id) falls back to the view
    // model's own current value rather than a page-cached one, so a just-saved entity's
    // real id isn't lost on the next return trip.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var startEditing = query.TryGetBool(NavigationKeys.StartEditing, out bool editMode) ? editMode : viewModel.IsEditing;
        var entityId = query.TryGetInt(NavigationKeys.EntityId, out int id) ? id : viewModel.CurrentEntityId;

        _ = viewModel.LoadAsync(entityId, startEditing);

        int? parentContainerId = query.TryGetInt(NavigationKeys.ParentContainerId, out int parsedParentContainerId) ? parsedParentContainerId : null;
        int? parentLocationId = query.TryGetInt(NavigationKeys.ParentLocationId, out int parsedParentLocationId) ? parsedParentLocationId : null;

        if (parentContainerId.HasValue || parentLocationId.HasValue)
        {
            _ = viewModel.ApplyParentSelectionAsync(parentContainerId, parentLocationId);
        }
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
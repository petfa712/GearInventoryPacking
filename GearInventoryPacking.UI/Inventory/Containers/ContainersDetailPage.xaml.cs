using GearInventoryPacking.Presentation.Inventory.Containers;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainersDetailPage : ContentPage, IQueryAttributable
{
    private readonly ContainersDetailViewModel viewModel;
    private readonly NavigationWorkQueue navigationWork = new();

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
        var (entityId, startEditing) = query.ResolveEntityNavigation(viewModel.CurrentEntityId, viewModel.IsEditing);
        navigationWork.Enqueue(() => viewModel.LoadAsync(entityId, startEditing));

        var (parentContainerId, parentLocationId) = query.ResolveParentSelection();
        if (parentContainerId.HasValue || parentLocationId.HasValue)
        {
            navigationWork.Enqueue(() => viewModel.ApplyParentSelectionAsync(parentContainerId, parentLocationId));
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await navigationWork.RunPendingAsync();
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
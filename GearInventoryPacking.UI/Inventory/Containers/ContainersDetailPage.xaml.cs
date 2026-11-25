using GearInventoryPacking.Presentation.Inventory.Containers;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainersDetailPage : ContentPage, IQueryAttributable, IReopenablePage
{
    private readonly ContainersDetailViewModel viewModel;
    private readonly NavigationWorkQueue navigationWork = new();

	public ContainersDetailPage(ContainersDetailViewModel viewModel)
	{
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    public int ReopenEntityId => viewModel.CurrentEntityId;

    // MAUI's navigation query dictionary never leaves the UI layer - this page parses it
    // and calls typed methods on the view model instead of the view model implementing
    // IQueryAttributable itself (CLAUDE.md: Presentation has no MAUI references).
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var (entityId, startEditing) = query.ResolveEntityNavigation(viewModel.CurrentEntityId, viewModel.IsEditing);
        if (!viewModel.IsEditingEntity(entityId))
        {
            navigationWork.Enqueue(() => viewModel.LoadAsync(entityId, startEditing));
        }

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
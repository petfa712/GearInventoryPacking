using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainersDetailPage : ContentPage, IQueryAttributable
{
    private readonly ContainersDetailViewModel viewModel;
    private int entityId;
    private bool startEditing;

	public ContainersDetailPage(ContainersDetailViewModel viewModel)
	{
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    // MAUI's navigation query dictionary never leaves the UI layer - this page parses it
    // and calls typed methods on the view model instead of the view model implementing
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

        int? parentContainerId = null;
        if (query.TryGetValue(NavigationKeys.ParentContainerId, out var parentObj) &&
            int.TryParse(parentObj?.ToString(), out int parsedParentContainerId))
        {
            parentContainerId = parsedParentContainerId;
        }

        int? parentLocationId = null;
        if (query.TryGetValue(NavigationKeys.ParentLocationId, out var locObj) &&
            int.TryParse(locObj?.ToString(), out int parsedParentLocationId))
        {
            parentLocationId = parsedParentLocationId;
        }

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
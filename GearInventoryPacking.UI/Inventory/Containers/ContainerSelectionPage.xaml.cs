using GearInventoryPacking.Presentation.Inventory.Containers;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Containers;

public partial class ContainerSelectionPage : ContentPage, IQueryAttributable
{
    private readonly ContainerSelectionViewModel viewModel;
    public ContainerSelectionPage(ContainerSelectionViewModel viewModel)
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
        int? excludedId = query.TryGetInt(NavigationKeys.EntityId, out int id) ? id : null;
        bool isSelectingDefaultLocation = query.TryGetBool(NavigationKeys.IsDefault, out bool isDefault) && isDefault;

        viewModel.SetSelectionContext(excludedId, isSelectingDefaultLocation);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.OnAppearingAsync();
    }
}
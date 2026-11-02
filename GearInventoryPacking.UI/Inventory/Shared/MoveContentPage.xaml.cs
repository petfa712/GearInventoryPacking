using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Shared;

public partial class MoveContentPage : ContentPage, IQueryAttributable
{
    private readonly MoveContentViewModel viewModel;

    public MoveContentPage(MoveContentViewModel viewModel)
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
        if (query.TryGetInt(NavigationKeys.ParentContainerId, out int parentId))
        {
            _ = viewModel.ApplyTargetContainerSelectionAsync(parentId);
            return;
        }

        if (query.TryGetInt(NavigationKeys.EntityId, out int entityId) &&
            query.TryGetEnum(NavigationKeys.ContentType, out InventoryContentType contentType))
        {
            _ = viewModel.LoadAsync(entityId, contentType);
        }
    }
}
using GearInventoryPacking.Presentation.Inventory.Shared;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Shared
{
    public partial class InventorySelectionPage : ContentPage, IQueryAttributable
    {
        private readonly InventorySelectionViewModel viewModel;
        public InventorySelectionPage(InventorySelectionViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
            this.viewModel = viewModel;
        }

        // MAUI's navigation query dictionary never leaves the UI layer - this page parses
        // it and calls a typed method on the view model instead of the view model
        // implementing IQueryAttributable itself (CLAUDE.md: Presentation has no MAUI
        // references).
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            var (parentContainerId, parentLocationId) = query.ResolveParentSelection();

            if (parentContainerId.HasValue)
            {
                viewModel.SetMoveTarget(parentContainerId.Value, InventoryContentType.Container);
            }
            else if (parentLocationId.HasValue)
            {
                viewModel.SetMoveTarget(parentLocationId.Value, InventoryContentType.Location);
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (viewModel != null)
            {
                await viewModel.OnAppearingAsync();
            }
        }
    }
}
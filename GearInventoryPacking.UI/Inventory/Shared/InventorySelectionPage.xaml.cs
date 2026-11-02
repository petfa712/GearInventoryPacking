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
            if (query.TryGetInt(NavigationKeys.ParentContainerId, out int cId))
            {
                viewModel.SetMoveTarget(cId, InventoryContentType.Container);
            }
            else if (query.TryGetInt(NavigationKeys.ParentLocationId, out int lId))
            {
                viewModel.SetMoveTarget(lId, InventoryContentType.Location);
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
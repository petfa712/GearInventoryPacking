using GearInventoryPacking.Presentation.Inventory.Tags;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Inventory.Tags
{
    public partial class AddTagToGearPage : ContentPage, IQueryAttributable
    {
        private readonly AddTagToGearViewModel viewModel;
        public AddTagToGearPage(AddTagToGearViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
            this.viewModel = viewModel;
        }

        // Replaces [QueryProperty] (a MAUI attribute, not allowed on the view model
        // itself per CLAUDE.md) - the page sets the plain property directly instead.
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetInt(NavigationKeys.EntityId, out int id))
            {
                viewModel.TagId = id;
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (viewModel != null)
            {
                await viewModel.LoadAvailableGearCommand.ExecuteAsync(null);
            }
        }
    }
}
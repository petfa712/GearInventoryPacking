namespace GearInventoryPacking.UI.Inventory.Shared
{
    public partial class InventorySelectionPage : ContentPage
    {
        private readonly InventorySelectionViewModel viewModel;
        public InventorySelectionPage(InventorySelectionViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
            this.viewModel = viewModel;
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
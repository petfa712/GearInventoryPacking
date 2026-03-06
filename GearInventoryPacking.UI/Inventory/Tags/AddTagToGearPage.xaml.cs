namespace GearInventoryPacking.UI.Inventory.Tags
{
    public partial class AddTagToGearPage : ContentPage
    {
        private readonly AddTagToGearViewModel viewModel;
        public AddTagToGearPage(AddTagToGearViewModel viewModel)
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
                await viewModel.LoadAvailableGearCommand.ExecuteAsync(null);
            }
        }
    }
}
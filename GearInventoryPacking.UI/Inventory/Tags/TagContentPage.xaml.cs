namespace GearInventoryPacking.UI.Inventory.Tags;

public partial class TagContentPage : ContentPage
{
    private readonly TagContentViewModel viewModel;
	public TagContentPage(TagContentViewModel viewModel)
	{
		InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        viewModel.LoadTagContentCommand.Execute(null);
    }

}
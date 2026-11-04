using GearInventoryPacking.Presentation.Packing;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Packing;

public partial class PackingReturnPage : ContentPage, IQueryAttributable
{
    private readonly PackingReturnViewModel viewModel;
    private readonly NavigationWorkQueue navigationWork = new();

    public PackingReturnPage(PackingReturnViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetInt(NavigationKeys.EntityId, out var packingListId))
        {
            navigationWork.Enqueue(() => viewModel.LoadAsync(packingListId));
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await navigationWork.RunPendingAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        viewModel.GoBackCommand.Execute(null);
        return true;
    }
}

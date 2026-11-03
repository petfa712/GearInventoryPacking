using GearInventoryPacking.Presentation.Packing;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Packing;

public partial class PackingGatherPage : ContentPage, IQueryAttributable
{
    private readonly PackingGatherViewModel viewModel;

    public PackingGatherPage(PackingGatherViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetInt(NavigationKeys.EntityId, out var packingListId))
        {
            _ = viewModel.LoadAsync(packingListId);
        }
    }

    protected override bool OnBackButtonPressed()
    {
        viewModel.GoBackCommand.Execute(null);
        return true;
    }
}

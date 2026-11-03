using GearInventoryPacking.Presentation.Menus;
﻿
namespace GearInventoryPacking.UI.Menus;

public partial class InventoryMenuView : ContentPage
{
    private readonly InventoryMenuViewModel viewModel;
    public InventoryMenuView(InventoryMenuViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        this.viewModel = viewModel;
    }

    protected override bool OnBackButtonPressed()
    {
        if (viewModel.IsSettingsOpen)
        {
            viewModel.IsSettingsOpen = false;
            return true;
        }
        return base.OnBackButtonPressed();
    }
}
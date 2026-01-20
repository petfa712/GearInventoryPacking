using GearInventoryPacking.Core.Interfaces.Services;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class BackBottomBarView : ContentView
{
    private INavigationService? NavigationService => Handler?.MauiContext?.Services.GetService<INavigationService>();

    public static readonly BindableProperty IsModalProperty =
     BindableProperty.Create(nameof(IsModal), typeof(bool), typeof(BackBottomBarView), default(bool));

    public static readonly BindableProperty IsOpenProperty =
     BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(BackBottomBarView), false, BindingMode.TwoWay);

    public bool IsModal
    {
        get => (bool)GetValue(IsModalProperty);
        set => SetValue(IsModalProperty, value);
    }
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public ICommand BackCommand => new Command(async () =>
    {
        if (NavigationService is null) return;
        
        if(IsOpen) 
        {
            IsOpen = false;
        }
        else
        {
            await NavigationService.GoBackAsync();

        }
    });

    public BackBottomBarView()
	{
		InitializeComponent();
        Content.BindingContext = this;
    }
}
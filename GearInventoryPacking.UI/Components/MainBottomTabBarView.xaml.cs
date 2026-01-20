using GearInventoryPacking.Core.Interfaces.Services;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;
public partial class MainBottomTabBarView : ContentView
{

    public static readonly BindableProperty ActiveTabProperty =
        BindableProperty.Create(nameof(ActiveTab), typeof(string), typeof(MainBottomTabBarView), default(string));
    
    public static readonly BindableProperty HasBackArrowProperty =
        BindableProperty.Create(nameof(HasBackArrow), typeof(bool), typeof(MainBottomTabBarView), default(bool));
    private INavigationService? NavigationService => Handler?.MauiContext?.Services.GetService<INavigationService>();
    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    public bool HasBackArrow
    {
        get => (bool)GetValue(HasBackArrowProperty);
        set => SetValue(HasBackArrowProperty, value);
    }

    public ICommand GoToInventoryCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoToInventoryMenuAsync();
    });

    public ICommand GoToPackingCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoToPackingListAsync();
    });

    public ICommand BackCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoBackAsync();
    });

    public MainBottomTabBarView()
    {
        InitializeComponent();
    }
}
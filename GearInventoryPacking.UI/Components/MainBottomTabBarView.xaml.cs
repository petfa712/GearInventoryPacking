using GearInventoryPacking.Core.Interfaces.Services;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;
public partial class MainBottomTabBarView : ContentView
{
    private INavigationService? navigationService;

    public static readonly BindableProperty ActiveTabProperty =
        BindableProperty.Create(nameof(ActiveTab), typeof(string), typeof(MainBottomTabBarView), default(string));
    private INavigationService? NavigationService =>
        navigationService ??= Handler?.MauiContext?.Services.GetService<INavigationService>();
    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    public ICommand GoToInventoryCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoToInventoryMenuAsync();
    });

    public ICommand GoToPackingCommand => new Command(async () =>
    {
        if (NavigationService is not null) await NavigationService.GoToPackingListAsync();
    });

    public MainBottomTabBarView()
    {
        InitializeComponent();
    }
}
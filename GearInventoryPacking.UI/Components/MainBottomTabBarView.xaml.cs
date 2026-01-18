using GearInventoryPacking.Core.Interfaces.Services;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;
public partial class MainBottomTabBarView : ContentView
{
    private INavigationService navigationService;

    public static readonly BindableProperty ActiveTabProperty =
        BindableProperty.Create(nameof(ActiveTab), typeof(string), typeof(MainBottomTabBarView), "Inventory", propertyChanged: OnActiveTabChanged);
    private INavigationService NavigationService =>
        navigationService ??= Handler?.MauiContext?.Services.GetService<INavigationService>();
    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    // Color definitions
    private Color ActiveColor => (Color)App.Current.Resources["PrimaryColor"];
    private Color InactiveColor => (Color)App.Current.Resources["TextSecondaryColor"];

    public Color InventoryTabColor => ActiveTab == "Inventory" ? ActiveColor : InactiveColor;
    public Color PackingTabColor => ActiveTab == "Packing" ? ActiveColor : InactiveColor;

    // Navigation Commands - Using // to reset navigation stack to the tab root
    public ICommand GoToInventoryCommand => new Command(async () => await NavigationService.GoToInventoryMenuAsync());
    public ICommand GoToPackingCommand => new Command(async () => await NavigationService.GoToPackingListAsync());

    public MainBottomTabBarView()
    {
        InitializeComponent();
    }

    private static void OnActiveTabChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is MainBottomTabBarView view)
        {
            view.OnPropertyChanged(nameof(InventoryTabColor));
            view.OnPropertyChanged(nameof(PackingTabColor));
        }
    }
}
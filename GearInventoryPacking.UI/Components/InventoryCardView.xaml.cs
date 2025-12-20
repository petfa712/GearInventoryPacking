using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class InventoryCardView : ContentView
{
    // --- Basic Content Properties ---
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(InventoryCardView));
    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(nameof(Description), typeof(string), typeof(InventoryCardView));
    public static readonly BindableProperty IconProperty = BindableProperty.Create(nameof(Icon), typeof(string), typeof(InventoryCardView));
    public static readonly BindableProperty LocationNameProperty = BindableProperty.Create(nameof(LocationName), typeof(string), typeof(InventoryCardView));

    // --- State Properties ---
    // This allows pages to toggle "Missing Mode" behavior without the component 
    // needing to know about specific ViewModels.
    public static readonly BindableProperty IsMissingModeProperty = BindableProperty.Create(nameof(IsMissingMode), typeof(bool), typeof(InventoryCardView), false);

    // --- Layout Properties ---
    public static readonly BindableProperty ShowNavigationArrowProperty = BindableProperty.Create(nameof(ShowNavigationArrow), typeof(bool), typeof(InventoryCardView), true);
    public static readonly BindableProperty IsSwipeEnabledProperty = BindableProperty.Create(nameof(IsSwipeEnabled), typeof(bool), typeof(InventoryCardView), true);
    public static readonly BindableProperty ContentMarginProperty = BindableProperty.Create(nameof(ContentMargin), typeof(Thickness), typeof(InventoryCardView), new Thickness(15, 0, 0, 0));

    // --- Commands ---
    public static readonly BindableProperty TapCommandProperty = BindableProperty.Create(nameof(TapCommand), typeof(ICommand), typeof(InventoryCardView));

    // --- Left Swipe ---
    public static readonly BindableProperty LeftSwipeCommandProperty = BindableProperty.Create(nameof(LeftSwipeCommand), typeof(ICommand), typeof(InventoryCardView));
    public static readonly BindableProperty LeftSwipeTextProperty = BindableProperty.Create(nameof(LeftSwipeText), typeof(string), typeof(InventoryCardView), "Move");
    public static readonly BindableProperty LeftSwipeColorProperty = BindableProperty.Create(nameof(LeftSwipeColor), typeof(Color), typeof(InventoryCardView), null);

    // --- Right Swipe ---
    public static readonly BindableProperty RightSwipeCommandProperty = BindableProperty.Create(nameof(RightSwipeCommand), typeof(ICommand), typeof(InventoryCardView));
    public static readonly BindableProperty RightSwipeTextProperty = BindableProperty.Create(nameof(RightSwipeText), typeof(string), typeof(InventoryCardView), "Delete");
    public static readonly BindableProperty RightSwipeColorProperty = BindableProperty.Create(nameof(RightSwipeColor), typeof(Color), typeof(InventoryCardView), null);
    public static readonly BindableProperty IsRightSwipeVisibleProperty = BindableProperty.Create(nameof(IsRightSwipeVisible), typeof(bool), typeof(InventoryCardView), true);

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string LocationName { get => (string)GetValue(LocationNameProperty); set => SetValue(LocationNameProperty, value); }

    public bool IsMissingMode { get => (bool)GetValue(IsMissingModeProperty); set => SetValue(IsMissingModeProperty, value); }

    public bool ShowNavigationArrow { get => (bool)GetValue(ShowNavigationArrowProperty); set => SetValue(ShowNavigationArrowProperty, value); }
    public bool IsSwipeEnabled { get => (bool)GetValue(IsSwipeEnabledProperty); set => SetValue(IsSwipeEnabledProperty, value); }
    public Thickness ContentMargin { get => (Thickness)GetValue(ContentMarginProperty); set => SetValue(ContentMarginProperty, value); }

    public ICommand TapCommand { get => (ICommand)GetValue(TapCommandProperty); set => SetValue(TapCommandProperty, value); }

    public ICommand LeftSwipeCommand { get => (ICommand)GetValue(LeftSwipeCommandProperty); set => SetValue(LeftSwipeCommandProperty, value); }
    public string LeftSwipeText { get => (string)GetValue(LeftSwipeTextProperty); set => SetValue(LeftSwipeTextProperty, value); }
    public Color LeftSwipeColor { get => (Color)GetValue(LeftSwipeColorProperty); set => SetValue(LeftSwipeColorProperty, value); }

    public ICommand RightSwipeCommand { get => (ICommand)GetValue(RightSwipeCommandProperty); set => SetValue(RightSwipeCommandProperty, value); }
    public string RightSwipeText { get => (string)GetValue(RightSwipeTextProperty); set => SetValue(RightSwipeTextProperty, value); }
    public Color RightSwipeColor { get => (Color)GetValue(RightSwipeColorProperty); set => SetValue(RightSwipeColorProperty, value); }
    public bool IsRightSwipeVisible { get => (bool)GetValue(IsRightSwipeVisibleProperty); set => SetValue(IsRightSwipeVisibleProperty, value); }

    public InventoryCardView()
    {
        InitializeComponent();
        this.SetDynamicResource(LeftSwipeColorProperty, "AccentColor");
        this.SetDynamicResource(RightSwipeColorProperty, "DangerColor");
    }
}
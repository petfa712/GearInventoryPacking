using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;
public partial class ActionBottomBarView : ContentView
{
    public static readonly BindableProperty CancelTextProperty = BindableProperty.Create(nameof(CancelText), typeof(string), typeof(ActionBottomBarView), "Cancel");
    public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(nameof(ActionText), typeof(string), typeof(ActionBottomBarView), "Confirm");

    public static readonly BindableProperty CancelCommandProperty = BindableProperty.Create(nameof(CancelCommand), typeof(ICommand), typeof(ActionBottomBarView));
    public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(nameof(ActionCommand), typeof(ICommand), typeof(ActionBottomBarView));
    public static readonly BindableProperty IsActionEnabledProperty = BindableProperty.Create(nameof(IsActionEnabled), typeof(bool), typeof(ActionBottomBarView), true);

    public string CancelText { get => (string)GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }
    public string ActionText { get => (string)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand CancelCommand { get => (ICommand)GetValue(CancelCommandProperty); set => SetValue(CancelCommandProperty, value); }
    public ICommand ActionCommand { get => (ICommand)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }
    public bool IsActionEnabled { get => (bool)GetValue(IsActionEnabledProperty); set => SetValue(IsActionEnabledProperty, value); }
    public ActionBottomBarView()
    {
        InitializeComponent();
        Content.BindingContext = this;

    }
}
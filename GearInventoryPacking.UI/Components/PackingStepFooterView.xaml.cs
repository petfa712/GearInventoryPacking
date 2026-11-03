using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

// Shared bottom bar for the four packing-list step pages: a back arrow plus one
// primary action whose label and behaviour change per step (e.g. "Save" on Select,
// "Start packing" on Gather).
public partial class PackingStepFooterView : ContentView
{
    public static readonly BindableProperty StepLabelProperty = BindableProperty.Create(nameof(StepLabel), typeof(string), typeof(PackingStepFooterView));
    public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(nameof(ActionText), typeof(string), typeof(PackingStepFooterView), "Next");
    public static readonly BindableProperty IsActionEnabledProperty = BindableProperty.Create(nameof(IsActionEnabled), typeof(bool), typeof(PackingStepFooterView), true);
    public static readonly BindableProperty BackCommandProperty = BindableProperty.Create(nameof(BackCommand), typeof(ICommand), typeof(PackingStepFooterView));
    public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(nameof(ActionCommand), typeof(ICommand), typeof(PackingStepFooterView));

    public string StepLabel { get => (string)GetValue(StepLabelProperty); set => SetValue(StepLabelProperty, value); }
    public string ActionText { get => (string)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public bool IsActionEnabled { get => (bool)GetValue(IsActionEnabledProperty); set => SetValue(IsActionEnabledProperty, value); }
    public ICommand BackCommand { get => (ICommand)GetValue(BackCommandProperty); set => SetValue(BackCommandProperty, value); }
    public ICommand ActionCommand { get => (ICommand)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    public PackingStepFooterView()
    {
        InitializeComponent();
    }
}

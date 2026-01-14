using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class LocationTracker : ContentView
{
    public static readonly BindableProperty HeaderTextProperty = BindableProperty.Create(nameof(HeaderText), typeof(string), typeof(LocationTracker), "LOCATION");
    public static readonly BindableProperty CurrentPathProperty = BindableProperty.Create(nameof(CurrentPath), typeof(string), typeof(LocationTracker));
    public static readonly BindableProperty DefaultPathProperty = BindableProperty.Create(nameof(DefaultPath), typeof(string), typeof(LocationTracker));
    public static readonly BindableProperty IsInCorrectLocationProperty = BindableProperty.Create(nameof(IsInCorrectLocation), typeof(bool), typeof(LocationTracker), true);
    public static readonly BindableProperty ReturnHomeCommandProperty = BindableProperty.Create(nameof(ReturnHomeCommand), typeof(ICommand), typeof(LocationTracker));

    public string HeaderText { get => (string)GetValue(HeaderTextProperty); set => SetValue(HeaderTextProperty, value); }
    public string CurrentPath { get => (string)GetValue(CurrentPathProperty); set => SetValue(CurrentPathProperty, value); }
    public string DefaultPath { get => (string)GetValue(DefaultPathProperty); set => SetValue(DefaultPathProperty, value); }
    public bool IsInCorrectLocation { get => (bool)GetValue(IsInCorrectLocationProperty); set => SetValue(IsInCorrectLocationProperty, value); }
    public ICommand ReturnHomeCommand { get => (ICommand)GetValue(ReturnHomeCommandProperty); set => SetValue(ReturnHomeCommandProperty, value); }

    public LocationTracker() => InitializeComponent();
}
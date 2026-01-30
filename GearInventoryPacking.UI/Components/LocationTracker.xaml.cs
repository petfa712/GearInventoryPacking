using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Interfaces.Services;
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class LocationTracker : ContentView
{
    private INavigationService? NavigationService => Handler?.MauiContext?.Services.GetService<INavigationService>();

    public static readonly BindableProperty HeaderTextProperty = BindableProperty.Create(nameof(HeaderText), typeof(string), typeof(LocationTracker), "LOCATION");
    public static readonly BindableProperty CurrentPathNodesProperty = BindableProperty.Create(nameof(CurrentPathNodes), typeof(IEnumerable<PathNode>), typeof(LocationTracker));
    public static readonly BindableProperty DefaultPathNodesProperty = BindableProperty.Create(nameof(DefaultPathNodes), typeof(IEnumerable<PathNode>), typeof(LocationTracker));
    public static readonly BindableProperty IsInCorrectLocationProperty = BindableProperty.Create(nameof(IsInCorrectLocation), typeof(bool), typeof(LocationTracker), true);
    public static readonly BindableProperty ReturnHomeCommandProperty = BindableProperty.Create(nameof(ReturnHomeCommand), typeof(ICommand), typeof(LocationTracker));
 

    public string HeaderText { get => (string)GetValue(HeaderTextProperty); set => SetValue(HeaderTextProperty, value); }
    public IEnumerable<PathNode> CurrentPathNodes { get => (IEnumerable<PathNode>)GetValue(CurrentPathNodesProperty); set => SetValue(CurrentPathNodesProperty, value); }
    public IEnumerable<PathNode> DefaultPathNodes { get => (IEnumerable<PathNode>)GetValue(DefaultPathNodesProperty); set => SetValue(DefaultPathNodesProperty, value); }
    public bool IsInCorrectLocation { get => (bool)GetValue(IsInCorrectLocationProperty); set => SetValue(IsInCorrectLocationProperty, value); }
    public ICommand ReturnHomeCommand { get => (ICommand)GetValue(ReturnHomeCommandProperty); set => SetValue(ReturnHomeCommandProperty, value); }
    public ICommand NavigateCommand { get; }

    public LocationTracker()
    {
        InitializeComponent();
        NavigateCommand = new Command<PathNode>(async (node) => await NavigateToSegment(node));
    }

    [RelayCommand]
    private async Task NavigateToSegment(PathNode node)
    {
        if (NavigationService == null || node.Id == null || node.Type == InventoryContentType.Unknown) return;

        if (node.Type == InventoryContentType.Location)
        {
            await NavigationService.GoToViewLocationAsync(node.Id.Value);
        }
        else
        {
            await NavigationService.GoToViewContainerAsync(node.Id.Value);
        }
    }
}
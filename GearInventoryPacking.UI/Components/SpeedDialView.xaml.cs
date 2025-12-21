using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

/// <summary>
/// Logic for the Speed Dial FAB component.
/// IMPORTANT: Ensure the XAML file has x:Class="GearInventoryPacking.UI.Components.SpeedDialView"
/// and that the buttons have the corresponding x:Name attributes.
/// </summary>
public partial class SpeedDialView : ContentView
{
    public static readonly BindableProperty IsOpenedProperty =
        BindableProperty.Create(nameof(IsOpened), typeof(bool), typeof(SpeedDialView), false, propertyChanged: OnIsOpenedChanged);

    public static readonly BindableProperty BringExistingCommandProperty =
        BindableProperty.Create(nameof(BringExistingCommand), typeof(ICommand), typeof(SpeedDialView));

    public static readonly BindableProperty AddItemCommandProperty =
        BindableProperty.Create(nameof(AddItemCommand), typeof(ICommand), typeof(SpeedDialView));

    public static readonly BindableProperty AddContainerCommandProperty =
        BindableProperty.Create(nameof(AddContainerCommand), typeof(ICommand), typeof(SpeedDialView));

    public bool IsOpened
    {
        get => (bool)GetValue(IsOpenedProperty);
        set => SetValue(IsOpenedProperty, value);
    }

    public ICommand BringExistingCommand
    {
        get => (ICommand)GetValue(BringExistingCommandProperty);
        set => SetValue(BringExistingCommandProperty, value);
    }

    public ICommand AddItemCommand
    {
        get => (ICommand)GetValue(AddItemCommandProperty);
        set => SetValue(AddItemCommandProperty, value);
    }

    public ICommand AddContainerCommand
    {
        get => (ICommand)GetValue(AddContainerCommandProperty);
        set => SetValue(AddContainerCommandProperty, value);
    }

    public SpeedDialView()
    {
        InitializeComponent();
    }

    private void OnToggleClicked(object sender, EventArgs e)
    {
        IsOpened = !IsOpened;
    }

    private static void OnIsOpenedChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is SpeedDialView view)
        {
            // We use an async fire-and-forget pattern for the animation
            _ = view.AnimateState((bool)newValue);
        }
    }

    /// <summary>
    /// Handles the rotation of the main icon and the staggered pop-up of sub-buttons.
    /// </summary>
    private async Task AnimateState(bool opened)
    {
        uint duration = 250;
        double rotation = opened ? 135 : 0;

        // 1. Rotate Main Button (+ to x)
        // We don't await this immediately so the other animations can start in parallel
        var mainRotationTask = MainFab.RotateTo(rotation, duration, Easing.CubicInOut);

        if (opened)
        {
            // Reset state to hidden/shrunk before starting the entrance animation
            ContainerBtn.Scale = ItemBtn.Scale = BringBtn.Scale = 0;
            ContainerBtn.Opacity = ItemBtn.Opacity = BringBtn.Opacity = 0;

            // 2. Staggered Pop-up (CubicOut gives it a smooth landing)
            // We await each step slightly to create the "fan out" effect
            await Task.WhenAll(
                ContainerBtn.FadeTo(1, duration),
                ContainerBtn.ScaleTo(1, duration, Easing.CubicOut)
            );

            await Task.Delay(50);
            await Task.WhenAll(
                ItemBtn.FadeTo(1, duration),
                ItemBtn.ScaleTo(1, duration, Easing.CubicOut)
            );

            await Task.Delay(50);
            await Task.WhenAll(
                BringBtn.FadeTo(1, duration),
                BringBtn.ScaleTo(1, duration, Easing.CubicOut)
            );
        }
        else
        {
            // 3. Fast collapse all at once
            await Task.WhenAll(
                ContainerBtn.FadeTo(0, duration / 2),
                ContainerBtn.ScaleTo(0, duration / 2),
                ItemBtn.FadeTo(0, duration / 2),
                ItemBtn.ScaleTo(0, duration / 2),
                BringBtn.FadeTo(0, duration / 2),
                BringBtn.ScaleTo(0, duration / 2)
            );
        }

        await mainRotationTask;
    }
}
using System.Windows.Input;

namespace GearInventoryPacking.UI.Components
{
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
                _ = view.AnimateState((bool)newValue);
            }
        }

        private async Task AnimateState(bool opened)
        {
            if (MainFab == null || ContainerRow == null || ItemRow == null || BringRow == null)
                return;

            uint duration = 250;
            double rotation = opened ? 135 : 0;

            // 1. Rotate Main Button (+ to x)
            _ = MainFab.RotateTo(rotation, duration, Easing.CubicInOut);

            if (opened)
            {
                // Set initial hidden state for animation
                ContainerRow.Opacity = ItemRow.Opacity = BringRow.Opacity = 0;
                ContainerRow.Scale = ItemRow.Scale = BringRow.Scale = 0.5;
                ContainerRow.TranslationX = ItemRow.TranslationX = BringRow.TranslationX = 30; // Slide from right

                // Show the elements
                ContainerRow.IsVisible = ItemRow.IsVisible = BringRow.IsVisible = true;

                // 2. Staggered Pop-up and Slide-in
                await Task.WhenAll(
                    BringRow.FadeTo(1, duration),
                    BringRow.ScaleTo(1, duration, Easing.CubicOut),
                    BringRow.TranslateTo(0, 0, duration, Easing.CubicOut)
                );

                await Task.Delay(50);
                await Task.WhenAll(
                    ContainerRow.FadeTo(1, duration),
                    ContainerRow.ScaleTo(1, duration, Easing.CubicOut),
                    ContainerRow.TranslateTo(0, 0, duration, Easing.CubicOut)
                );

                await Task.Delay(50);
                await Task.WhenAll(
                    ItemRow.FadeTo(1, duration),
                    ItemRow.ScaleTo(1, duration, Easing.CubicOut),
                    ItemRow.TranslateTo(0, 0, duration, Easing.CubicOut)
                );
            }
            else
            {
                // 3. Reverse collapse
                await Task.WhenAll(
                    BringRow.FadeTo(0, duration / 2),
                    BringRow.ScaleTo(0.5, duration / 2),
                    BringRow.TranslateTo(30, 0, duration / 2),

                    ContainerRow.FadeTo(0, duration / 2),
                    ContainerRow.ScaleTo(0.5, duration / 2),
                    ContainerRow.TranslateTo(30, 0, duration / 2),

                    ItemRow.FadeTo(0, duration / 2),
                    ItemRow.ScaleTo(0.5, duration / 2),
                    ItemRow.TranslateTo(30, 0, duration / 2)

                );

                ContainerRow.IsVisible = ItemRow.IsVisible = BringRow.IsVisible = false;
            }
        }
    }
}
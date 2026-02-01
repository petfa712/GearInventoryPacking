using System.Windows.Input;

namespace GearInventoryPacking.UI.Components
{
    public partial class SpeedDialView : ContentView
    {
        private CancellationTokenSource? cancellationTokenSource;

        public static readonly BindableProperty IsOpenedProperty =
            BindableProperty.Create(nameof(IsOpened), typeof(bool), typeof(SpeedDialView), false, propertyChanged: OnIsOpenedChanged);

        public static readonly BindableProperty BringExistingCommandProperty =
            BindableProperty.Create(nameof(BringExistingCommand), typeof(ICommand), typeof(SpeedDialView));

        public static readonly BindableProperty AddItemCommandProperty =
            BindableProperty.Create(nameof(AddItemCommand), typeof(ICommand), typeof(SpeedDialView));

        public static readonly BindableProperty AddContainerCommandProperty =
            BindableProperty.Create(nameof(AddContainerCommand), typeof(ICommand), typeof(SpeedDialView));

        public static readonly BindableProperty AddLocationCommandProperty =
            BindableProperty.Create(nameof(AddLocationCommand), typeof(ICommand), typeof(SpeedDialView));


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


        public ICommand AddLocationCommand
        {
            get => (ICommand)GetValue(AddLocationCommandProperty);
            set => SetValue(AddLocationCommandProperty, value);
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
            cancellationTokenSource?.Cancel();
            cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;

            if (MainFab == null || ContainerRow == null || ItemRow == null || BringRow == null || LocationRow == null)
                return;

            MainFab.CancelAnimations();
            ItemRow.CancelAnimations();
            ContainerRow.CancelAnimations();
            BringRow.CancelAnimations();
            LocationRow.CancelAnimations();

            uint duration = 250;
            double rotation = opened ? 135 : 0;

            ContainerRow.IsVisible = ItemRow.IsVisible = true;

            var activeRows = new List<View>();
            if (AddItemCommand != null) activeRows.Add(ItemRow);
            if (AddContainerCommand != null) activeRows.Add(ContainerRow);
            if (BringExistingCommand != null) activeRows.Add(BringRow);
            if (AddLocationCommand != null) activeRows.Add(LocationRow);

            if (opened)
            {
                foreach (var row in activeRows)
                {
                    row.Opacity = 0;
                    row.Scale = 0.5;
                    row.TranslationX = 30;
                }

                try
                {
                    // 1. Rotate Main Button (+ to x)
                    _ = MainFab.RotateTo(rotation, duration, Easing.CubicInOut);
                    await AnimateRow(ItemRow, duration, cancellationToken);
                    await Task.Delay(5, cancellationToken);
                    await AnimateRow(ContainerRow, duration, cancellationToken);
                    await Task.Delay(5, cancellationToken);
                    await Task.WhenAll(AnimateRow(BringRow, duration, cancellationToken), AnimateRow(LocationRow, duration, cancellationToken));
                }
                catch (OperationCanceledException) { /* Animation pivoted, ignore */ }
            }
            else
            {
                // 3. Reverse collapse
                await Task.WhenAll(
                    ItemRow.FadeTo(0, duration / 2),
                    ItemRow.ScaleTo(0.5, duration / 2),
                    ItemRow.TranslateTo(30, 0, duration / 2),

                    ContainerRow.FadeTo(0, duration / 2),
                    ContainerRow.ScaleTo(0.5, duration / 2),
                    ContainerRow.TranslateTo(30, 0, duration / 2),

                    BringRow.FadeTo(0, duration / 2),
                    BringRow.ScaleTo(0.5, duration / 2),
                    BringRow.TranslateTo(30, 0, duration / 2),
                    LocationRow.FadeTo(0, duration / 2),
                    LocationRow.ScaleTo(0.5, duration / 2),
                    LocationRow.TranslateTo(30, 0, duration / 2)
                );
            }
        }

        private Task AnimateRow(View row, uint duration, CancellationToken token)
        {
            if (token.IsCancellationRequested || row == null) return Task.CompletedTask;

            return Task.WhenAll(
                row.FadeTo(1, duration),
                row.ScaleTo(1, duration, Easing.CubicOut),
                row.TranslateTo(0, 0, duration, Easing.CubicOut)
            );
        }
    }
}
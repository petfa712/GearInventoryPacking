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

        private static async void OnIsOpenedChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SpeedDialView view)
            {
                await view.AnimateState((bool)newValue);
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

                // 1. Rotate Main Button (+ to x) - starts now, runs alongside the row
                // animations below.
                var rotateTask = MainFab.RotateToAsync(rotation, duration, Easing.CubicInOut);
                try
                {
                    await AnimateRow(ItemRow, duration, cancellationToken);
                    await Task.Delay(5, cancellationToken);
                    await AnimateRow(ContainerRow, duration, cancellationToken);
                    await Task.Delay(5, cancellationToken);
                    await Task.WhenAll(rotateTask, AnimateRow(BringRow, duration, cancellationToken), AnimateRow(LocationRow, duration, cancellationToken));
                }
                catch (OperationCanceledException) { /* Animation pivoted, ignore */ }
                finally
                {
                    // RotateToAsync doesn't throw on cancellation (the next AnimateState
                    // call's MainFab.CancelAnimations() just completes it early with a
                    // bool result), so this is only about not leaving it unobserved on
                    // the cancellation path above, not catching a new failure mode.
                    if (!rotateTask.IsCompleted) await rotateTask;
                }
            }
            else
            {
                // 3. Reverse collapse, rotating the main button back (x to +)
                await Task.WhenAll(
                    MainFab.RotateToAsync(rotation, duration / 2, Easing.CubicInOut),

                    ItemRow.FadeToAsync(0, duration / 2),
                    ItemRow.ScaleToAsync(0.5, duration / 2),
                    ItemRow.TranslateToAsync(30, 0, duration / 2),

                    ContainerRow.FadeToAsync(0, duration / 2),
                    ContainerRow.ScaleToAsync(0.5, duration / 2),
                    ContainerRow.TranslateToAsync(30, 0, duration / 2),

                    BringRow.FadeToAsync(0, duration / 2),
                    BringRow.ScaleToAsync(0.5, duration / 2),
                    BringRow.TranslateToAsync(30, 0, duration / 2),
                    LocationRow.FadeToAsync(0, duration / 2),
                    LocationRow.ScaleToAsync(0.5, duration / 2),
                    LocationRow.TranslateToAsync(30, 0, duration / 2)
                );
            }
        }

        private Task AnimateRow(View row, uint duration, CancellationToken token)
        {
            if (token.IsCancellationRequested || row == null) return Task.CompletedTask;

            return Task.WhenAll(
                row.FadeToAsync(1, duration),
                row.ScaleToAsync(1, duration, Easing.CubicOut),
                row.TranslateToAsync(0, 0, duration, Easing.CubicOut)
            );
        }
    }
}
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace GearInventoryPacking.UI.Components
{
    public partial class SpeedDialView : ContentView
    {
        private const uint AnimationDuration = 250;
        private const double OpenedRotation = 135;
        private const double ClosedRotation = 0;

        private CancellationTokenSource? cancellationTokenSource;

        public static readonly BindableProperty IsOpenedProperty =
            BindableProperty.Create(nameof(IsOpened), typeof(bool), typeof(SpeedDialView), false, propertyChanged: OnIsOpenedChanged);

        public bool IsOpened
        {
            get => (bool)GetValue(IsOpenedProperty);
            set => SetValue(IsOpenedProperty, value);
        }

        // Listed top to bottom, as they appear above the main button.
        public ObservableCollection<SpeedDialAction> Actions { get; } = [];

        public SpeedDialView()
        {
            InitializeComponent();
            Actions.CollectionChanged += OnActionsChanged;
        }

        // The actions aren't part of the visual tree, so they need the page's binding
        // context passed on for their commands to bind.
        protected override void OnBindingContextChanged()
        {
            base.OnBindingContextChanged();
            foreach (var action in Actions)
            {
                SetInheritedBindingContext(action, BindingContext);
            }
        }

        private void OnActionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            foreach (var action in e.NewItems?.OfType<SpeedDialAction>() ?? [])
            {
                SetInheritedBindingContext(action, BindingContext);
            }
        }

        private void OnToggleClicked(object sender, EventArgs e)
        {
            IsOpened = !IsOpened;
        }

        private void OnActionTapped(object? sender, TappedEventArgs e)
        {
            IsOpened = false;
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

            var rows = RowsNearestTheMainButtonFirst();

            MainFab.CancelAnimations();
            foreach (var row in rows)
            {
                row.CancelAnimations();
            }

            if (opened)
            {
                await ExpandAsync(rows, cancellationToken);
            }
            else
            {
                await CollapseAsync(rows);
            }
        }

        private List<View> RowsNearestTheMainButtonFirst()
            => ActionRows.Children.OfType<View>().Reverse().ToList();

        private async Task ExpandAsync(List<View> rows, CancellationToken cancellationToken)
        {
            foreach (var row in rows)
            {
                row.IsVisible = true;
                row.Opacity = 0;
                row.Scale = 0.5;
                row.TranslationX = 30;
            }

            // Rotates + to x alongside the rows fanning out one after another.
            var rotateTask = MainFab.RotateToAsync(OpenedRotation, AnimationDuration, Easing.CubicInOut);
            try
            {
                foreach (var row in rows)
                {
                    await AnimateRowIn(row, cancellationToken);
                    await Task.Delay(5, cancellationToken);
                }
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

        private async Task CollapseAsync(List<View> rows)
        {
            var halfDuration = AnimationDuration / 2;
            var animations = rows
                .Select(row => AnimateRowOut(row, halfDuration))
                .Append(MainFab.RotateToAsync(ClosedRotation, halfDuration, Easing.CubicInOut));

            await Task.WhenAll(animations);

            // Hidden rather than just transparent, so collapsed rows stop catching taps
            // meant for the list underneath.
            if (IsOpened) return;
            foreach (var row in rows)
            {
                row.IsVisible = false;
            }
        }

        private static Task AnimateRowIn(View row, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return Task.CompletedTask;

            return Task.WhenAll(
                row.FadeToAsync(1, AnimationDuration),
                row.ScaleToAsync(1, AnimationDuration, Easing.CubicOut),
                row.TranslateToAsync(0, 0, AnimationDuration, Easing.CubicOut));
        }

        private static Task AnimateRowOut(View row, uint duration)
            => Task.WhenAll(
                row.FadeToAsync(0, duration),
                row.ScaleToAsync(0.5, duration),
                row.TranslateToAsync(30, 0, duration));
    }
}

namespace GearInventoryPacking.UI.GUIServices
{
    public class DebounceService : IDebounceService
    {
        private readonly IDispatcher dispatcher;

        public DebounceService(IDispatcher dispatcher)
        {
            this.dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        }

        public IDispatcherTimer CreateAsyncDebounceTimer(TimeSpan interval, Func<Task> asyncAction)
        {
            var debounceTimer = dispatcher.CreateTimer();
            debounceTimer.Interval = TimeSpan.FromMilliseconds(500);

            debounceTimer.Tick += (sender, e) =>
            {
#pragma warning disable CS4014 // Tick event handler designed for sync handlers
                asyncAction.Invoke();
#pragma warning restore CS4014
                debounceTimer?.Stop();
            };
            return debounceTimer;
        }

        public IDispatcherTimer CreateSyncDebounceTimer(TimeSpan interval, Action syncAction)
        {
            var debounceTimer = dispatcher.CreateTimer();
            debounceTimer.Interval = TimeSpan.FromMilliseconds(500);

            debounceTimer.Tick += (sender, e) =>
            {
                syncAction.Invoke();
                debounceTimer?.Stop();
            };
            return debounceTimer;
        }
    }
}

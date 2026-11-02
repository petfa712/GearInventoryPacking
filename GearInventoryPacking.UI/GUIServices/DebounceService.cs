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
            debounceTimer.Interval = interval;

            debounceTimer.Tick += async (sender, e) =>
            {
                // Stop before awaiting: the timer repeats by default, and a slow
                // action must not let a second Tick fire while the first is still
                // running. There's no caller left to hand a failure to once a timer
                // tick fires, so swallow rather than let it reach the UI thread
                // unhandled.
                debounceTimer?.Stop();
                try
                {
                    await asyncAction.Invoke();
                }
                catch
                {
                }
            };
            return debounceTimer;
        }

        public IDispatcherTimer CreateSyncDebounceTimer(TimeSpan interval, Action syncAction)
        {
            var debounceTimer = dispatcher.CreateTimer();
            debounceTimer.Interval = interval;

            debounceTimer.Tick += (sender, e) =>
            {
                syncAction.Invoke();
                debounceTimer?.Stop();
            };
            return debounceTimer;
        }
    }
}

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
                await asyncAction.Invoke();
                debounceTimer?.Stop();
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

using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.GUIServices
{
    // The only place IDispatcherTimer is allowed to appear - IDebounceService itself
    // (Core.Interfaces.Services) exposes IDebounceHandle instead, so nothing above UI
    // has to know this is backed by a MAUI dispatcher timer at all.
    public class DebounceService : IDebounceService
    {
        private readonly IDispatcher dispatcher;

        public DebounceService(IDispatcher dispatcher)
        {
            this.dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        }

        public IDebounceHandle CreateAsyncDebounceTimer(TimeSpan interval, Func<Task> asyncAction)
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
                debounceTimer.Stop();
                try
                {
                    await asyncAction.Invoke();
                }
                catch
                {
                }
            };
            return new DispatcherTimerHandle(debounceTimer);
        }

        public IDebounceHandle CreateSyncDebounceTimer(TimeSpan interval, Action syncAction)
        {
            var debounceTimer = dispatcher.CreateTimer();
            debounceTimer.Interval = interval;

            debounceTimer.Tick += (sender, e) =>
            {
                syncAction.Invoke();
                debounceTimer.Stop();
            };
            return new DispatcherTimerHandle(debounceTimer);
        }

        private sealed class DispatcherTimerHandle(IDispatcherTimer timer) : IDebounceHandle
        {
            public void Start() => timer.Start();
            public void Stop() => timer.Stop();
        }
    }
}

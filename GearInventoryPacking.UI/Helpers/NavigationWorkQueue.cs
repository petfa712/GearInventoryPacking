namespace GearInventoryPacking.UI.Helpers;

// Shell calls ApplyQueryAttributes synchronously, so a page can't await its loading
// there. It queues the work here instead and OnAppearing awaits it, in queue order,
// so a load always finishes before a selection is applied on top of it.
public sealed class NavigationWorkQueue
{
    private readonly Queue<Func<Task>> pendingWork = new();

    public void Enqueue(Func<Task> work) => pendingWork.Enqueue(work);

    public async Task RunPendingAsync()
    {
        while (pendingWork.TryDequeue(out var work))
        {
            await work();
        }
    }
}

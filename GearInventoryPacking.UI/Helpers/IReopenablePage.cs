namespace GearInventoryPacking.UI.Helpers
{
    // A page that can be opened again from just the id of what it shows (see OpenPageRestorer).
    // The id is 0 while there is nothing to reopen, such as a new item not saved yet.
    public interface IReopenablePage
    {
        int ReopenEntityId { get; }
    }
}

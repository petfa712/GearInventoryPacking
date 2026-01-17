namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IPathProvider
    {
        string GetDatabasePath();
        string GetTemporaryCachePath(string fileName);
    }
}

using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.GUIServices
{
    public class PathProvider : IPathProvider
    {
        public string GetDatabasePath()
        => Path.Combine(FileSystem.AppDataDirectory, "Database", "Loadout.db");

        public string GetTemporaryCachePath(string fileName)
            => Path.Combine(FileSystem.CacheDirectory, fileName);
    }
}

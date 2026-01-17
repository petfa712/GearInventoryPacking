using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.GUIServices
{
    public class PathProvider : IPathProvider
    {
        public string GetDatabasePath()
        => Path.Combine(FileSystem.AppDataDirectory, "gear.db");

        public string GetTemporaryCachePath(string fileName)
            => Path.Combine(FileSystem.CacheDirectory, fileName);
    }
}

namespace GearInventoryPacking.Core.Helpers
{
    public static class MaterializedPath
    {
        public static string ForContainer(string? parentPath, int containerId)
            => string.IsNullOrEmpty(parentPath) ? $"/{containerId}/" : $"{parentPath}{containerId}/";

        public static string ForItem(string? containerPath)
            => containerPath ?? string.Empty;
    }
}

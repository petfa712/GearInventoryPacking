namespace GearInventoryPacking.Core.Helpers
{
    public static class MaterializedPath
    {
        public static string ForContainer(string? parentPath, int containerId)
            => string.IsNullOrEmpty(parentPath) ? $"/{containerId}/" : $"{parentPath}{containerId}/";

        public static string ForItem(string? containerPath)
            => containerPath ?? string.Empty;

        public static int DepthOf(string containerPath)
            => ContainerIdsIn(containerPath).Length - 1;

        // Every container directly after its parent, siblings in id order: /2/, /2/5/, /10/.
        public static IComparer<string> TreeOrder { get; } = Comparer<string>.Create(CompareInTreeOrder);

        private static int CompareInTreeOrder(string? leftPath, string? rightPath)
        {
            var leftIds = ContainerIdsIn(leftPath ?? string.Empty);
            var rightIds = ContainerIdsIn(rightPath ?? string.Empty);
            var sharedLength = Math.Min(leftIds.Length, rightIds.Length);

            for (var index = 0; index < sharedLength; index++)
            {
                var comparison = leftIds[index].CompareTo(rightIds[index]);
                if (comparison != 0) return comparison;
            }

            return leftIds.Length.CompareTo(rightIds.Length);
        }

        private static int[] ContainerIdsIn(string path)
            => path.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
    }
}

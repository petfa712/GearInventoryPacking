using System.Text.RegularExpressions;

namespace GearInventoryPacking.Core.Helpers
{
    public class NaturalStringComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (x == y) return 0;
            if (x == null) return -1;
            if (y == null) return 1;

            var xChunks = Regex.Split(x, "([0-9]+)");
            var yChunks = Regex.Split(y, "([0-9]+)");

            for (int i = 0; i < Math.Min(xChunks.Length, yChunks.Length); i++)
            {
                var left = xChunks[i];
                var right = yChunks[i];

                if (left == right) continue;

                if (long.TryParse(left, out long xVal) && long.TryParse(right, out long yVal))
                {
                    int result = xVal.CompareTo(yVal);
                    if (result != 0) return result;
                }
                else
                {
                    int result = string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
                    if (result != 0) return result;
                }
            }

            return xChunks.Length.CompareTo(yChunks.Length);
        }
    }
}
using System.Globalization;
using System.Text.RegularExpressions;

namespace GearInventoryPacking.Core.Helpers
{
    public class NaturalStringComparer : IComparer<string>
    {
        // Swedish alphabetical order whatever language the device is set to: å, ä and ö
        // are letters of their own and come after z. Case only decides between otherwise
        // equal names; asking to ignore case drops the Swedish rules on Android.
        private static readonly StringComparer LetterComparer =
            StringComparer.Create(CultureInfo.GetCultureInfo("sv-SE"), ignoreCase: false);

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
                    int result = LetterComparer.Compare(left, right);
                    if (result != 0) return result;
                }
            }

            return xChunks.Length.CompareTo(yChunks.Length);
        }
    }
}
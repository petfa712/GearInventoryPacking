namespace GearInventoryPacking.UI.Helpers;
public static class TagColorGenerator
{
    private static readonly string[] Palette =
    [
            "#FF7F11", // Orange
            "#FFD200", // Yellow (Bright! Needs Black text)
            "#0F992F", // Green #098205
            "#0BA2B3", // Cyan/Turquoise
            "#2948FF", // Blue
            "#C22CE6", // Purple
            "#F33D73", // Pink   ##c9247c, #de2626
    ];

    public static string Generate(string tagName)
    {
        if (string.IsNullOrWhiteSpace(tagName)) return "#512BD4";

        int hash = tagName.Trim().ToLower().GetHashCode();
        int index = Math.Abs(hash) % Palette.Length;
        return Palette[index];
    }
}
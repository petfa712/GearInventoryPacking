namespace GearInventoryPacking.UI.Helpers;
public static class TagColorGenerator
{
    private static readonly string[] Palette =
    [
"#E6194B", // Red
    "#3CB44B", // Green
    "#FFE119", // Yellow (Bright! Needs Black text)
    "#4363D8", // Blue
    "#F58231", // Orange
    "#911EB4", // Purple
    "#42E4FF", // Sky Blue (Bright! Needs Black text)
    "#F032E6", // Magenta
    "#BFEF45", // Lime (Bright! Needs Black text)
    "#FABEBE"  // Rosy Pink
    ];

    public static string Generate(string tagName)
    {
        if (string.IsNullOrWhiteSpace(tagName)) return "#512BD4";

        int hash = tagName.Trim().ToLower().GetHashCode();
        int index = Math.Abs(hash) % Palette.Length;
        return Palette[index];
    }
}
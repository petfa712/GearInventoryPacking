namespace GearInventoryPacking.UI.Helpers;
public static class TagColorGenerator
{
    public static string Generate(string tagName)
    {
        if (string.IsNullOrWhiteSpace(tagName)) return "#512BD4";

        int hash = GetDeterministicHash(tagName);
        int index = Math.Abs(hash) % TagPalette.ColorKeys.Length;
        return TagPalette.ColorKeys[index];
    }

    public static int GetDeterministicHash(string input)
    {
        if (string.IsNullOrEmpty(input)) return 0;

        var trimmedInput = input.Trim().ToLower();

        unchecked
        {
            uint hash = 5381;
            foreach (char c in trimmedInput)
            {
                hash = ((hash << 5) + hash) + c; 
            }
            return (int)hash;
        }
    }
}
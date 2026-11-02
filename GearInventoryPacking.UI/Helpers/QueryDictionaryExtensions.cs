namespace GearInventoryPacking.UI.Helpers
{
    // Every page's IQueryAttributable implementation needs to pull a typed value out of
    // MAUI's navigation query dictionary (whose values arrive as boxed objects, not the
    // target type) - one place for that instead of a TryGetValue+TryParse pair per key.
    public static class QueryDictionaryExtensions
    {
        public static bool TryGetInt(this IDictionary<string, object> query, string key, out int value)
        {
            value = default;
            return query.TryGetValue(key, out var raw) && int.TryParse(raw?.ToString(), out value);
        }

        public static bool TryGetBool(this IDictionary<string, object> query, string key, out bool value)
        {
            value = default;
            return query.TryGetValue(key, out var raw) && bool.TryParse(raw?.ToString(), out value);
        }

        public static bool TryGetEnum<TEnum>(this IDictionary<string, object> query, string key, out TEnum value) where TEnum : struct, Enum
        {
            value = default;
            return query.TryGetValue(key, out var raw) && Enum.TryParse(raw?.ToString(), out value);
        }
    }
}

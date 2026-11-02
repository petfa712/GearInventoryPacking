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

        // Shared by every detail page (Item/Containers/Locations): a key absent from this
        // particular navigation falls back to the view model's own current value, not a
        // page-cached one, so a just-saved entity's real id survives a later return trip
        // from a sub-picker that doesn't resend it.
        public static (int EntityId, bool StartEditing) ResolveEntityNavigation(
            this IDictionary<string, object> query, int currentEntityId, bool currentlyEditing)
        {
            var entityId = query.TryGetInt(NavigationKeys.EntityId, out int id) ? id : currentEntityId;
            var startEditing = query.TryGetBool(NavigationKeys.StartEditing, out bool editMode) ? editMode : currentlyEditing;
            return (entityId, startEditing);
        }

        // Shared by ItemDetailPage and ContainersDetailPage: both forward "returning from
        // the parent container/location picker" straight through to the view model.
        public static (int? ParentContainerId, int? ParentLocationId) ResolveParentSelection(this IDictionary<string, object> query)
        {
            int? parentContainerId = query.TryGetInt(NavigationKeys.ParentContainerId, out int containerId) ? containerId : null;
            int? parentLocationId = query.TryGetInt(NavigationKeys.ParentLocationId, out int locationId) ? locationId : null;
            return (parentContainerId, parentLocationId);
        }
    }
}

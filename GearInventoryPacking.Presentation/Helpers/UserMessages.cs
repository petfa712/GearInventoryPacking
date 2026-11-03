namespace GearInventoryPacking.Presentation.Helpers
{
    public static class UserMessages
    {
        public const string FailedToApplyParentSelection = "Failed to apply the selected parent container or location.";

        public static string GetEmptyStateMessage(string entityTypeNamePlural, int? totalEntityCount = null, bool? IsMissingTab = null )
        {
            if (totalEntityCount is not null and > 0)
            {
                return $"No {entityTypeNamePlural} matched the search criteria.";
            }

            else if(IsMissingTab is not null and true)
            {
                return "✓ Nothing is missing!";
            }

            else
            {
                return $"Empty, tap ✚ to add {entityTypeNamePlural}.";
            }
        }

        public static string GetPageTitle<T>(T? entity, string entityTypeName, bool isEditing, string? name = null)
        {
            if (entity == null)
            {
                return $"Add new {entityTypeName.ToLower()}";
            }

            if (isEditing && name != null)
            {
                return $"Edit {name}";
            }

            return string.Empty;
        }
        public static string EntityNotFound(string EntityTypeName)
        {
            return $"{EntityTypeName} not found.";
        }
    }

}
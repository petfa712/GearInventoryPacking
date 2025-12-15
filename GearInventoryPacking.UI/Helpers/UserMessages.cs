namespace GearInventoryPacking.UI.Helpers
{
    public static class UserMessages
    {        public static string GetEmptyStateMessage(string entityNamePlural, int? totalEntityCount = null, bool? IsMissingTab = null )
        {
            if (totalEntityCount is not null and > 0)
            {
                return $"No {entityNamePlural} matched the search criteria.";
            }

            else if(IsMissingTab is not null and true)
            {
                return "✓ Nothing is missing!";
            }

            else
            {
                return $"Empty, tap ✚ to add {entityNamePlural}.";
            }
        }   
        

    }
}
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

        public static class SpeedDial
        {
            public const string NewLocation = "New location";
            public const string NewLocationIcon = "📍";
            public const string NewContainer = "New container";
            public const string NewContainerIcon = "📦";
            public const string NewItem = "New item";
            public const string NewItemIcon = "🥾";
            public const string BringHere = "Bring here";
            public const string BringHereIcon = "📥";
            public const string NewTrip = "New trip";
            public const string NewTripIcon = "🧳";
            public const string NewTemplate = "New template";
            public const string NewTemplateIcon = "📋";
        }

        public static class Packing
        {
            public const string PackingListTypeName = "packing list";
            public const string NoPackingListsYet = "No packing lists yet - create a trip or a template to get started.";
            public const string UnplacedGroupName = "Unplaced";
            public const string GatheredGroupName = "Gathered";
            public const string ReturnedGroupName = "Returned";
            public const string NotInABag = "Not in a bag";
            public const string NotInsideAnotherBag = "Not inside another bag";

            public const string NewTripTitle = "New trip";
            public const string NewTripPrompt = "Name this trip";
            public const string NewTripPlaceholder = "Weekend camping";
            public const string NewTemplateTitle = "New template";
            public const string NewTemplatePrompt = "Name this template";
            public const string NewTemplatePlaceholder = "Camping gear";
            public static string NewTripFromTemplatePrompt(string templateName) => $"Name this trip (from \"{templateName}\")";

            public const string ClearSelectionTitle = "Clear selection?";
            public static string ClearSelectionMessage(int selectedCount) => $"Remove all {selectedCount} item(s) from this list? Nothing is saved until you tap Save.";

            public static string PackedSummary(int packedCount, int entryCount) => $"{packedCount} of {entryCount} packed";
            public static string BagCount(int packedCount, int entryCount) => $"{packedCount}/{entryCount}";
            public static string LinkedTo(string storageContainerName) => $"Linked to {storageContainerName}";
            public static string NameWithQuantity(string name, int quantity) => quantity > 1 ? $"{name} ×{quantity}" : name;
            public const string PackHint = "Tap an item to choose its bag. Hold one to select it and tap more, then drag them onto a bag. Tick items as they go in.";
            public static string SelectedCount(int selectedCount) => $"{selectedCount} selected";
            public static string PlaceEntryTitle(string entryName) => $"Put '{entryName}' in...";
            public static string PlaceSelectedTitle(int selectedCount) => $"Put {selectedCount} item(s) in...";
            public static string PutBagInsideTitle(string bagName) => $"Put '{bagName}' inside...";
            public const string PutInsideAnotherBagAction = "Put inside another bag";
            public const string AddBagInsideAction = "Add a bag inside";
            public const string RemoveBagAction = "Remove bag";
            public const string NoBagsYetTitle = "No bags yet";
            public const string NoBagsYetMessage = "Add a bag with the + button first.";

            public const string RemoveBagTitle = "Remove bag?";
            public static string RemoveBagMessage(string bagName) => $"Remove '{bagName}' and the bags inside it? The items in them go back to \"{NotInABag}\".";

            public static string SelectionSaved(int selectedCount, string packingListName) => $"Saved {selectedCount} item(s) to {packingListName}";

            public const string FailedToLoadPackingLists = "Failed to load packing lists.";
            public const string FailedToCreateTrip = "Failed to create trip.";
            public const string FailedToCreateTemplate = "Failed to create template.";
            public const string FailedToCreateTripFromTemplate = "Failed to create trip from template.";
            public const string FailedToLoadItemsToSelect = "Failed to load items to select from.";
            public const string FailedToSaveSelection = "Failed to save the selection.";
            public const string FailedToLoadEntriesToGather = "Failed to load entries to gather.";
            public const string FailedToStartGathering = "Failed to start gathering.";
            public const string FailedToMarkGathered = "Failed to mark the entry gathered.";
            public const string FailedToStartPacking = "Failed to advance to packing.";
            public const string FailedToLoadBags = "Failed to load the bags.";
            public const string FailedToPlaceEntry = "Failed to put the item in the bag.";
            public const string FailedToMarkPacked = "Failed to tick the item.";
            public const string FailedToTickBag = "Failed to tick the bag.";
            public const string FailedToAddBag = "Failed to add the bag.";
            public const string FailedToMoveBag = "Failed to move the bag.";
            public const string FailedToRemoveBag = "Failed to remove the bag.";
            public const string FailedToStartReturning = "Failed to advance to returning.";
            public const string FailedToLoadEntriesToReturn = "Failed to load entries to return.";
            public const string FailedToMarkReturned = "Failed to mark the entry returned.";
            public const string FailedToCompleteTrip = "Failed to complete the trip.";
        }
    }

}
namespace GearInventoryPacking.UI.Helpers
{
    // Android stops apps in the background when it needs the memory, and starts them afresh
    // when the user switches back, which would land them on the start screen. The open page
    // is saved with the state Android keeps for the app, and reopened, in view mode, when
    // Android brings the app back. Swiping the app away still starts it on the start screen.
    public static class OpenPageRestorer
    {
        private const string RouteKey = "OpenPage.Route";
        private const string EntityIdKey = "OpenPage.EntityId";

        public static Dictionary<string, string> StateOfOpenPage(Shell? shell)
        {
            if (shell?.CurrentPage is not IReopenablePage { ReopenEntityId: > 0 and var entityId }) return [];

            return new Dictionary<string, string>
            {
                [RouteKey] = TabAndPageRoute(shell.CurrentState.Location.OriginalString),
                [EntityIdKey] = entityId.ToString()
            };
        }

        public static void ReopenSavedPage(Shell shell, IPersistedState? savedState)
        {
            if (TryReadOpenPage(savedState, out var route, out var entityId))
            {
                ReopenWhenLoaded(shell, route, entityId);
            }
        }

        // "//PackingMenu/PackingListBrowserPage/PackingPackPage" becomes
        // "//PackingMenu/PackingPackPage": the pages between need ids of their own.
        private static string TabAndPageRoute(string location)
        {
            var segments = location.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return $"//{segments[0]}/{segments[^1]}";
        }

        private static bool TryReadOpenPage(IPersistedState? savedState, out string route, out int entityId)
        {
            route = string.Empty;
            entityId = 0;
            if (savedState == null) return false;

            var hasRoute = savedState.TryGetValue(RouteKey, out var savedRoute) && !string.IsNullOrEmpty(savedRoute);
            var hasEntityId = savedState.TryGetValue(EntityIdKey, out var savedEntityId) && int.TryParse(savedEntityId, out entityId);
            if (!hasRoute || !hasEntityId) return false;

            route = savedRoute!;
            return true;
        }

        private static void ReopenWhenLoaded(Shell shell, string route, int entityId)
        {
            async void ReopenOnce(object? sender, EventArgs args)
            {
                shell.Loaded -= ReopenOnce;
                var parameters = new Dictionary<string, object>
                {
                    [NavigationKeys.EntityId] = entityId,
                    [NavigationKeys.StartEditing] = false
                };

                // A page that can't be reopened, say because its trip was deleted, just
                // leaves the user on the start screen.
                try
                {
                    await shell.GoToAsync(route, parameters);
                }
                catch (Exception)
                {
                }
            }

            shell.Loaded += ReopenOnce;
        }
    }
}

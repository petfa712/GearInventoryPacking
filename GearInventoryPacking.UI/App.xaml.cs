using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.UI.Resources.Styles;

namespace GearInventoryPacking.UI
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        private readonly DatabaseMigrationService migrationService;
        private readonly IInventoryRepository repository;

        // Inject the migration service
        public App(IServiceProvider serviceProvider, DatabaseMigrationService migrationService, IInventoryRepository inventoryRepository)
        {
            InitializeComponent(); // If this errors, check App.xaml for typos!

            this.migrationService = migrationService;
            this.repository = inventoryRepository;

            // Theme Setup
            var requestedTheme = AppInfo.RequestedTheme;
            UpdateTheme(requestedTheme);
            RequestedThemeChanged += (s, e) => UpdateTheme(e.RequestedTheme);

            // Set Main Page
            MainPage = serviceProvider.GetService<AppShell>();
        }

        // SAFE: Database Init runs after the app is fully launched
        protected override void OnStart()
        {
            base.OnStart();
            migrationService.Initialize();
            Task.Run(async () =>
            {
                try
                {
                    // This forces EF Core to build its model and open the connection.
                    // We don't care about the result, we just want the "work" to happen now.
                    await repository.GetAllStorageLocationsAsync();

                    Console.WriteLine("DEBUG: Database warmed up successfully.");
                }
                catch (Exception ex)
                {
                    // Swallow errors here. If the DB is broken, 
                    // the user will find out when they actually try to use a feature.
                    Console.WriteLine($"DEBUG: Warm-up failed: {ex.Message}");
                }
            });
        }

        private void UpdateTheme(AppTheme theme)
        {
            var nav = this.Resources.MergedDictionaries;

            if (nav != null)
            {
                // Find existing theme dictionary
                var existingTheme = nav.FirstOrDefault(d => d.Source != null &&
                    (d.Source.OriginalString.Contains("ThemeLight") ||
                     d.Source.OriginalString.Contains("ThemeDark")));

                // Remove it
                if (existingTheme != null)
                    nav.Remove(existingTheme);

                // Create and Add the new dictionary
                var newTheme = new ResourceDictionary();

                if (theme == AppTheme.Dark)
                    newTheme = new ThemeDark();
                else
                    newTheme = new ThemeLight();

                nav.Add(newTheme);
            }
        }
    }
}
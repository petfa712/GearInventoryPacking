using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.UI.Resources.Styles;

namespace GearInventoryPacking.UI
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        private readonly DatabaseMigrationService migrationService;
        private readonly IInventoryRepository repository;

        public App(IServiceProvider serviceProvider, DatabaseMigrationService migrationService, IInventoryRepository inventoryRepository)
        {
            InitializeComponent(); 

            this.migrationService = migrationService;
            this.repository = inventoryRepository;

            // Theme Setup
            var requestedTheme = (AppTheme)Preferences.Default.Get("App_Theme", (int)AppInfo.RequestedTheme);
            UpdateTheme(requestedTheme);
            RequestedThemeChanged += (s, e) => UpdateTheme(e.RequestedTheme);

            // Set Main Page
            MainPage = serviceProvider.GetService<AppShell>();
        }

        protected override void OnStart()
        {
            base.OnStart();
            migrationService.Initialize();
            Task.Run(async () =>
            {
                try
                {
                    await repository.GetAllStorageLocationsAsync();

                    Console.WriteLine("DEBUG: Database warmed up successfully.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"DEBUG: Warm-up failed: {ex.Message}");
                }
            });
        }

        private void UpdateTheme(AppTheme theme)
        {
            var nav = this.Resources.MergedDictionaries;

            if (nav != null)
            {
                var existingTheme = nav.FirstOrDefault(d => d.Source != null &&
                    (d.Source.OriginalString.Contains("ThemeLight") ||
                     d.Source.OriginalString.Contains("ThemeDark")));

                if (existingTheme != null)
                    nav.Remove(existingTheme);

                var newTheme = new ResourceDictionary();

                if (theme == AppTheme.Dark)
                    newTheme = new ThemeDark();
                else
                    newTheme = new ThemeLight();

                nav.Add(newTheme);

                UserAppTheme = theme;
            }
        }
    }
}
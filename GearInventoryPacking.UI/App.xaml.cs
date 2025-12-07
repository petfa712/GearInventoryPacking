using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.UI.Resources.Styles;

namespace GearInventoryPacking.UI
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        private readonly DatabaseMigrationService migrationService;

        // Inject the migration service
        public App(IServiceProvider serviceProvider, DatabaseMigrationService migrationService)
        {
            InitializeComponent(); // If this errors, check App.xaml for typos!

            this.migrationService = migrationService;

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
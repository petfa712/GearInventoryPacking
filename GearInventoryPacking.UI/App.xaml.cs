using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.UI.Resources.Styles;

namespace GearInventoryPacking.UI
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        private readonly IServiceProvider serviceProvider;
        private readonly DatabaseMigrationService migrationService;

        public App(IServiceProvider serviceProvider, DatabaseMigrationService migrationService)
        {
            InitializeComponent();

            this.serviceProvider = serviceProvider;
            this.migrationService = migrationService;

            var userAppThemeInt = (int)Preferences.Default.Get("App_Theme", (int)AppTheme.Unspecified);
            var userAppTheme = (AppTheme)userAppThemeInt;
            UserAppTheme = userAppTheme;
            var requestedTheme = userAppTheme != AppTheme.Unspecified ? userAppTheme : RequestedTheme;
            UpdateTheme(requestedTheme);
            RequestedThemeChanged += (s, e) =>
            {
                if (UserAppTheme == AppTheme.Unspecified)
                {
                    UpdateTheme(e.RequestedTheme);
                }
            };
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var shell = serviceProvider.GetRequiredService<AppShell>();
            var window = new Window(shell);
            OpenPageRestorer.ReopenSavedPage(shell, activationState?.State);
            return window;
        }

        public void InternalUpdateThemeNotification(AppTheme theme)
        {
            if(theme == AppTheme.Unspecified)
            {
                theme = RequestedTheme;
            }
                UpdateTheme(theme);
            OnPropertyChanged(nameof(UserAppTheme));
        }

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
            }
        }
    }
}
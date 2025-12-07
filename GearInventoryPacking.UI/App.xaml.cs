    namespace GearInventoryPacking.UI
    {
        public partial class App : Microsoft.Maui.Controls.Application
        {
            public App(IServiceProvider serviceProvider)
            {
                InitializeComponent();
                UpdateTheme(RequestedTheme);
                RequestedThemeChanged += (s, e) => UpdateTheme(e.RequestedTheme);
                MainPage = serviceProvider.GetService<AppShell>();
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
                        newTheme.Source = new Uri("Resources/Styles/ThemeDark.xaml", UriKind.Relative);
                    else
                        newTheme.Source = new Uri("Resources/Styles/ThemeLight.xaml", UriKind.Relative);

                    nav.Add(newTheme);
                }
            }
        }
    }   
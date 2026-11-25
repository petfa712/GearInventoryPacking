using Android.App;
using Android.Content.PM;
using Android.OS;
using GearInventoryPacking.UI.Helpers;

namespace GearInventoryPacking.UI.Platforms.Android
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        // Android saves this before it may stop the app in the background, and hands it
        // back to App.CreateWindow when the user returns.
        protected override void OnSaveInstanceState(Bundle outState)
        {
            base.OnSaveInstanceState(outState);

            foreach (var (key, value) in OpenPageRestorer.StateOfOpenPage(Shell.Current))
            {
                outState.PutString(key, value);
            }
        }
    }
}

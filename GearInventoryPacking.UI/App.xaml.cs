namespace GearInventoryPacking.UI
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        public App(MainPage mainPage)
        {
            MainPage = new NavigationPage(mainPage);
        }
    }
}
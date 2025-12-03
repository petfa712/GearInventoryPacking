namespace InventoryPacking
{
    public partial class App : Application
    {
        public App(MainPage mainPage)
        {
            MainPage = new NavigationPage(mainPage);
        }
    }
}
using GearInventoryPacking.Application;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.Infrastructure.Data;
using GearInventoryPacking.Infrastructure.Repositories;
using GearInventoryPacking.UI;
using GearInventoryPacking.UI.GUIServices;
using GearInventoryPacking.UI.Inventory;
using GearInventoryPacking.UI.Menus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Serilog;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "gear.db");

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { /* add fonts if needed */ });

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Debug()
            .WriteTo.File(
            Path.Combine(FileSystem.AppDataDirectory, 
            "GearInventoryPacking_logs.txt"),
            rollingInterval: RollingInterval.Day)
            .CreateLogger();

        builder.Logging.AddSerilog(Log.Logger);

        // Ensure directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        builder.Services.AddDbContext<AppDbContext>(options => 
            options.UseSqlite($"Filename={dbPath}"));

        builder.Services.AddTransient<IStorageLocationService, StorageLocationService>();
        builder.Services.AddTransient<IInventoryRepository, InventoryRepository>();
        builder.Services.AddTransient<AppShell>();
        builder.Services.AddSingleton<IDebounceService, DebounceService>();

        builder.Services.AddTransient<InventoryMenuViewModel>();
        builder.Services.AddTransient<LocationsListViewModel>();
        builder.Services.AddTransient<LocationsDetailViewModel>();

        builder.Services.AddTransient<InventoryMenuView>();
        builder.Services.AddTransient<LocationsListPage>();
        builder.Services.AddTransient<LocationsDetailPage>();

        var app =  builder.Build();

        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
        {

#if WINDOWS
            // Remove the border thickness on Windows
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.UseSystemFocusVisuals = false;
            handler.PlatformView.FocusVisualMargin = new Microsoft.UI.Xaml.Thickness(0);
#elif ANDROID
    // Remove the underline on Android
    //handler.PlatformView.Background = null;
    //handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
    //handler.PlatformView.BackgroundTintList = Microsoft.Maui.Controls.Compatibility.Platform.Android.ColorStateListExtensions.ToAndroid(Microsoft.Maui.Graphics.Colors.Transparent);
#elif IOS || MACCATALYST
            // Remove the border style on iOS/Mac
            //handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#endif
        });
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
        {

#if WINDOWS
            // Remove the border thickness on Windows
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
#elif ANDROID
    // Remove the underline on Android
    //handler.PlatformView.Background = null;
    //handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
    //handler.PlatformView.BackgroundTintList = Microsoft.Maui.Controls.Compatibility.Platform.Android.ColorStateListExtensions.ToAndroid(Microsoft.Maui.Graphics.Colors.Transparent);
#elif IOS || MACCATALYST
            // Remove the border style on iOS/Mac
            //handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#endif
        });
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            dbContext.Database.Migrate();

            //Data seeder with locations, containers and items
            //SampleDataSeeder.Seed(dbContext);
        }

        return app;
    }
}

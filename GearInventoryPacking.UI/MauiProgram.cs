using CommunityToolkit.Maui;
using GearInventoryPacking.Application;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.Infrastructure.Data;
using GearInventoryPacking.Infrastructure.Repositories;
using GearInventoryPacking.Presentation.Inventory.Containers;
using GearInventoryPacking.Presentation.Inventory.Items;
using GearInventoryPacking.Presentation.Inventory.Locations;
using GearInventoryPacking.Presentation.Inventory.Shared;
using GearInventoryPacking.Presentation.Inventory.Tags;
using GearInventoryPacking.Presentation.Menus;
using GearInventoryPacking.Presentation.Packing;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.UI.GUIServices;
using GearInventoryPacking.UI.Inventory.Containers;
using GearInventoryPacking.UI.Inventory.Items;
using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Shared;
using GearInventoryPacking.UI.Inventory.Tags;
using GearInventoryPacking.UI.Menus;
using GearInventoryPacking.UI.Packing;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

namespace GearInventoryPacking.UI
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            try
            {
                var builder = MauiApp.CreateBuilder();
                builder
                    .UseMauiApp<App>()
                    .UseMauiCommunityToolkit()
                    .ConfigureFonts(fonts =>
                    {
                        fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                        fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    });

                // 1. Setup Paths (Cross-platform safe)
                string basePath = FileSystem.AppDataDirectory;

                string dataDirectoryPath = Path.Combine(basePath, "Database");
                string logDirectoryPath = Path.Combine(basePath, "Logs");

                Directory.CreateDirectory(dataDirectoryPath);
                Directory.CreateDirectory(logDirectoryPath);

                string dbPath = Path.Combine(dataDirectoryPath, "Loadout.db");
                string logPath = Path.Combine(logDirectoryPath, "Loadout_logs.txt");

                // 2. Configure Core Systems
                ConfigureLogging(builder, logPath);
                ConfigureDatabase(builder, dbPath);

                // 3. Register Dependencies
                RegisterServices(builder.Services);
                RegisterViewModelsAndPages(builder.Services);

                var app = builder.Build();

                // 4. Post-Build Configuration
                ConfigureHandlers();

                return app;
            }
            catch (Exception ex)
            {
                if (Log.Logger != null)
                {
                    Log.Fatal(ex, "Application failed to build/start.");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"CRITICAL STARTUP ERROR: {ex}");
                }
                throw;
            }
        }

        private static void ConfigureLogging(MauiAppBuilder builder, string logPath)
        {
            // EF Core's debug output is a dozen lines per query, written on the UI thread
            // (SQLite queries run synchronously), which noticeably slowed page loads on Android.
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                .WriteTo.Debug()
                .WriteTo.File(
                    logPath,
                    rollingInterval: RollingInterval.Day)
                .CreateLogger();

            builder.Logging.AddSerilog(Log.Logger);
        }

        private static void ConfigureDatabase(MauiAppBuilder builder, string dbPath)
        {
            builder.Services.AddDbContextFactory<AppDbContext>(options =>
                options.UseSqlite($"Filename={dbPath}"));
        }

        private static void RegisterServices(IServiceCollection services)
        {
            services.AddSingleton<IPathProvider, PathProvider>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IContentHierarchyService, ContentHierarchyService>();
            services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
            services.AddSingleton<IDatabaseMaintenanceService, SqliteDatabaseMaintenanceService>();

            services.AddTransient<IStorageLocationService, StorageLocationService>();
            services.AddTransient<AppShell>();
            services.AddSingleton<IDebounceService, DebounceService>();
            services.AddSingleton<IMainThreadDispatcher, MainThreadDispatcher>();
            services.AddTransient<DatabaseMigrationService>();
            services.AddTransient<IStorageContainerService, StorageContainerService>();
            services.AddTransient<IMaterializedPathsService, MaterializedPathsService>();
            services.AddTransient<IInventoryMovementService, InventoryMovementService>();
            services.AddTransient<IItemService, ItemService>();
            services.AddTransient<ISharedInventoryService, SharedInventoryService>();
            services.AddTransient<IDatabaseService, DatabaseService>();
            services.AddTransient<ITagService, TagService>();
            services.AddTransient<IPackingListService, PackingListService>();
        }

        private static void RegisterViewModelsAndPages(IServiceCollection services)
        {
            // ViewModels
            services.AddTransient<InventoryMenuViewModel>();
            services.AddTransient<LocationsListViewModel>();
            services.AddTransient<LocationsDetailViewModel>();
            services.AddTransient<ContainersListViewModel>();
            services.AddTransient<ContainersDetailViewModel>();
            services.AddTransient<ContainerSelectionViewModel>();
            services.AddTransient<MoveContentViewModel>();
            services.AddTransient<InventorySelectionViewModel>();
            services.AddTransient<ItemsListViewModel>();
            services.AddTransient<ItemDetailViewModel>();
            services.AddTransient<GlobalSearchViewModel>();
            services.AddTransient<TagContentViewModel>();
            services.AddTransient<AddTagToGearViewModel>();
            services.AddTransient<PackingListBrowserViewModel>();
            services.AddTransient<PackingSelectViewModel>();
            services.AddTransient<PackingGatherViewModel>();
            services.AddTransient<PackingBagsViewModel>();
            services.AddTransient<PackingPackViewModel>();
            services.AddTransient<PackingReturnViewModel>();

            // Pages
            services.AddTransient<InventoryMenuView>();
            services.AddTransient<LocationsListPage>();
            services.AddTransient<LocationsDetailPage>();
            services.AddTransient<ContainersListPage>();
            services.AddTransient<ContainersDetailPage>();
            services.AddTransient<ContainerSelectionPage>();
            services.AddTransient<MoveContentPage>();
            services.AddTransient<InventorySelectionPage>();
            services.AddTransient<ItemsListPage>();
            services.AddTransient<ItemDetailPage>();
            services.AddTransient<GlobalSearchPage>();
            services.AddTransient<TagContentPage>();
            services.AddTransient<AddTagToGearPage>();
            services.AddTransient<PackingListBrowserPage>();
            services.AddTransient<PackingSelectPage>();
            services.AddTransient<PackingGatherPage>();
            services.AddTransient<PackingBagsPage>();
            services.AddTransient<PackingPackPage>();
            services.AddTransient<PackingReturnPage>();
        }

        private static void ConfigureHandlers()
        {
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
            {
#if WINDOWS
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                handler.PlatformView.UseSystemFocusVisuals = false;
                handler.PlatformView.FocusVisualMargin = new Microsoft.UI.Xaml.Thickness(0);
#elif ANDROID
                handler.PlatformView.Background = null;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS || MACCATALYST
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#endif
            });

            Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
            {
#if WINDOWS
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                handler.PlatformView.UseSystemFocusVisuals = false;
                handler.PlatformView.FocusVisualMargin = new Microsoft.UI.Xaml.Thickness(0);
#elif ANDROID
                handler.PlatformView.Background = null;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif IOS || MACCATALYST
                //  the background to clear is usually sufficient to remove default styling if any.
                handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#endif
            });
        }
    }
}
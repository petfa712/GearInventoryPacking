using GearInventoryPacking.Application;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GearInventoryPacking.Tests.Fixtures;

// One SQLite file per test, migrated to the current schema, wired through the same
// production DI graph the app uses (UnitOfWorkFactory -> InventoryRepository, the real
// Application services). Never EF's in-memory provider - CLAUDE.md asks for the real
// SQLite provider so tests catch anything in-memory would hide.
public sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly string databasePath;
    private readonly ServiceProvider services;

    public SqliteTestDatabase()
    {
        databasePath = Path.Combine(Path.GetTempPath(), $"GearInventoryPacking.Tests.{Guid.NewGuid():N}.db");

        var serviceCollection = new ServiceCollection();
        serviceCollection.AddLogging();
        serviceCollection.AddDbContextFactory<AppDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));

        serviceCollection.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        serviceCollection.AddSingleton<IContentHierarchyService, ContentHierarchyService>();
        serviceCollection.AddTransient<IMaterializedPathsService, MaterializedPathsService>();
        serviceCollection.AddTransient<IStorageLocationService, StorageLocationService>();
        serviceCollection.AddTransient<IStorageContainerService, StorageContainerService>();
        serviceCollection.AddTransient<IItemService, ItemService>();
        serviceCollection.AddTransient<IInventoryMovementService, InventoryMovementService>();

        services = serviceCollection.BuildServiceProvider();

        using var context = services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext();
        context.Database.Migrate();
        context.StampDatabaseVersion();
    }

    public IStorageLocationService Locations => services.GetRequiredService<IStorageLocationService>();
    public IStorageContainerService Containers => services.GetRequiredService<IStorageContainerService>();
    public IItemService Items => services.GetRequiredService<IItemService>();
    public IInventoryMovementService Movement => services.GetRequiredService<IInventoryMovementService>();

    public async ValueTask DisposeAsync()
    {
        await services.DisposeAsync();

        // Microsoft.Data.Sqlite pools connections, so the file handle can outlive
        // disposing the DbContext. Release the pool before deleting; if some other
        // process still has it open, leave the temp file for the OS to clean up
        // rather than fail the test on cleanup instead of on the assertion.
        SqliteConnection.ClearAllPools();
        try
        {
            if (File.Exists(databasePath)) File.Delete(databasePath);
        }
        catch (IOException)
        {
        }
    }
}

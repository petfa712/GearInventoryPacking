using GearInventoryPacking.Application;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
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
        serviceCollection.AddTransient<IPackingListService, PackingListService>();

        services = serviceCollection.BuildServiceProvider();

        using var context = services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext();
        context.Database.Migrate();
        context.StampDatabaseVersion();
    }

    public IStorageLocationService Locations => services.GetRequiredService<IStorageLocationService>();
    public IStorageContainerService Containers => services.GetRequiredService<IStorageContainerService>();
    public IItemService Items => services.GetRequiredService<IItemService>();
    public IInventoryMovementService Movement => services.GetRequiredService<IInventoryMovementService>();
    public IPackingListService Packing => services.GetRequiredService<IPackingListService>();
    public IUnitOfWorkFactory UnitOfWorkFactory => services.GetRequiredService<IUnitOfWorkFactory>();

    // Shared test-data builders, so every placement-rule test constructs its fixture
    // data the same way instead of copy-pasting the Item/StorageContainer constructor
    // calls (CLAUDE.md: "No copy-pasted logic. Generalise shared behaviour into one place.").
    public async Task<StorageLocation> GivenLocationAsync(string name)
        => await Locations.SaveOrUpdateLocationAsync(Locations.CreateLocation(name));

    public async Task<StorageContainer> GivenContainerAsync(string name, int locationId, int? parentContainerId = null)
        => await Containers.SaveOrUpdateContainerAsync(
            new StorageContainer(name, "", null, parentContainerId, locationId, locationId), []);

    public async Task<Item> GivenItemAsync(string name, int locationId, int? containerId = null)
        => await Items.SaveOrUpdateItemAsync(
            new Item(name, "", 1, 500, containerId, locationId), []);

    public async ValueTask DisposeAsync()
    {
        await services.DisposeAsync();

        // Microsoft.Data.Sqlite pools connections, so the file handle can outlive
        // disposing the DbContext. ClearPool (not ClearAllPools) only releases the
        // pool for this test's own connection string, so it can't tear down a
        // different, concurrently-running test's connection under xUnit's default
        // cross-class parallelism.
        SqliteConnection.ClearPool(new SqliteConnection($"Data Source={databasePath}"));
        try
        {
            if (File.Exists(databasePath)) File.Delete(databasePath);
        }
        catch (IOException)
        {
        }
    }
}

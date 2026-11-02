using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "Return to home = move to the default container, or to the default
// location when there is no default container."
public class ReturnToHomeTests
{
    [Fact]
    public async Task MovingItemToItsDefaultContainer_MakesCurrentEqualDefault()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var attic = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Attic"));
        var home = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Toolbox", "", null, null, garage.Id, garage.Id), []);

        var item = await db.Items.SaveOrUpdateItemAsync(
            new Item("Hammer", "", 1, 500, home.Id, garage.Id), []);

        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, null, attic.Id);
        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, home.Id, null);

        var reloaded = await db.Items.GetItemByIdAsync(item.Id);

        Assert.Equal(reloaded.DefaultContainerId, reloaded.CurrentContainerId);
        Assert.Equal(reloaded.DefaultStorageLocationId, reloaded.CurrentStorageLocationId);
        Assert.Equal(reloaded.DefaultPath, reloaded.CurrentPath);
    }

    [Fact]
    public async Task MovingFreeStandingItemToDefaultLocation_MakesCurrentEqualDefault()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var attic = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Attic"));

        var item = await db.Items.SaveOrUpdateItemAsync(new Item("Ladder", "", 1, 4000, null, garage.Id), []);

        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, null, attic.Id);
        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, null, garage.Id);

        var reloaded = await db.Items.GetItemByIdAsync(item.Id);

        Assert.Equal(reloaded.DefaultStorageLocationId, reloaded.CurrentStorageLocationId);
    }
}

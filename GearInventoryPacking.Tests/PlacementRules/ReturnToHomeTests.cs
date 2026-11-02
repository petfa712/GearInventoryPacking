using GearInventoryPacking.Core.Domain.Enums;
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
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var home = await db.GivenContainerAsync("Toolbox", garage.Id);

        var item = await db.GivenItemAsync("Hammer", garage.Id, home.Id);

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
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");

        var item = await db.GivenItemAsync("Ladder", garage.Id);

        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, null, attic.Id);
        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, null, garage.Id);

        var reloaded = await db.Items.GetItemByIdAsync(item.Id);

        Assert.Equal(reloaded.DefaultStorageLocationId, reloaded.CurrentStorageLocationId);
    }
}

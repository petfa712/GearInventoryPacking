using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "Anything inside a container has that container's location, for both
// current and default placement."
public class ContentLocationInheritanceTests
{
    [Fact]
    public async Task ItemInContainer_InheritsContainerLocation()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var container = await db.GivenContainerAsync("Toolbox", location.Id);

        var saved = await db.GivenItemAsync("Hammer", location.Id, container.Id);

        Assert.Equal(location.Id, saved.CurrentStorageLocationId);
        Assert.Equal(location.Id, saved.DefaultStorageLocationId);
    }

    [Fact]
    public async Task NestedContainer_InheritsParentContainerLocation()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var parent = await db.GivenContainerAsync("Shelf", location.Id);

        var child = await db.GivenContainerAsync("Drawer", location.Id, parent.Id);

        Assert.Equal(location.Id, child.CurrentStorageLocationId);
        Assert.Equal(location.Id, child.DefaultStorageLocationId);
    }

    [Fact]
    public async Task ItemMovedIntoAContainerWithNoLocation_HasNoLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var unplacedBox = await GivenContainerWithNoLocationAsync(db);
        var hammer = await db.GivenItemAsync("Hammer", garage.Id);

        await db.Movement.MoveContentAsync(hammer.Id, InventoryContentType.Item, unplacedBox.Id, garage.Id);

        var moved = await db.Items.GetItemByIdAsync(hammer.Id);
        Assert.Equal(unplacedBox.Id, moved.CurrentContainerId);
        Assert.Null(moved.CurrentStorageLocationId);
    }

    [Fact]
    public async Task ContainerMovedIntoAContainerWithNoLocation_HasNoLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var unplacedBox = await GivenContainerWithNoLocationAsync(db);
        var drawer = await db.GivenContainerAsync("Drawer", garage.Id);

        await db.Movement.MoveContentAsync(drawer.Id, InventoryContentType.Container, unplacedBox.Id, garage.Id);

        var moved = await db.Containers.GetStorageContainerByIdAsync(drawer.Id);
        Assert.Equal(unplacedBox.Id, moved.CurrentParentContainerId);
        Assert.Null(moved.CurrentStorageLocationId);
    }

    private static Task<StorageContainer> GivenContainerWithNoLocationAsync(SqliteTestDatabase db)
        => db.Containers.SaveOrUpdateContainerAsync(new StorageContainer("Unplaced box", "", null, null, null, null), []);
}

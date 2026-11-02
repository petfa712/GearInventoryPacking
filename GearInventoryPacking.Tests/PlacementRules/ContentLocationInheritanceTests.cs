using GearInventoryPacking.Core.Domain.Items;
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
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var container = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Toolbox", "", null, null, location.Id, location.Id), []);

        var saved = await db.Items.SaveOrUpdateItemAsync(
            new Item("Hammer", "", 1, 500, container.Id, location.Id), []);

        Assert.Equal(location.Id, saved.CurrentStorageLocationId);
        Assert.Equal(location.Id, saved.DefaultStorageLocationId);
    }

    [Fact]
    public async Task NestedContainer_InheritsParentContainerLocation()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var parent = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Shelf", "", null, null, location.Id, location.Id), []);

        var child = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Drawer", "", null, parent.Id, location.Id, location.Id), []);

        Assert.Equal(location.Id, child.CurrentStorageLocationId);
        Assert.Equal(location.Id, child.DefaultStorageLocationId);
    }
}

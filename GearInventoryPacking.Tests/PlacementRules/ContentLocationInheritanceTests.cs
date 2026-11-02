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
}

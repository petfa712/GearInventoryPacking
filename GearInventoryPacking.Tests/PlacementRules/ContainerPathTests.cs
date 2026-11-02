using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "A container's path is its parent's path plus its own id: /3/7/.
// A container without a parent has /7/."
public class ContainerPathTests
{
    [Fact]
    public async Task RootContainer_PathIsSlashOwnIdSlash()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));

        var saved = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Toolbox", "", null, null, location.Id, location.Id), []);

        Assert.Equal($"/{saved.Id}/", saved.CurrentPath);
        Assert.Equal($"/{saved.Id}/", saved.DefaultPath);
    }

    [Fact]
    public async Task NestedContainer_PathIsParentPathPlusOwnId()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var parent = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Shelf", "", null, null, location.Id, location.Id), []);

        var child = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Drawer", "", null, parent.Id, location.Id, location.Id), []);

        Assert.Equal($"{parent.CurrentPath}{child.Id}/", child.CurrentPath);
        Assert.Equal($"{parent.DefaultPath}{child.Id}/", child.DefaultPath);
    }
}

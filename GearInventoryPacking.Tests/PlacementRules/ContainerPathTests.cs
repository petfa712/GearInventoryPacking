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
        var location = await db.GivenLocationAsync("Garage");

        var saved = await db.GivenContainerAsync("Toolbox", location.Id);

        Assert.Equal($"/{saved.Id}/", saved.CurrentPath);
        Assert.Equal($"/{saved.Id}/", saved.DefaultPath);
    }

    [Fact]
    public async Task NestedContainer_PathIsParentPathPlusOwnId()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var parent = await db.GivenContainerAsync("Shelf", location.Id);

        var child = await db.GivenContainerAsync("Drawer", location.Id, parent.Id);

        Assert.Equal($"{parent.CurrentPath}{child.Id}/", child.CurrentPath);
        Assert.Equal($"{parent.DefaultPath}{child.Id}/", child.DefaultPath);
    }
}

using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "An item's path is its container's path and never contains the item's
// own id. An item without a container has an empty path."
public class ItemPathTests
{
    [Fact]
    public async Task ItemInContainer_PathEqualsContainerPath()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var container = await db.GivenContainerAsync("Toolbox", location.Id);

        var saved = await db.GivenItemAsync("Hammer", location.Id, container.Id);

        Assert.Equal(container.CurrentPath, saved.CurrentPath);
        Assert.Equal(container.DefaultPath, saved.DefaultPath);
        Assert.DoesNotContain($"{saved.Id}/", saved.CurrentPath.Replace(container.CurrentPath, string.Empty));
    }

    [Fact]
    public async Task FreeStandingItem_PathIsEmpty()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");

        var saved = await db.GivenItemAsync("Ladder", location.Id);

        Assert.Equal(string.Empty, saved.CurrentPath);
        Assert.Equal(string.Empty, saved.DefaultPath);
    }
}

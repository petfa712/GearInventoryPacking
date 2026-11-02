using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "Moving a container rewrites the current path and current location of
// everything beneath it." / "A container can't be moved into itself or into one of
// its descendants."
public class MoveContainerTests
{
    [Fact]
    public async Task MovingContainerWithChild_RewritesChildCurrentPathAndLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");

        var source = await db.GivenContainerAsync("Box", garage.Id);
        var destination = await db.GivenContainerAsync("Shelf", attic.Id);
        var child = await db.GivenContainerAsync("Pouch", garage.Id, source.Id);

        await db.Movement.MoveContentAsync(source.Id, InventoryContentType.Container, destination.Id, null);

        var reloadedSource = await db.Containers.GetStorageContainerByIdAsync(source.Id);
        var reloadedChild = await db.Containers.GetStorageContainerByIdAsync(child.Id);

        Assert.Equal($"{destination.CurrentPath}{source.Id}/", reloadedSource.CurrentPath);
        Assert.Equal(attic.Id, reloadedSource.CurrentStorageLocationId);
        Assert.Equal($"{reloadedSource.CurrentPath}{child.Id}/", reloadedChild.CurrentPath);
        Assert.Equal(attic.Id, reloadedChild.CurrentStorageLocationId);
    }

    [Fact]
    public async Task CannotMoveContainerIntoItself()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var container = await db.GivenContainerAsync("Box", garage.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.Movement.MoveContentAsync(container.Id, InventoryContentType.Container, container.Id, null));
    }

    [Fact]
    public async Task CannotMoveContainerIntoOwnDescendant()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var parent = await db.GivenContainerAsync("Box", garage.Id);
        var child = await db.GivenContainerAsync("Pouch", garage.Id, parent.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            db.Movement.MoveContentAsync(parent.Id, InventoryContentType.Container, child.Id, null));
    }
}

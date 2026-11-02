using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "Changing a container's home (parent or location) rewrites the default
// path and default location of everything that lives beneath it by default."
//
// Fixed (handoff issue #1): StorageContainerService.HasDefaultHomeChanged now compares
// DefaultStorageLocationId as well as DefaultParentContainerId, so a location-only
// change on a root container cascades to its contents' default location, matching the
// parent-change case this already worked for.
public class RootContainerLocationCascadeTests
{
    [Fact]
    public async Task ChangingRootContainerLocationOnly_CascadesToChildDefaultLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");

        var container = await db.GivenContainerAsync("Toolbox", garage.Id);
        var item = await db.GivenItemAsync("Hammer", garage.Id, container.Id);

        container.DefaultStorageLocationId = attic.Id;
        await db.Containers.SaveOrUpdateContainerAsync(container, []);

        var reloadedItem = await db.Items.GetItemByIdAsync(item.Id);

        Assert.Equal(attic.Id, reloadedItem.DefaultStorageLocationId);
    }
}

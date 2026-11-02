using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "Changing a container's home (parent or location) rewrites the default
// path and default location of everything that lives beneath it by default."
//
// KNOWN BUG - handoff issue #1, to be fixed in Milestone 2. This test pins what
// actually happens today (the cascade does NOT run when only the LOCATION changes on
// a root container, because StorageContainerService.HasDefaultParentChanged only
// compares DefaultParentContainerId, which is unchanged here). When the fix lands,
// this is the one assertion in this file expected to flip.
public class RootContainerLocationCascadeTests
{
    [Fact]
    public async Task ChangingRootContainerLocationOnly_DoesNotCascadeToChildDefaultLocation_BUG()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");

        var container = await db.GivenContainerAsync("Toolbox", garage.Id);
        var item = await db.GivenItemAsync("Hammer", garage.Id, container.Id);

        container.DefaultStorageLocationId = attic.Id;
        await db.Containers.SaveOrUpdateContainerAsync(container, []);

        var reloadedItem = await db.Items.GetItemByIdAsync(item.Id);

        Assert.Equal(garage.Id, reloadedItem.DefaultStorageLocationId); // BUG: should be attic.Id
    }
}

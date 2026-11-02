using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// Fixed (handoff issue #2): "Anything inside a container has that container's
// location" is now enforced by the services, not just by the UI pickers keeping
// themselves in sync. Each test here deliberately passes a location that
// contradicts the chosen container, to prove the service - not the caller - wins.
public class ServiceEnforcesContainerLocationTests
{
    [Fact]
    public async Task CreatingContainerInsideAnother_IgnoresWrongCallerSuppliedLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var parent = await db.GivenContainerAsync("Shelf", garage.Id);

        // The parent lives in the Garage; deliberately claim Attic instead.
        var wronglyLabelled = new StorageContainer("Drawer", "", null, parent.Id, attic.Id, attic.Id);
        var saved = await db.Containers.SaveOrUpdateContainerAsync(wronglyLabelled, []);

        Assert.Equal(garage.Id, saved.DefaultStorageLocationId);
        Assert.Equal(garage.Id, saved.CurrentStorageLocationId);
    }

    [Fact]
    public async Task EditingContainerLocation_WithoutChangingParent_IsCorrectedToParentsLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var parent = await db.GivenContainerAsync("Shelf", garage.Id);
        var child = await db.GivenContainerAsync("Drawer", garage.Id, parent.Id);

        child.DefaultStorageLocationId = attic.Id; // parent is still in the Garage
        var saved = await db.Containers.SaveOrUpdateContainerAsync(child, []);

        Assert.Equal(garage.Id, saved.DefaultStorageLocationId);
    }

    [Fact]
    public async Task CreatingItemInsideContainer_IgnoresWrongCallerSuppliedLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var container = await db.GivenContainerAsync("Toolbox", garage.Id);

        // The container lives in the Garage; deliberately claim Attic instead.
        var wronglyLabelled = new Item("Hammer", "", 1, 500, container.Id, attic.Id);
        var saved = await db.Items.SaveOrUpdateItemAsync(wronglyLabelled, []);

        Assert.Equal(garage.Id, saved.DefaultStorageLocationId);
        Assert.Equal(garage.Id, saved.CurrentStorageLocationId);
    }

    [Fact]
    public async Task EditingItemLocation_WithoutChangingContainer_IsCorrectedToContainersLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var container = await db.GivenContainerAsync("Toolbox", garage.Id);
        var item = await db.GivenItemAsync("Hammer", garage.Id, container.Id);

        item.DefaultStorageLocationId = attic.Id; // container is still in the Garage
        var saved = await db.Items.SaveOrUpdateItemAsync(item, []);

        Assert.Equal(garage.Id, saved.DefaultStorageLocationId);
    }
}

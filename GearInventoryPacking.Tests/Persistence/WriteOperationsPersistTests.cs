using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.Persistence;

// Milestone 3 moved every write off InventoryRepository's old per-call SaveChangesAsync
// onto one SaveChangesAsync per use-case (CLAUDE.md: "finish what UnitOfWork started").
// The only real risk in that kind of change is silent data loss - a write that looks right
// in memory but was never actually flushed. Every assertion here re-fetches through a brand
// new service call (a fresh DbContext via the factory), so it can only pass if the write
// actually reached the SQLite file.
public class WriteOperationsPersistTests
{
    [Fact]
    public async Task CreatingAnItemWithATag_SavesTheItemAndTheTag()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var newTag = new TagDTO { Id = 0, Name = "Camping", ColorHex = "#FF0000" };

        var item = await db.Items.SaveOrUpdateItemAsync(new Item("Tent", "", 1, 500, null, garage.Id), [newTag]);

        var savedItem = await db.Items.GetItemByIdAsync(item.Id);
        Assert.Equal("Tent", savedItem.Name);
        var allTags = await db.Items.GetAllTagsAsync();
        Assert.Contains(allTags, tag => tag.Name == "Camping");
    }

    [Fact]
    public async Task DeletingAnEmptyLocation_RemovesItFromTheDatabase()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");

        await db.Locations.DeleteLocationAsync(location.Id);

        await Assert.ThrowsAsync<StorageLocationNotFoundException>(
            () => db.Locations.GetStorageLocationByIdAsync(location.Id));
    }

    [Fact]
    public async Task DeletingAnEmptyContainer_RemovesItFromTheDatabase()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var container = await db.GivenContainerAsync("Toolbox", garage.Id);

        await db.Containers.DeleteContainerAsync(container.Id);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => db.Containers.GetStorageContainerByIdAsync(container.Id));
    }

    [Fact]
    public async Task DeletingAnItem_RemovesItFromTheDatabase()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var item = await db.GivenItemAsync("Hammer", garage.Id);

        await db.Items.DeleteItemAsync(item.Id);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => db.Items.GetItemByIdAsync(item.Id));
    }

    [Fact]
    public async Task DeletingALocationThatStillHasAContainer_ThrowsAndKeepsBoth()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        await db.GivenContainerAsync("Toolbox", garage.Id);

        await Assert.ThrowsAsync<CannotDeleteLocationException>(
            () => db.Locations.DeleteLocationAsync(garage.Id));

        var stillThere = await db.Locations.GetStorageLocationByIdAsync(garage.Id);
        Assert.Equal(garage.Id, stillThere.Id);
    }

    [Fact]
    public async Task DeletingAContainerThatStillHasAnItem_ThrowsAndKeepsBoth()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var container = await db.GivenContainerAsync("Toolbox", garage.Id);
        await db.GivenItemAsync("Hammer", garage.Id, container.Id);

        await Assert.ThrowsAsync<CannotDeleteContainerException>(
            () => db.Containers.DeleteContainerAsync(container.Id));

        var stillThere = await db.Containers.GetStorageContainerByIdAsync(container.Id);
        Assert.Equal(container.Id, stillThere.Id);
    }

    [Fact]
    public async Task SavingALocationWithADuplicateName_ThrowsAndDoesNotCreateIt()
    {
        await using var db = new SqliteTestDatabase();
        await db.GivenLocationAsync("Garage");

        await Assert.ThrowsAsync<DuplicateLocationNameException>(
            () => db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage")));

        var allLocations = await db.Locations.GetLocationListAsync();
        Assert.Single(allLocations);
    }

    [Fact]
    public async Task MovingASingleItem_PersistsItsNewContainerAndLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var targetContainer = await db.GivenContainerAsync("Box", attic.Id);
        var item = await db.GivenItemAsync("Hammer", garage.Id);

        await db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, targetContainer.Id, null);

        var moved = await db.Items.GetItemByIdAsync(item.Id);
        Assert.Equal(targetContainer.Id, moved.CurrentContainerId);
        Assert.Equal(attic.Id, moved.CurrentStorageLocationId);
    }
}

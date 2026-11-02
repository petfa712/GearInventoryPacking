using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// Handoff issue #3: moving into a container id that doesn't exist should be
// rejected cleanly. The bulk-move path validates up front
// (InventoryMovementService.ResolveTargetDestinationAsync throws KeyNotFoundException).
// The single-move path (MoveItemInternalAsync/MoveContainerInternalAsync) has no such
// check - it assigns the bogus id and only finds out when SaveChanges hits the
// database's own foreign-key constraint.
//
// Verified against the real SQLite provider: this does NOT "silently succeed" as the
// handoff description assumed - foreign keys are enforced, so it throws. But it's an
// ugly, generic System.Exception wrapping a raw SqliteException, not the clean
// KeyNotFoundException the bulk path gives you. Milestone 2 should make the single-move
// path validate up front too, for the same clean failure either way.
public class MoveValidationTests
{
    [Fact]
    public async Task BulkMove_IntoNonexistentContainer_ThrowsKeyNotFound()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var item = await db.Items.SaveOrUpdateItemAsync(new Item("Hammer", "", 1, 500, null, location.Id), []);

        var content = new List<StorageContentDTO> { new() { Id = item.Id, ContentType = InventoryContentType.Item } };

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            db.Movement.MoveContentInBulkAsync(content, targetParentId: 999_999, targetLocationId: null));
    }

    // KNOWN BUG - handoff issue #3, fixed in Milestone 2. Today this throws a generic
    // System.Exception from a foreign-key violation deep in InventoryRepository, not a
    // clean validation error like the bulk path above.
    [Fact]
    public async Task SingleMove_ItemIntoNonexistentContainer_ThrowsGenericExceptionFromFkViolation_BUG()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var item = await db.Items.SaveOrUpdateItemAsync(new Item("Hammer", "", 1, 500, null, location.Id), []);

        var ex = await Assert.ThrowsAsync<Exception>(() =>
            db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, targetParentId: 999_999, targetLocationId: null));

        Assert.IsType<Exception>(ex); // not a KeyNotFoundException - no up-front validation
    }

    // Same gap on the container side.
    [Fact]
    public async Task SingleMove_ContainerIntoNonexistentContainer_ThrowsGenericExceptionFromFkViolation_BUG()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.Locations.SaveOrUpdateLocationAsync(db.Locations.CreateLocation("Garage"));
        var container = await db.Containers.SaveOrUpdateContainerAsync(
            new StorageContainer("Box", "", null, null, location.Id, location.Id), []);

        var ex = await Assert.ThrowsAsync<Exception>(() =>
            db.Movement.MoveContentAsync(container.Id, InventoryContentType.Container, targetParentId: 999_999, targetLocationId: null));

        Assert.IsType<Exception>(ex);
    }
}

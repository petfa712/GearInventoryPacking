using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.PlacementRules;

// Handoff issue #3: moving into a container id that doesn't exist should be
// rejected cleanly. Both the bulk-move path (ResolveTargetDestinationAsync) and the
// single-move path (MoveItemInternalAsync/MoveContainerInternalAsync) now validate
// up front and throw KeyNotFoundException, instead of the single-move path letting a
// bogus id through to a raw foreign-key violation (confirmed in Milestone 0's pinning
// tests, before this fix).
public class MoveValidationTests
{
    [Fact]
    public async Task BulkMove_IntoNonexistentContainer_ThrowsKeyNotFound()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var item = await db.GivenItemAsync("Hammer", location.Id);

        var content = new List<StorageContentDTO> { new() { Id = item.Id, ContentType = InventoryContentType.Item } };

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            db.Movement.MoveContentInBulkAsync(content, targetParentId: 999_999, targetLocationId: null));
    }

    [Fact]
    public async Task SingleMove_ItemIntoNonexistentContainer_ThrowsKeyNotFound()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var item = await db.GivenItemAsync("Hammer", location.Id);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            db.Movement.MoveContentAsync(item.Id, InventoryContentType.Item, targetParentId: 999_999, targetLocationId: null));
    }

    [Fact]
    public async Task SingleMove_ContainerIntoNonexistentContainer_ThrowsKeyNotFound()
    {
        await using var db = new SqliteTestDatabase();
        var location = await db.GivenLocationAsync("Garage");
        var container = await db.GivenContainerAsync("Box", location.Id);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            db.Movement.MoveContentAsync(container.Id, InventoryContentType.Container, targetParentId: 999_999, targetLocationId: null));
    }
}

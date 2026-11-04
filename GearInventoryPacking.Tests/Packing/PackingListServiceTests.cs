using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.Packing;

// HANDOFF.md's packing-list design section: template snapshot semantics, the
// packing-only-bag-resolves-upward rule for step 3 (Pack), top-down container
// delete, and the Restrict FK that protects inventory while a list references it.
public class PackingListServiceTests
{
    [Fact]
    public async Task CreatingListFromTemplate_SnapshotsCurrentNameAndIsUnaffectedByLaterTemplateEdits()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var tent = await db.GivenItemAsync("Tent", garage.Id);

        var template = await db.Packing.CreatePackingListAsync("Camping template", PackingListStatus.Template);
        await db.Packing.ReplaceEntriesAsync(template.Id, [
            new PackingEntrySelectionDTO { DisplayName = tent.Name, Quantity = 1, InventoryItemId = tent.Id },
            new PackingEntrySelectionDTO { DisplayName = "Snacks", Quantity = 1, InventoryItemId = null }
        ]);

        // Renamed after the template was built - the new list should pick up this
        // current name, not whatever was captured when the entry was first selected.
        tent.Name = "4-Person Tent";
        await db.Items.SaveOrUpdateItemAsync(tent, []);

        var trip = await db.Packing.CreatePackingListFromTemplateAsync(template.Id, "July camping trip");

        var tripEntries = (await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries;
        Assert.Equal(2, tripEntries.Count);
        Assert.Contains(tripEntries, entry => entry.InventoryItemId == tent.Id && entry.DisplayName == "4-Person Tent");
        Assert.Contains(tripEntries, entry => entry.InventoryItemId == null && entry.DisplayName == "Snacks");

        // Later template edits don't affect lists already created from it.
        await db.Packing.ReplaceEntriesAsync(template.Id, []);

        var tripEntriesAfterTemplateEdit = (await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries;
        Assert.Equal(2, tripEntriesAfterTemplateEdit.Count);
    }

    [Fact]
    public async Task CreatingListFromTemplate_CopiesContainerHierarchyUnderNewIds()
    {
        await using var db = new SqliteTestDatabase();
        var template = await db.Packing.CreatePackingListAsync("Template", PackingListStatus.Template);

        var backpack = await db.Packing.AddPackingContainerAsync(template.Id, "Backpack", null, null);
        var pouch = await db.Packing.AddPackingContainerAsync(template.Id, "Pouch", backpack.Id, null);

        var trip = await db.Packing.CreatePackingListFromTemplateAsync(template.Id, "Trip");

        var tripContainers = (await db.Packing.GetPackingListByIdAsync(trip.Id)).Containers;
        Assert.Equal(2, tripContainers.Count);

        var newBackpack = Assert.Single(tripContainers, container => container.DisplayName == "Backpack");
        var newPouch = Assert.Single(tripContainers, container => container.DisplayName == "Pouch");
        Assert.NotEqual(backpack.Id, newBackpack.Id);
        Assert.Equal(newBackpack.Id, newPouch.ParentPackingContainerId);
        Assert.Equal($"/{newBackpack.Id}/{newPouch.Id}/", newPouch.Path);
    }

    [Fact]
    public async Task PackingIntoAPackingOnlyBag_ResolvesUpToNearestInventoryLinkedAncestor()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var attic = await db.GivenLocationAsync("Attic");
        var realBag = await db.GivenContainerAsync("Duffel bag", attic.Id);
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [
            new PackingEntrySelectionDTO { DisplayName = torch.Name, Quantity = 1, InventoryItemId = torch.Id }
        ]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);

        var linkedBag = await db.Packing.AddPackingContainerAsync(list.Id, "Linked bag", null, realBag.Id);
        var packingOnlyPouch = await db.Packing.AddPackingContainerAsync(list.Id, "Packing-only pouch", linkedBag.Id, null);

        await db.Packing.PackEntryIntoContainerAsync(entry.Id, packingOnlyPouch.Id);

        var reloadedTorch = await db.Items.GetItemByIdAsync(torch.Id);
        Assert.Equal(realBag.Id, reloadedTorch.CurrentContainerId);
        Assert.Equal(attic.Id, reloadedTorch.CurrentStorageLocationId);
    }

    [Fact]
    public async Task PackingIntoABagWithNoInventoryLinkedAncestor_LeavesTheItemWhereItIs()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [
            new PackingEntrySelectionDTO { DisplayName = torch.Name, Quantity = 1, InventoryItemId = torch.Id }
        ]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);

        var packingOnlyBag = await db.Packing.AddPackingContainerAsync(list.Id, "Packing-only bag", null, null);

        await db.Packing.PackEntryIntoContainerAsync(entry.Id, packingOnlyBag.Id);

        var reloadedTorch = await db.Items.GetItemByIdAsync(torch.Id);
        Assert.Null(reloadedTorch.CurrentContainerId);
        Assert.Equal(garage.Id, reloadedTorch.CurrentStorageLocationId);
    }

    [Fact]
    public async Task AdvancingStatus_UpdatesTheListStatus()
    {
        await using var db = new SqliteTestDatabase();
        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);

        await db.Packing.AdvanceStatusAsync(list.Id, PackingListStatus.Packing);

        var reloaded = await db.Packing.GetPackingListByIdAsync(list.Id);
        Assert.Equal(PackingListStatus.Packing, reloaded.Status);
    }

    [Fact]
    public async Task PackingAnEntryIntoAContainerFromADifferentList_Throws()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var listA = await db.Packing.CreatePackingListAsync("List A", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(listA.Id, [
            new PackingEntrySelectionDTO { DisplayName = torch.Name, Quantity = 1, InventoryItemId = torch.Id }
        ]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(listA.Id)).Entries);

        var listB = await db.Packing.CreatePackingListAsync("List B", PackingListStatus.Draft);
        var containerInListB = await db.Packing.AddPackingContainerAsync(listB.Id, "Bag", null, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Packing.PackEntryIntoContainerAsync(entry.Id, containerInListB.Id));
    }

    [Fact]
    public async Task AddingAPackingContainerUnderAParentFromADifferentList_Throws()
    {
        await using var db = new SqliteTestDatabase();
        var listA = await db.Packing.CreatePackingListAsync("List A", PackingListStatus.Draft);
        var parentInListA = await db.Packing.AddPackingContainerAsync(listA.Id, "Bag", null, null);

        var listB = await db.Packing.CreatePackingListAsync("List B", PackingListStatus.Draft);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Packing.AddPackingContainerAsync(listB.Id, "Pouch", parentInListA.Id, null));
    }

    [Fact]
    public async Task RemovingAPackingContainerWithChildren_DeletesTheWholeSubtreeButLeavesTheRestOfTheList()
    {
        await using var db = new SqliteTestDatabase();
        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);

        var backpack = await db.Packing.AddPackingContainerAsync(list.Id, "Backpack", null, null);
        await db.Packing.AddPackingContainerAsync(list.Id, "Pouch", backpack.Id, null);
        var sideBag = await db.Packing.AddPackingContainerAsync(list.Id, "Side bag", null, null);

        await db.Packing.RemovePackingContainerAsync(backpack.Id);

        var remainingContainers = (await db.Packing.GetPackingListByIdAsync(list.Id)).Containers;
        Assert.Equal([sideBag.Id], remainingContainers.Select(container => container.Id));
    }

    [Fact]
    public async Task RemovingABag_PutsEverythingPackedInsideItBackToBePacked()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [ItemSelection(torch), PackingOnlySelection("Snacks")]);
        var entries = (await db.Packing.GetPackingListByIdAsync(list.Id)).Entries;

        var backpack = await db.Packing.AddPackingContainerAsync(list.Id, "Backpack", null, null);
        var pouch = await db.Packing.AddPackingContainerAsync(list.Id, "Pouch", backpack.Id, null);
        await db.Packing.PackEntryIntoContainerAsync(entries.Single(entry => entry.InventoryItemId == torch.Id).Id, backpack.Id);
        await db.Packing.PackEntryIntoContainerAsync(entries.Single(entry => entry.InventoryItemId == null).Id, pouch.Id);

        await db.Packing.RemovePackingContainerAsync(backpack.Id);

        var entriesAfterRemoval = (await db.Packing.GetPackingListByIdAsync(list.Id)).Entries;
        Assert.Equal(2, entriesAfterRemoval.Count);
        Assert.All(entriesAfterRemoval, entry =>
        {
            Assert.Null(entry.PackingContainerId);
            Assert.Equal(PackingEntryStatus.Pending, entry.Status);
        });
    }

    [Fact]
    public async Task RemovingABagLinkedToARealContainer_TakesItsItemsBackOutToThePackingSpot()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var hallway = await db.GivenLocationAsync("Hallway");
        var attic = await db.GivenLocationAsync("Attic");
        var duffel = await db.GivenContainerAsync("Duffel bag", attic.Id);
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [ItemSelection(torch)]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);
        await db.Packing.BeginGatheringAsync(list.Id, hallway.Id);
        await db.Packing.MarkEntryGatheredAsync(entry.Id);
        var bag = await db.Packing.AddPackingContainerAsync(list.Id, "Duffel", null, duffel.Id);
        await db.Packing.PackEntryIntoContainerAsync(entry.Id, bag.Id);

        await db.Packing.RemovePackingContainerAsync(bag.Id);

        var unpackedTorch = await db.Items.GetItemByIdAsync(torch.Id);
        Assert.Null(unpackedTorch.CurrentContainerId);
        Assert.Equal(hallway.Id, unpackedTorch.CurrentStorageLocationId);
        var unpackedEntry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);
        Assert.Null(unpackedEntry.PackingContainerId);
        Assert.Equal(PackingEntryStatus.Gathered, unpackedEntry.Status);
    }

    [Fact]
    public async Task DeletingAnItemUsedByAPackingList_KeepsTheEntryByNameOnly()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [ItemSelection(torch)]);

        await db.Items.DeleteItemAsync(torch.Id);

        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);
        Assert.Null(entry.InventoryItemId);
        Assert.Equal("Torch", entry.DisplayName);
    }

    [Fact]
    public async Task DeletingAStorageContainerLinkedToABag_KeepsTheBagUnlinked()
    {
        await using var db = new SqliteTestDatabase();
        var attic = await db.GivenLocationAsync("Attic");
        var duffel = await db.GivenContainerAsync("Duffel bag", attic.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.AddPackingContainerAsync(list.Id, "Duffel", null, duffel.Id);

        await db.Containers.DeleteContainerAsync(duffel.Id);

        var bag = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Containers);
        Assert.Null(bag.StorageContainerId);
        Assert.Equal("Duffel", bag.DisplayName);
    }

    [Fact]
    public async Task DeletingTheLocationUsedAsPackingSpot_ClearsThePackingSpot()
    {
        await using var db = new SqliteTestDatabase();
        var hallway = await db.GivenLocationAsync("Hallway");

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.BeginGatheringAsync(list.Id, hallway.Id);

        await db.Locations.DeleteLocationAsync(hallway.Id);

        Assert.Null((await db.Packing.GetPackingListByIdAsync(list.Id)).PackingSpotLocationId);
    }

    [Fact]
    public async Task GatheringAnEntry_MovesTheItemToThePackingSpotLocation()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var hallway = await db.GivenLocationAsync("Hallway");
        var box = await db.GivenContainerAsync("Box", garage.Id);
        var torch = await db.GivenItemAsync("Torch", garage.Id, box.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [
            new PackingEntrySelectionDTO { DisplayName = torch.Name, Quantity = 1, InventoryItemId = torch.Id }
        ]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);

        await db.Packing.BeginGatheringAsync(list.Id, hallway.Id);
        await db.Packing.MarkEntryGatheredAsync(entry.Id);

        var reloadedTorch = await db.Items.GetItemByIdAsync(torch.Id);
        Assert.Null(reloadedTorch.CurrentContainerId);
        Assert.Equal(hallway.Id, reloadedTorch.CurrentStorageLocationId);
    }

    [Fact]
    public async Task ResavingTheSelection_KeepsProgressOnEntriesThatStaySelected()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var hallway = await db.GivenLocationAsync("Hallway");
        var torch = await db.GivenItemAsync("Torch", garage.Id);
        var stove = await db.GivenItemAsync("Stove", garage.Id);
        var tent = await db.GivenItemAsync("Tent", garage.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [ItemSelection(torch), ItemSelection(stove), PackingOnlySelection("Snacks")]);
        var torchEntry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries, entry => entry.InventoryItemId == torch.Id);
        await db.Packing.BeginGatheringAsync(list.Id, hallway.Id);
        await db.Packing.MarkEntryGatheredAsync(torchEntry.Id);

        await db.Packing.ReplaceEntriesAsync(list.Id, [ItemSelection(torch), PackingOnlySelection("Snacks"), ItemSelection(tent)]);

        var entries = (await db.Packing.GetPackingListByIdAsync(list.Id)).Entries;
        Assert.Equal(3, entries.Count);
        var keptTorchEntry = Assert.Single(entries, entry => entry.InventoryItemId == torch.Id);
        Assert.Equal(torchEntry.Id, keptTorchEntry.Id);
        Assert.Equal(PackingEntryStatus.Gathered, keptTorchEntry.Status);
        Assert.Single(entries, entry => entry.InventoryItemId == null && entry.DisplayName == "Snacks");
        Assert.Equal(PackingEntryStatus.Pending, Assert.Single(entries, entry => entry.InventoryItemId == tent.Id).Status);
        Assert.DoesNotContain(entries, entry => entry.InventoryItemId == stove.Id);
    }

    [Fact]
    public async Task ReturningAnEntry_MovesTheItemBackToItsDefaultHome()
    {
        await using var db = new SqliteTestDatabase();
        var garage = await db.GivenLocationAsync("Garage");
        var hallway = await db.GivenLocationAsync("Hallway");
        var box = await db.GivenContainerAsync("Box", garage.Id);
        var torch = await db.GivenItemAsync("Torch", garage.Id, box.Id);

        await db.Movement.MoveContentAsync(torch.Id, InventoryContentType.Item, null, hallway.Id);

        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [
            new PackingEntrySelectionDTO { DisplayName = torch.Name, Quantity = 1, InventoryItemId = torch.Id }
        ]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);

        await db.Packing.MarkEntryReturnedAsync(entry.Id);

        var reloadedTorch = await db.Items.GetItemByIdAsync(torch.Id);
        Assert.Equal(box.Id, reloadedTorch.CurrentContainerId);
        Assert.Equal(garage.Id, reloadedTorch.CurrentStorageLocationId);
    }

    private static PackingEntrySelectionDTO ItemSelection(Item item)
        => new() { DisplayName = item.Name, Quantity = 1, InventoryItemId = item.Id };

    private static PackingEntrySelectionDTO PackingOnlySelection(string displayName)
        => new() { DisplayName = displayName, Quantity = 1, InventoryItemId = null };
}

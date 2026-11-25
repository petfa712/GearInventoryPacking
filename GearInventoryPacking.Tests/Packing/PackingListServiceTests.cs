using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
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
    public async Task PackingIntoATickedPackingOnlyBag_ResolvesUpToNearestInventoryLinkedAncestor()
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

        await PackAsync(db, entry.Id, packingOnlyPouch.Id);
        Assert.Null((await db.Items.GetItemByIdAsync(torch.Id)).CurrentContainerId);

        await db.Packing.SetContainerPackedAsync(packingOnlyPouch.Id, true);

        var reloadedTorch = await db.Items.GetItemByIdAsync(torch.Id);
        Assert.Equal(realBag.Id, reloadedTorch.CurrentContainerId);
        Assert.Equal(attic.Id, reloadedTorch.CurrentStorageLocationId);
    }

    [Fact]
    public async Task TickingALinkedBagInsideAnotherBag_PutsItsContainerInTheOuterOne_AndReturningItTakesItHome()
    {
        await using var db = new SqliteTestDatabase();
        var (trip, _, duffel, hallway) = await GivenAGatheredTorchAndADuffelBagAsync(db);
        var loft = await db.GivenLocationAsync("Loft");
        var washBag = await db.GivenContainerAsync("Wash bag", loft.Id);
        var duffelBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Duffel", null, duffel.Id);
        var washBagBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Wash bag", duffelBag.Id, washBag.Id);

        Assert.Null((await db.Containers.GetStorageContainerByIdAsync(washBag.Id)).CurrentParentContainerId);

        await db.Packing.SetContainerPackedAsync(washBagBag.Id, true);
        Assert.Equal(duffel.Id, (await db.Containers.GetStorageContainerByIdAsync(washBag.Id)).CurrentParentContainerId);

        await db.Packing.SetContainerPackedAsync(washBagBag.Id, false);
        var unpackedWashBag = await db.Containers.GetStorageContainerByIdAsync(washBag.Id);
        Assert.Null(unpackedWashBag.CurrentParentContainerId);
        Assert.Equal(hallway.Id, unpackedWashBag.CurrentStorageLocationId);

        await db.Packing.SetContainerPackedAsync(washBagBag.Id, true);
        await db.Packing.MarkContainerReturnedAsync(washBagBag.Id);
        var returnedWashBag = await db.Containers.GetStorageContainerByIdAsync(washBag.Id);
        Assert.Null(returnedWashBag.CurrentParentContainerId);
        Assert.Equal(loft.Id, returnedWashBag.CurrentStorageLocationId);
        Assert.Equal(PackingEntryStatus.Returned, (await db.Packing.GetPackingListByIdAsync(trip.Id)).Containers.Single(bag => bag.Id == washBagBag.Id).Status);
    }

    [Fact]
    public async Task RemovingATickedLinkedBag_TakesItsContainerBackOutToThePackingSpot()
    {
        await using var db = new SqliteTestDatabase();
        var (trip, _, duffel, hallway) = await GivenAGatheredTorchAndADuffelBagAsync(db);
        var washBag = await db.GivenContainerAsync("Wash bag", (await db.GivenLocationAsync("Loft")).Id);
        var duffelBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Duffel", null, duffel.Id);
        var washBagBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Wash bag", duffelBag.Id, washBag.Id);
        await db.Packing.SetContainerPackedAsync(washBagBag.Id, true);

        await db.Packing.RemovePackingContainerAsync(duffelBag.Id);

        var removedWashBag = await db.Containers.GetStorageContainerByIdAsync(washBag.Id);
        Assert.Null(removedWashBag.CurrentParentContainerId);
        Assert.Equal(hallway.Id, removedWashBag.CurrentStorageLocationId);
    }

    [Fact]
    public async Task TickingABagThatIsNotInsideAnotherBag_Throws()
    {
        await using var db = new SqliteTestDatabase();
        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        var backpack = await db.Packing.AddPackingContainerAsync(list.Id, "Backpack", null, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Packing.SetContainerPackedAsync(backpack.Id, true));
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

        await PackAsync(db, entry.Id, packingOnlyBag.Id);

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
    public async Task PlacingAnEntryInAContainerFromADifferentList_Throws()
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

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Packing.PlaceEntryInContainerAsync(entry.Id, containerInListB.Id));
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
        await PackAsync(db, entries.Single(entry => entry.InventoryItemId == torch.Id).Id, backpack.Id);
        await PackAsync(db, entries.Single(entry => entry.InventoryItemId == null).Id, pouch.Id);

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
        await PackAsync(db, entry.Id, bag.Id);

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

    [Fact]
    public async Task PlacingAnEntryInABag_LeavesTheItemWhereItIsUntilItIsTicked()
    {
        await using var db = new SqliteTestDatabase();
        var (trip, entry, duffel, hallway) = await GivenAGatheredTorchAndADuffelBagAsync(db);
        var bag = await db.Packing.AddPackingContainerAsync(trip.Id, "Duffel", null, duffel.Id);

        await db.Packing.PlaceEntryInContainerAsync(entry.Id, bag.Id);

        var plannedEntry = Assert.Single((await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries);
        Assert.Equal(bag.Id, plannedEntry.PackingContainerId);
        Assert.Equal(PackingEntryStatus.Gathered, plannedEntry.Status);
        Assert.Equal(hallway.Id, (await db.Items.GetItemByIdAsync(entry.InventoryItemId!.Value)).CurrentStorageLocationId);

        await db.Packing.SetEntryPackedAsync(entry.Id, true);

        var packedTorch = await db.Items.GetItemByIdAsync(entry.InventoryItemId!.Value);
        Assert.Equal(duffel.Id, packedTorch.CurrentContainerId);
        Assert.Equal(PackingEntryStatus.Packed, Assert.Single((await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries).Status);
    }

    [Fact]
    public async Task UntickingAPackedEntry_TakesTheItemBackOutToThePackingSpotButKeepsItsBag()
    {
        await using var db = new SqliteTestDatabase();
        var (trip, entry, duffel, hallway) = await GivenAGatheredTorchAndADuffelBagAsync(db);
        var bag = await db.Packing.AddPackingContainerAsync(trip.Id, "Duffel", null, duffel.Id);
        await PackAsync(db, entry.Id, bag.Id);

        await db.Packing.SetEntryPackedAsync(entry.Id, false);

        var unpackedTorch = await db.Items.GetItemByIdAsync(entry.InventoryItemId!.Value);
        Assert.Null(unpackedTorch.CurrentContainerId);
        Assert.Equal(hallway.Id, unpackedTorch.CurrentStorageLocationId);
        var unpackedEntry = Assert.Single((await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries);
        Assert.Equal(bag.Id, unpackedEntry.PackingContainerId);
        Assert.Equal(PackingEntryStatus.Gathered, unpackedEntry.Status);
    }

    [Fact]
    public async Task PlacingAPackedEntryInAnotherBag_TakesTheItemAlong()
    {
        await using var db = new SqliteTestDatabase();
        var (trip, entry, duffel, _) = await GivenAGatheredTorchAndADuffelBagAsync(db);
        var backpack = await db.GivenContainerAsync("Backpack", (await db.GivenLocationAsync("Loft")).Id);
        var duffelBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Duffel", null, duffel.Id);
        var backpackBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Backpack", null, backpack.Id);
        await PackAsync(db, entry.Id, duffelBag.Id);

        await db.Packing.PlaceEntryInContainerAsync(entry.Id, backpackBag.Id);

        Assert.Equal(backpack.Id, (await db.Items.GetItemByIdAsync(entry.InventoryItemId!.Value)).CurrentContainerId);
        Assert.Equal(PackingEntryStatus.Packed, Assert.Single((await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries).Status);
    }

    [Fact]
    public async Task MovingABagIntoAnotherBag_RewritesItsPaths_AndItsPackedItemsFollowOnceItIsTicked()
    {
        await using var db = new SqliteTestDatabase();
        var (trip, entry, duffel, hallway) = await GivenAGatheredTorchAndADuffelBagAsync(db);
        var backpack = await db.GivenContainerAsync("Backpack", (await db.GivenLocationAsync("Loft")).Id);
        var duffelBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Duffel", null, duffel.Id);
        var backpackBag = await db.Packing.AddPackingContainerAsync(trip.Id, "Backpack", null, backpack.Id);
        var pouch = await db.Packing.AddPackingContainerAsync(trip.Id, "Pouch", duffelBag.Id, null);
        var innerPouch = await db.Packing.AddPackingContainerAsync(trip.Id, "Inner pouch", pouch.Id, null);
        await PackAsync(db, entry.Id, innerPouch.Id);
        await db.Packing.SetContainerPackedAsync(innerPouch.Id, true);
        await db.Packing.SetContainerPackedAsync(pouch.Id, true);
        var itemId = entry.InventoryItemId!.Value;
        Assert.Equal(duffel.Id, (await db.Items.GetItemByIdAsync(itemId)).CurrentContainerId);

        await db.Packing.MovePackingContainerAsync(pouch.Id, backpackBag.Id);

        var bags = (await db.Packing.GetPackingListByIdAsync(trip.Id)).Containers.ToDictionary(bag => bag.Id);
        Assert.Equal(backpackBag.Id, bags[pouch.Id].ParentPackingContainerId);
        Assert.Equal($"/{backpackBag.Id}/{pouch.Id}/", bags[pouch.Id].Path);
        Assert.Equal($"/{backpackBag.Id}/{pouch.Id}/{innerPouch.Id}/", bags[innerPouch.Id].Path);
        Assert.Equal(PackingEntryStatus.Pending, bags[pouch.Id].Status);
        Assert.Equal(PackingEntryStatus.Packed, bags[innerPouch.Id].Status);
        Assert.Equal(hallway.Id, (await db.Items.GetItemByIdAsync(itemId)).CurrentStorageLocationId);
        Assert.Null((await db.Items.GetItemByIdAsync(itemId)).CurrentContainerId);

        await db.Packing.SetContainerPackedAsync(pouch.Id, true);

        Assert.Equal(backpack.Id, (await db.Items.GetItemByIdAsync(itemId)).CurrentContainerId);
    }

    [Fact]
    public async Task MovingABagIntoABagInsideIt_Throws()
    {
        await using var db = new SqliteTestDatabase();
        var trip = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        var backpack = await db.Packing.AddPackingContainerAsync(trip.Id, "Backpack", null, null);
        var pouch = await db.Packing.AddPackingContainerAsync(trip.Id, "Pouch", backpack.Id, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Packing.MovePackingContainerAsync(backpack.Id, pouch.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.Packing.MovePackingContainerAsync(backpack.Id, backpack.Id));
    }

    private static async Task<(PackingList Trip, PackingListEntry Entry, StorageContainer Duffel, StorageLocation Hallway)> GivenAGatheredTorchAndADuffelBagAsync(SqliteTestDatabase db)
    {
        var garage = await db.GivenLocationAsync("Garage");
        var hallway = await db.GivenLocationAsync("Hallway");
        var attic = await db.GivenLocationAsync("Attic");
        var duffel = await db.GivenContainerAsync("Duffel bag", attic.Id);
        var torch = await db.GivenItemAsync("Torch", garage.Id);

        var trip = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(trip.Id, [ItemSelection(torch)]);
        var entry = Assert.Single((await db.Packing.GetPackingListByIdAsync(trip.Id)).Entries);
        await db.Packing.BeginGatheringAsync(trip.Id, hallway.Id);
        await db.Packing.MarkEntryGatheredAsync(entry.Id);

        return (trip, entry, duffel, hallway);
    }

    private static async Task PackAsync(SqliteTestDatabase db, int entryId, int bagId)
    {
        await db.Packing.PlaceEntryInContainerAsync(entryId, bagId);
        await db.Packing.SetEntryPackedAsync(entryId, true);
    }

    [Fact]
    public async Task ResavingTheSelection_KeepsAPackedPackingOnlyEntryButTakesItsNewAmount()
    {
        await using var db = new SqliteTestDatabase();
        var list = await db.Packing.CreatePackingListAsync("Trip", PackingListStatus.Draft);
        await db.Packing.ReplaceEntriesAsync(list.Id, [PackingOnlySelection("Snacks", 2)]);
        var snacks = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);
        await db.Packing.SetEntryPackedAsync(snacks.Id, true);

        await db.Packing.ReplaceEntriesAsync(list.Id, [PackingOnlySelection("Snacks", 5)]);

        var resavedSnacks = Assert.Single((await db.Packing.GetPackingListByIdAsync(list.Id)).Entries);
        Assert.Equal(snacks.Id, resavedSnacks.Id);
        Assert.Equal(5, resavedSnacks.Quantity);
        Assert.Equal(PackingEntryStatus.Packed, resavedSnacks.Status);
    }

    private static PackingEntrySelectionDTO ItemSelection(Item item)
        => new() { DisplayName = item.Name, Quantity = 1, InventoryItemId = item.Id };

    private static PackingEntrySelectionDTO PackingOnlySelection(string displayName, int quantity = 1)
        => new() { DisplayName = displayName, Quantity = quantity, InventoryItemId = null };
}

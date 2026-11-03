using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Tests.Fixtures;

namespace GearInventoryPacking.Tests.Packing;

// HANDOFF.md: "container -> child containers restrict (delete top-down in the service)."
// Deleting an entire PackingList must still remove every nested PackingContainer despite
// that self-referencing Restrict FK - SQLite's own ON DELETE CASCADE from PackingLists
// can't sweep a nested hierarchy safely on its own.
public class PackingListRepositoryTests
{
    [Fact]
    public async Task DeletingPackingList_RemovesNestedContainerHierarchy()
    {
        await using var db = new SqliteTestDatabase();

        int listId;
        await using (var seedUnitOfWork = db.UnitOfWorkFactory.Create())
        {
            var list = await seedUnitOfWork.PackingRepository.AddPackingListAsync(
                new PackingList("Weekend trip", PackingListStatus.Draft));
            await seedUnitOfWork.SaveChangesAsync();

            var parentBag = await seedUnitOfWork.PackingRepository.AddContainerAsync(
                new PackingContainer(list.Id, "Backpack", null, null));
            await seedUnitOfWork.SaveChangesAsync();

            await seedUnitOfWork.PackingRepository.AddContainerAsync(
                new PackingContainer(list.Id, "Toiletry pouch", parentBag.Id, null));
            await seedUnitOfWork.SaveChangesAsync();

            listId = list.Id;
        }

        // A fresh unit of work, like a real request would use - the delete must not
        // depend on the containers already being tracked from an earlier Add.
        await using var deleteUnitOfWork = db.UnitOfWorkFactory.Create();
        await deleteUnitOfWork.PackingRepository.DeletePackingListAsync(listId);
        await deleteUnitOfWork.SaveChangesAsync();

        await using var verifyUnitOfWork = db.UnitOfWorkFactory.Create();
        var remainingContainers = await verifyUnitOfWork.PackingRepository.GetContainersByPackingListIdAsync(listId);
        Assert.Empty(remainingContainers);
    }
}

using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.Tests.PlacementRules;

// CLAUDE.md: "Misplaced = current container differs from default container; or,
// with no containers involved, current location differs from default location."
// Pure unit tests against StorageContentDTO.IsMisplaced - no database needed.
public class MisplacedDtoTests
{
    [Fact]
    public void DifferentContainers_IsMisplaced()
    {
        var dto = new StorageContentDTO { DefaultContainerId = 1, CurrentContainerId = 2 };
        Assert.True(dto.IsMisplaced);
    }

    [Fact]
    public void SameContainer_IsNotMisplaced()
    {
        var dto = new StorageContentDTO { DefaultContainerId = 1, CurrentContainerId = 1 };
        Assert.False(dto.IsMisplaced);
    }

    [Fact]
    public void NoContainersInvolved_DifferentLocations_IsMisplaced()
    {
        var dto = new StorageContentDTO { DefaultContainerId = null, CurrentContainerId = null, DefaultLocationId = 1, CurrentLocationId = 2 };
        Assert.True(dto.IsMisplaced);
    }

    [Fact]
    public void NoContainersInvolved_SameLocation_IsNotMisplaced()
    {
        var dto = new StorageContentDTO { DefaultContainerId = null, CurrentContainerId = null, DefaultLocationId = 1, CurrentLocationId = 1 };
        Assert.False(dto.IsMisplaced);
    }

    [Fact]
    public void OnlyOneSideHasAContainer_IsMisplaced()
    {
        var dto = new StorageContentDTO { DefaultContainerId = null, CurrentContainerId = 5 };
        Assert.True(dto.IsMisplaced);
    }
}

using GearInventoryPacking.Core.Helpers;

namespace GearInventoryPacking.Tests.Helpers;

public class MaterializedPathTests
{
    [Theory]
    [InlineData("/7/", 0)]
    [InlineData("/3/7/", 1)]
    [InlineData("/3/7/12/", 2)]
    public void DepthOf_CountsTheContainersAboveIt(string containerPath, int expectedDepth)
        => Assert.Equal(expectedDepth, MaterializedPath.DepthOf(containerPath));

    [Fact]
    public void TreeOrder_PutsEveryContainerDirectlyAfterItsParent_WithSiblingsInIdOrder()
    {
        string[] containerPaths = ["/10/", "/2/5/", "/20/", "/2/", "/10/3/"];

        var orderedPaths = containerPaths.Order(MaterializedPath.TreeOrder);

        Assert.Equal(["/2/", "/2/5/", "/10/", "/10/3/", "/20/"], orderedPaths);
    }
}

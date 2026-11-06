using GearInventoryPacking.Core.Helpers;

namespace GearInventoryPacking.Tests.Helpers;

public class NaturalStringComparerTests
{
    [Fact]
    public void SortsÅÄÖAsLettersOfTheirOwnAfterZ_WhateverTheirCase()
    {
        string[] names = ["öl", "Ägg", "zebra", "Åra", "Apa", "ål", "ost"];

        var sortedNames = names.Order(new NaturalStringComparer());

        Assert.Equal(["Apa", "ost", "zebra", "ål", "Åra", "Ägg", "öl"], sortedNames);
    }

    [Fact]
    public void SortsNumbersByValue()
    {
        string[] names = ["Box 10", "Box 2", "Box 1"];

        var sortedNames = names.Order(new NaturalStringComparer());

        Assert.Equal(["Box 1", "Box 2", "Box 10"], sortedNames);
    }
}

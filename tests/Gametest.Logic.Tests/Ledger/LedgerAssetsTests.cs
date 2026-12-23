using Gametest.Logic.Ledger;

namespace Gametest.Logic.Tests.Ledger;

public class LedgerAssetsTests
{
    [Fact]
    public void OreIsValidAndNotAThing()
    {
        Assert.Equal("ore", LedgerAssets.Ore);
        Assert.True(LedgerAssets.IsValid("ore"));
        Assert.False(LedgerAssets.IsThing("ore"));
        Assert.False(LedgerAssets.IsValid("Ore"));
        Assert.False(LedgerAssets.IsValid("ore-1"));
    }

    [Fact]
    public void CellsAndCratesAreAsBefore()
    {
        Assert.True(LedgerAssets.IsValid("cells"));
        Assert.True(LedgerAssets.IsValid("crate-1"));
        Assert.True(LedgerAssets.IsThing("crate-1"));
        Assert.False(LedgerAssets.IsThing("cells"));
        Assert.False(LedgerAssets.IsValid("crate-0"));
        Assert.False(LedgerAssets.IsValid(null));
    }
}

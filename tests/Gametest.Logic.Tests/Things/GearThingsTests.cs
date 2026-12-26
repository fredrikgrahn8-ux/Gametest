using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class GearThingsTests
{
    [Fact]
    public void TheTestToolMeasures()
    {
        var m = CrateMeasures.Of(GearThings.TestTool);
        Assert.Equal(new CrateMeasures(400, 200, 150, 5_001, 12_000, 800), m);
    }

    [Fact]
    public void TheToolWeighsFiveKilogramsAndTheTorchSix()
    {
        Assert.Equal(5_001, CrateMeasures.Of(GearThings.TestTool).WeightG);
        Assert.Equal(5_999, CrateMeasures.Of(GearThings.CuttingTorch).WeightG);
        Assert.Equal((12_000, 15_000), (CrateMeasures.Of(GearThings.TestTool).VolumeMl, CrateMeasures.Of(GearThings.CuttingTorch).VolumeMl));
    }

    [Fact]
    public void TheTestSuitMeasures()
    {
        var m = CrateMeasures.Of(GearThings.TestSuit);
        Assert.Equal(new CrateMeasures(500, 300, 300, 8342, 45_000, 1500), m);
    }

    [Fact]
    public void TheSuitFitsBesideTheToolInTheBackpack()
    {
        var tool = Packed.Of(GearThings.TestTool);
        var suit = Packed.Of(GearThings.TestSuit);
        Assert.Equal(BackpackFit.Fits, Backpack.Fits([tool], suit));
    }

    [Fact]
    public void TheRecipesDifferFromTheOthers()
    {
        foreach (var other in new[] { CrateRecipe.First, CrateRecipe.Heavy, CellThings.Pack, CellThings.Cassette })
        {
            Assert.NotEqual(other, GearThings.TestTool);
            Assert.NotEqual(other, GearThings.TestSuit);
        }

        Assert.NotEqual(GearThings.TestTool, GearThings.TestSuit);
    }

    [Fact]
    public void TheTorchMeasuresAsItsTableSays()
    {
        var m = CrateMeasures.Of(GearThings.CuttingTorch);
        Assert.Equal(new CrateMeasures(500, 200, 150, 5_999, 15_000, 1000), m);
    }

    [Fact]
    public void TheTorchIsNotTheTestToolOrTheSuit()
    {
        Assert.NotEqual(GearThings.TestTool, GearThings.CuttingTorch);
        Assert.NotEqual(GearThings.TestSuit, GearThings.CuttingTorch);
    }
}

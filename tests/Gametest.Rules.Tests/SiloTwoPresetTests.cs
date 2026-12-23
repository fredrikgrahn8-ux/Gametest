using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Two places at the silo, 2 m west and 2 m east of its centre, each with its own tool a metre away: the torch for the
// first window, the breaching tool for the second.
public class SiloTwoPresetTests
{
    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "silo-two.json")));
    }

    private static double Distance(State place, (int Id, int XCm, int ZCm, CrateRecipe Recipe) thing)
    {
        var dx = (double)(thing.XCm - place.XCm);
        var dz = (double)(thing.ZCm - place.ZCm);
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    [Fact]
    public void ItLoadsWithTheSilo()
    {
        var preset = Load();

        Assert.Equal("silo-two", preset.Name);
        Assert.True(preset.Silo);
        Assert.Equal(2, preset.Crates.Count);
    }

    [Fact]
    public void BothPlacesAreWithinReach()
    {
        var preset = Load();

        Assert.True(Silo.InReach(preset.PlaceFor(0).XCm, preset.PlaceFor(0).ZCm));
        Assert.True(Silo.InReach(preset.PlaceFor(1).XCm, preset.PlaceFor(1).ZCm));
    }

    [Fact]
    public void ThePlacesFaceTheSilo()
    {
        var preset = Load();

        Assert.True(preset.PlaceFor(0).XCm < Silo.XCm);
        Assert.Equal(9000, preset.PlaceFor(0).HeadingCentiDegrees);
        Assert.True(preset.PlaceFor(1).XCm > Silo.XCm);
        Assert.Equal(-9000, preset.PlaceFor(1).HeadingCentiDegrees);
    }

    [Fact]
    public void EachPlaceHasItsOwnTool()
    {
        var preset = Load();
        var first = preset.PlaceFor(0);
        var second = preset.PlaceFor(1);
        var torch = preset.Crates.Single(c => c.Recipe == GearThings.CuttingTorch);
        var tool = preset.Crates.Single(c => c.Recipe == GearThings.TestTool);

        Assert.True(Distance(first, torch) <= Cell.PickUpReachCm);
        Assert.False(Distance(second, torch) <= Cell.PickUpReachCm);
        Assert.True(Distance(second, tool) <= Cell.PickUpReachCm);
        Assert.False(Distance(first, tool) <= Cell.PickUpReachCm);
    }
}

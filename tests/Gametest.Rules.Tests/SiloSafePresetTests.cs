using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// One place 2 m west of the silo's centre, facing east, with the torch and the breaching tool at its feet; the other
// 200 m east, beyond every hearing, facing west.
public class SiloSafePresetTests
{
    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "silo-safe.json")));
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

        Assert.Equal("silo-safe", preset.Name);
        Assert.True(preset.Silo);
        Assert.Equal(2, preset.Crates.Count);
    }

    [Fact]
    public void TheFirstPlaceIsWithinReachAndFacesEast()
    {
        var first = Load().PlaceFor(0);

        Assert.True(Silo.InReach(first.XCm, first.ZCm));
        Assert.True(first.XCm < Silo.XCm);
        Assert.Equal(9000, first.HeadingCentiDegrees);
    }

    [Fact]
    public void TheSecondPlaceIsBeyondEveryHearing()
    {
        var second = Load().PlaceFor(1);

        foreach (var step in Silo.Steps)
        {
            Assert.False(Safely.Hears(step, second.XCm, second.ZCm));
        }

        Assert.True(second.XCm > Silo.XCm);
        Assert.Equal(-9000, second.HeadingCentiDegrees);
    }

    [Fact]
    public void BothToolsLieAtTheFirstPlacesFeet()
    {
        var preset = Load();
        var first = preset.PlaceFor(0);
        var torch = preset.Crates.Single(c => c.Recipe == GearThings.CuttingTorch);
        var tool = preset.Crates.Single(c => c.Recipe == GearThings.TestTool);

        Assert.True(Distance(first, torch) <= Cell.PickUpReachCm);
        Assert.True(Distance(first, tool) <= Cell.PickUpReachCm);
        Assert.True(Distance(first, torch) < Distance(first, tool));
    }
}

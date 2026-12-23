using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The silo valley with a breaching tool and a cutting torch lying by the first place.
public class SiloToolsPresetTests
{
    private const int FootprintHalfCm = 150;

    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "silo-tools.json")));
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

        Assert.Equal("silo-tools", preset.Name);
        Assert.True(preset.Silo);
    }

    [Fact]
    public void TheCratesAreTheBreachingToolAndTheCuttingTorch()
    {
        var preset = Load();

        Assert.Equal(2, preset.Crates.Count);
        Assert.Equal(GearThings.TestTool, preset.Crates[0].Recipe);
        Assert.Equal(GearThings.CuttingTorch, preset.Crates[1].Recipe);
    }

    [Fact]
    public void BothAreInPickUpReachOfThePlaceAndOutsideTheSilo()
    {
        var preset = Load();
        var place = preset.PlaceFor(0);

        foreach (var crate in preset.Crates)
        {
            Assert.True(Distance(place, crate) <= Cell.PickUpReachCm);
            var inside = Math.Abs(crate.XCm - Silo.XCm) <= FootprintHalfCm && Math.Abs(crate.ZCm - Silo.ZCm) <= FootprintHalfCm;
            Assert.False(inside);
        }

        Assert.True(Distance(place, preset.Crates[0]) < Distance(place, preset.Crates[1]));
    }

    [Fact]
    public void ThePlaceIsWithinTheSilosReach()
    {
        var place = Load().PlaceFor(0);

        Assert.True(Silo.InReach(place.XCm, place.ZCm));
    }
}

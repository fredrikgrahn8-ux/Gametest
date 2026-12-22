using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The silo valley with a breaching tool and a cutting torch lying at a depot 60 m east of the silo.
public class SiloPackPresetTests
{
    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "silo-pack.json")));
    }

    private static double Distance(int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        var dx = (double)(toXCm - fromXCm);
        var dz = (double)(toZCm - fromZCm);
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    private static double Distance(State place, (int Id, int XCm, int ZCm, CrateRecipe Recipe) thing) =>
        Distance(place.XCm, place.ZCm, thing.XCm, thing.ZCm);

    [Fact]
    public void ItLoadsWithTheSilo()
    {
        var preset = Load();

        Assert.Equal("silo-pack", preset.Name);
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
    public void TheBreachingToolIsNearerThePlace()
    {
        var preset = Load();
        var place = preset.PlaceFor(0);

        Assert.All(preset.Crates, crate => Assert.True(Distance(place, crate) <= Cell.PickUpReachCm));
        Assert.True(Distance(place, preset.Crates[0]) < Distance(place, preset.Crates[1]));
    }

    [Fact]
    public void TheDepotIsSixtyMetresFromTheSilo()
    {
        var place = Load().PlaceFor(0);
        var fromSilo = Distance(Silo.XCm, Silo.ZCm, place.XCm, place.ZCm);

        Assert.InRange(fromSilo, 5950, 6050);
        Assert.True(fromSilo > JobText.ShowWithinCm);
        Assert.False(Silo.InReach(place.XCm, place.ZCm));
    }

    [Fact]
    public void ThePlacesFaceTheSilo()
    {
        var preset = Load();

        Assert.Equal(-9000, preset.PlaceFor(0).HeadingCentiDegrees);
        Assert.Equal(-9000, preset.PlaceFor(1).HeadingCentiDegrees);
    }
}

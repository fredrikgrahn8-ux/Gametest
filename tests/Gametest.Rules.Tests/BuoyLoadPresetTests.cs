using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Two heavy crates one metre ahead of the two places, 100 m east of the valley buoy.
public class BuoyLoadPresetTests
{
    private const int ReachCm = 200;

    private static Preset Load()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "buoy-load.json")));
    }

    [Fact]
    public void TheNameAndThePlacesFaceWestTowardsTheBuoy()
    {
        var preset = Load();

        Assert.Equal("buoy-load", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 500, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void EachPlaceHasAHeavyCrateWithinReach()
    {
        var preset = Load();

        Assert.Equal(2, preset.Crates.Count);
        for (var i = 0; i < 2; i++)
        {
            var place = preset.PlaceFor(i);
            var crate = preset.Crates[i];
            Assert.Equal(CrateRecipe.Heavy, crate.Recipe);
            var dx = (double)(crate.XCm - place.XCm);
            var dz = (double)(crate.ZCm - place.ZCm);
            Assert.True(Math.Sqrt((dx * dx) + (dz * dz)) <= ReachCm);
        }
    }

    [Fact]
    public void TheClockIsAFixedForenoonAndTheWeatherIsClearAndDoesNotTurn()
    {
        var clock = Load().Clock;

        Assert.Equal(DayClock.Parse("10:00"), clock.StartAtMs);
        Assert.True(clock.Fixed);
        Assert.Equal(Weather.Clear, clock.StartWeather);
        Assert.False(clock.WeatherTurns);
    }
}

using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A test tool a metre ahead of the first place and a test suit behind it, for the places.
public class GearValleyPresetTests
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
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "gear-valley.json")));
    }

    private static double Distance(State place, (int Id, int XCm, int ZCm, CrateRecipe Recipe) thing)
    {
        var dx = (double)(thing.XCm - place.XCm);
        var dz = (double)(thing.ZCm - place.ZCm);
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    [Fact]
    public void TheNameAndThePlacesFaceWest()
    {
        var preset = Load();

        Assert.Equal("gear-valley", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 200, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void ThereIsATestToolAndATestSuitAndNoCharge()
    {
        var preset = Load();

        Assert.Equal(2, preset.Crates.Count);
        Assert.Equal(GearThings.TestTool, preset.Crates[0].Recipe);
        Assert.Equal(GearThings.TestSuit, preset.Crates[1].Recipe);
        Assert.Empty(preset.Charges);
    }

    [Fact]
    public void TheFirstPlaceReachesBothAndTheSecondNeither()
    {
        var preset = Load();
        var first = preset.PlaceFor(0);
        var second = preset.PlaceFor(1);

        var tool = Distance(first, preset.Crates[0]);
        var suit = Distance(first, preset.Crates[1]);
        Assert.True(tool < suit);
        Assert.True(suit <= ReachCm);
        Assert.True(Distance(second, preset.Crates[0]) > ReachCm);
        Assert.True(Distance(second, preset.Crates[1]) > ReachCm);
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

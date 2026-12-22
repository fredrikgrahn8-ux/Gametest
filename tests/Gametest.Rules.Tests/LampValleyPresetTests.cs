using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A 30 Wh pack a metre ahead of the first place and a full cassette behind it, for the lamp.
public class LampValleyPresetTests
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
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "lamp-valley.json")));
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

        Assert.Equal("lamp-valley", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 200, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void ThereIsAPackOf30WhAndAFullCassette()
    {
        var preset = Load();

        Assert.Equal(2, preset.Crates.Count);
        Assert.Equal(CellThings.Pack, preset.Crates[0].Recipe);
        Assert.Equal(CellThings.Cassette, preset.Crates[1].Recipe);
        Assert.Equal([(1, 30), (2, 10_000)], preset.Charges);
    }

    [Fact]
    public void TheFirstPlaceReachesBothAndTheSecondNeither()
    {
        var preset = Load();
        var first = preset.PlaceFor(0);
        var second = preset.PlaceFor(1);

        var pack = Distance(first, preset.Crates[0]);
        var cassette = Distance(first, preset.Crates[1]);
        Assert.True(pack <= ReachCm);
        Assert.True(pack < cassette);
        Assert.True(cassette <= ReachCm);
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

using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Two cassettes and a cell pack in the valley: one cassette and the pack a metre ahead of the two places, a half-empty cassette behind the first.
public class CellsValleyPresetTests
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
        return Preset.Parse(File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", "cells-valley.json")));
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

        Assert.Equal("cells-valley", preset.Name);
        Assert.Equal(new State(-110_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-110_000, 200, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void ThereAreTwoCassettesAndAPackWithTheirCharges()
    {
        var preset = Load();

        Assert.Equal(3, preset.Crates.Count);
        Assert.Equal(CellThings.Cassette, preset.Crates[0].Recipe);
        Assert.Equal(CellThings.Pack, preset.Crates[1].Recipe);
        Assert.Equal(CellThings.Cassette, preset.Crates[2].Recipe);
        Assert.Equal([(1, 10_000), (2, 500), (3, 7250)], preset.Charges);
    }

    [Fact]
    public void TheFirstPlaceReachesTheTwoCassettesAndTheSecondOnlyThePack()
    {
        var preset = Load();
        var first = preset.PlaceFor(0);
        var second = preset.PlaceFor(1);

        var one = Distance(first, preset.Crates[0]);
        Assert.True(one <= ReachCm);
        Assert.True(one < Distance(first, preset.Crates[2]));
        Assert.True(Distance(first, preset.Crates[1]) > ReachCm);
        Assert.True(Distance(first, preset.Crates[2]) <= ReachCm);

        Assert.True(Distance(second, preset.Crates[1]) <= ReachCm);
        Assert.True(Distance(second, preset.Crates[0]) > ReachCm);
        Assert.True(Distance(second, preset.Crates[2]) > ReachCm);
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

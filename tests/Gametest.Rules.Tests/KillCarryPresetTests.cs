using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Two windows 150 m west of the border on cell server 1, out of every shadow, and a crate a metre ahead of the first:
// the owner kills cell server 1 while carrying it.
public class KillCarryPresetTests
{
    private static string Read(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir.FullName, "cluster", "presets", $"{name}.json"));
    }

    private static Preset Load() => Preset.Parse(Read("kill-carry"));

    private static double Distance(State place, (int Id, int XCm, int ZCm, CrateRecipe Recipe) thing)
    {
        var dx = (double)(thing.XCm - place.XCm);
        var dz = (double)(thing.ZCm - place.ZCm);
        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    [Fact]
    public void TheNameAndTwoPlacesFacingWest()
    {
        var preset = Load();

        Assert.Equal("kill-carry", preset.Name);
        Assert.Equal(new State(-15_000, 0, -9000), preset.PlaceFor(0));
        Assert.Equal(new State(-15_000, 200, -9000), preset.PlaceFor(1));
    }

    [Fact]
    public void BothPlacesAreCellServerOnesAndNoShadowCoversThem()
    {
        var preset = Load();

        Assert.True(preset.ShowBorder);
        foreach (var place in new[] { preset.PlaceFor(0), preset.PlaceFor(1) })
        {
            Assert.Equal(1, preset.Partition.OwnerOf(place.XCm, place.ZCm));
            Assert.Empty(preset.Partition.NeighboursWithin(1, place.XCm, place.ZCm, Partition.ShadowRangeCm));
            Assert.True(Math.Abs(place.XCm) > Partition.ShadowRangeCm);
        }
    }

    [Fact]
    public void OneCrateWithinReachOfTheFirstPlaceOnlyAndOfCrateGivesRecipe()
    {
        var preset = Load();
        var crateGive = Preset.Parse(Read("crate-give"));

        var crate = Assert.Single(preset.Crates);
        Assert.Equal(crateGive.Crates[0].Recipe, crate.Recipe);
        Assert.Equal((1, -15_100, 0), (crate.Id, crate.XCm, crate.ZCm));
        var first = Distance(preset.PlaceFor(0), crate);
        var second = Distance(preset.PlaceFor(1), crate);
        Assert.InRange(first, 99.999, 100.001);
        Assert.InRange(second, 223.6, 223.7);
        Assert.True(first <= Cell.PickUpReachCm);
        Assert.True(second > Cell.PickUpReachCm);
    }

    [Fact]
    public void ThePlacesAndTheCrateStandOnPassableGround()
    {
        var preset = Load();

        Assert.True(Ground.SmallWorld.Passable(preset.PlaceFor(0).XCm, preset.PlaceFor(0).ZCm));
        Assert.True(Ground.SmallWorld.Passable(preset.PlaceFor(1).XCm, preset.PlaceFor(1).ZCm));
        Assert.True(Ground.SmallWorld.Passable(preset.Crates[0].XCm, preset.Crates[0].ZCm));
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

    [Fact]
    public void ThereIsNoSeedAndOneCheckpointAtFrame120()
    {
        var timeline = Timeline.Parse(Read("kill-carry"));

        Assert.Equal(0, timeline.Seed);
        var checkpoint = Assert.Single(timeline.Checkpoints);
        Assert.Equal(new Checkpoint(120, "kill-carry"), checkpoint);
    }
}

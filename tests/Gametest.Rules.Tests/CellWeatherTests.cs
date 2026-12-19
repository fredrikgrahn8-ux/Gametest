using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The walk of the presets buoy-fog and buoy-night at the rule level: a walker 22 m from the valley buoy (id 1, at
// x = -120 000) on soft ground. By a clear day the buoy hears a walk to 24 m, in fog to 19 m, on a clear night to 36 m.
public class CellWeatherTests
{
    private const int BuoyX = -120_000;
    private const int WalkerZ = 2200;
    private const int Heading = -9000;
    private const int Step = 33;
    private const long Origin = 1_766_000_000_000;

    private static WorldClock Pinned(string face, Weather weather) =>
        new(Origin, DayClock.Parse(face), true, weather, false);

    private static byte NoticedOfWalker(WorldClock clock)
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.SetDay(clock, Origin);
        // The preset walk: from 5 steps east of the post towards -x along z = 2200, 22 m from the buoy at the post.
        var startX = BuoyX + (5 * Step);
        cell.Join(1, new State(startX, WalkerZ, Heading), "abc");
        Assert.Equal(GroundKind.Soft, Ground.SmallWorld.KindAt(BuoyX, WalkerZ));
        Assert.Equal(GroundKind.Soft, Ground.SmallWorld.KindAt(startX, WalkerZ));
        Assert.True(Sightline.Clear(Ground.SmallWorld, BuoyX, 0, BuoyX, WalkerZ));

        IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];
        for (var turn = 1u; turn <= 5; turn++)
        {
            cell.Update(1, new PlayerState(turn, new State(startX - ((int)turn * Step), WalkerZ, Heading)));
            tick = cell.Tick(turn);
        }

        return tick.Single().Message.You!.Sensors!.Single(n => n.SensorId == Buoy.Test.Id).Channels;
    }

    [Fact]
    public void AWalkerTwentyTwoMetresFromTheBuoyIsNotNoticedInFog() =>
        Assert.Equal(0, NoticedOfWalker(Pinned("10:00", Weather.Fog)));

    [Fact]
    public void TheSameWalkerIsNoticedOnAClearNight() =>
        Assert.Equal((byte)Channels.Sound, NoticedOfWalker(Pinned("02:00", Weather.Clear)));

    [Fact]
    public void TheSameWalkerIsNoticedOnAClearDay() =>
        Assert.Equal((byte)Channels.Sound, NoticedOfWalker(Pinned("10:00", Weather.Clear)));

    [Fact]
    public void ACellWithNoDaySetIsClearAtMidnight()
    {
        var cell = new Cell();

        Assert.Equal(Weather.Clear, cell.Weather);
        Assert.Equal(0u, cell.DayMs);
    }

    [Fact]
    public void SetDayTakesTheWeatherFromTheClock()
    {
        var cell = new Cell();
        var clock = new WorldClock(1_000_000_000_000, 0, false, Weather.Clear, true);

        cell.SetDay(clock, 1_000_000_000_000 + 3_600_000);

        Assert.Equal(Weather.Fog, cell.Weather);
    }

    // A standing other at 90 m: felt (heat) to 80 m by day, so not perceived by day; by night the heat reaches 104 m.
    private static bool OtherIsInReceiversState(string face)
    {
        var cell = new Cell();
        cell.SetDay(Pinned(face, Weather.Clear), Origin);
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(9_000, 0, 0), "abc");

        IReadOnlyList<(int PlayerId, WorldState Message)> tick = [];
        for (var turn = 1u; turn <= 12; turn++)
        {
            cell.Update(2, new PlayerState(turn, new State(9_000, 0, 0)));
            tick = cell.Tick(turn);
        }

        return tick.Single(t => t.PlayerId == 1).Message.Others.Any(o => o.PlayerId == 2);
    }

    [Fact]
    public void AStandingOtherAtNinetyMetresIsSeenOnAClearNightAndNotOnAClearDay()
    {
        Assert.True(OtherIsInReceiversState("02:00"));
        Assert.False(OtherIsInReceiversState("10:00"));
    }

    [Fact]
    public void WelcomeAndWorldStateCarryTheCellsWeather()
    {
        var cell = new Cell();
        cell.SetDay(Pinned("10:00", Weather.Rain), Origin);

        var welcome = cell.Join(1, new State(0, 0, 0), "abc");
        cell.Update(1, new PlayerState(1, new State(0, 0, 0)));
        var state = cell.Tick(1).Single().Message;

        Assert.Equal((byte)Weather.Rain, welcome.Weather);
        Assert.Equal((byte)Weather.Rain, state.Weather);
    }
}

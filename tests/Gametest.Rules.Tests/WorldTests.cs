using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests;

public class WorldTests
{
    private static Preset AcrossPreset() => Preset.Parse(File.ReadAllText(PresetPath()));

    private static World Across() => WorldOver(AcrossPreset(), out _);

    private static World WorldOver(Preset preset, out Registry registry)
    {
        registry = new Registry(preset.Partition, preset.CellManager);
        return new World(preset, registry);
    }

    private static string PresetPath()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "Gametest.slnx")))
        {
            dir = Path.GetDirectoryName(dir) ?? throw new FileNotFoundException("Gametest.slnx not found above the test output.");
        }

        return Path.Combine(dir, "cluster", "presets", "across-the-border.json");
    }

    [Fact]
    public void PlayersGetPlacesInOrder()
    {
        var world = Across();

        var first = world.Join(7);
        var second = world.Join(8);

        Assert.Equal(1, first.Server);
        Assert.Equal(-500, first.Place.XCm);
        Assert.Equal(2, second.Server);
        Assert.Equal(500, second.Place.XCm);
    }

    [Fact]
    public void EachReplyNamesItsPlaceNumberFromOne()
    {
        var world = Across();

        Assert.Equal(1, world.Join(7).PlaceNumber);
        Assert.Equal(2, world.Join(8).PlaceNumber);
        Assert.Equal(1, world.Join(7).PlaceNumber);
    }

    // The last number a byte has is the watch's.
    [Fact]
    public void APlayersPlaceIsNeverHis()
    {
        var world = Across();
        for (var player = 1; player <= 254; player++)
        {
            Assert.Equal(player, world.Join(player).PlaceNumber);
        }

        Assert.Equal(255, Watch.Place);
        Assert.Equal(0, world.Join(255).PlaceNumber);
        Assert.Equal(0, world.Join(256).PlaceNumber);
    }

    [Fact]
    public void EachReplyNamesItsPlacesHelmet()
    {
        var preset = Preset.Parse("""
            { "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0, "helmet": "sensor" },
                          { "xCm": 100, "zCm": 0, "headingCentiDegrees": 0 } ] }
            """);
        var world = WorldOver(preset, out _);

        Assert.Equal(1, world.Join(7).Helmet);
        Assert.Equal(0, world.Join(8).Helmet);
        Assert.Equal(0, world.Join(9).Helmet);
    }

    [Fact]
    public void ALeftPlaceIsGivenAgain()
    {
        var world = Across();
        world.Join(7);
        world.Join(8);

        world.Leave(7);
        var third = world.Join(9);

        Assert.Equal(1, third.Server);
        Assert.Equal(-500, third.Place.XCm);
    }

    [Fact]
    public void ARepeatedJoinGetsTheSamePlace()
    {
        var world = Across();
        var first = world.Join(7);

        var again = world.Join(7);
        var next = world.Join(8);

        Assert.Equal(first, again);
        Assert.Equal(2, next.Server);
        Assert.Equal(500, next.Place.XCm);
    }

    [Fact]
    public void LeavingWithoutJoiningChangesNothing()
    {
        var world = Across();
        world.Leave(42);

        Assert.Equal(-500, world.Join(7).Place.XCm);
    }

    // Closing the window is no way home: the place, the suit and the body are what the cell server last judged.
    [Fact]
    public void OneWhoComesAgainIsWhereItWasAndAsItWas()
    {
        var world = Across();
        world.Join(7);
        world.Leave(7);
        world.Saw(7, new LastSeen(new State(90_000, 4_000, 1_200), 35, (byte)BodyState.Downed));

        var again = world.Join(7);

        Assert.Equal(new JoinReply(2, new State(90_000, 4_000, 1_200), 1, 0, 35, (byte)BodyState.Downed, Returns: true), again);
        Assert.Equal(again, world.Join(7));

        // Only it: a new player starts at the preset's place, whole.
        var other = world.Join(8);
        Assert.Equal((500, (byte)100, (byte)BodyState.Healthy), (other.Place.XCm, other.Suit, other.Body));
    }

    // The two that tell of a leave are the gateway and the cell server, and either may be heard first.
    [Fact]
    public void ThePlaceIsKeptWhicheverIsHeardFirst()
    {
        var world = Across();
        world.Join(7);
        world.Saw(7, new LastSeen(new State(90_000, 4_000, 0)));
        world.Leave(7);
        Assert.Equal(90_000, world.Join(7).Place.XCm);

        // The next time it leaves elsewhere.
        world.Leave(7);
        world.Saw(7, new LastSeen(new State(-90_000, 4_000, 0), 80));
        Assert.Equal((1, -90_000, (byte)80), (world.Join(7).Server, world.Join(7).Place.XCm, world.Join(7).Suit));
    }

    // Its cell server fell and told nothing the second time: the first time's word is not given back as if it were now.
    [Fact]
    public void AnOldPlaceIsNotRememberedWhenNothingNewerIsTold()
    {
        var world = Across();
        world.Join(7);
        world.Leave(7);
        world.Saw(7, new LastSeen(new State(90_000, 4_000, 0), 0, (byte)BodyState.Downed));
        Assert.Equal(90_000, world.Join(7).Place.XCm);
        world.Leave(7);

        var third = world.Join(7);
        Assert.Equal((-500, (byte)BodyState.Healthy), (third.Place.XCm, third.Body));
    }

    // The window closed, opened, closed while it waits to be let in, and opened: whether the world has been asked meanwhile or
    // not, where the player was still holds, downed or on its feet. And so it does the time after that.
    [Theory]
    [InlineData((byte)BodyState.Downed, true)]
    [InlineData((byte)BodyState.Downed, false)]
    [InlineData((byte)BodyState.Healthy, true)]
    public void OneWhoLeavesBeforeItCameInIsStillWhereItWas(byte body, bool asked)
    {
        var world = Across();
        world.Join(7);
        world.Leave(7);
        world.Saw(7, new LastSeen(new State(90_000, 4_000, 0), 35, body));
        for (var again = 0; again < 2; again++)
        {
            if (asked)
            {
                world.Join(7);
            }

            world.LeaveUnseen(7);
        }

        Assert.Equal(new JoinReply(2, new State(90_000, 4_000, 0), 1, 0, 35, body, Returns: true), world.Join(7));

        // The place it held is free for others, and a new player that never came in is new when it comes.
        world.LeaveUnseen(7);
        Assert.Equal((-500, (byte)1), (world.Join(8).Place.XCm, world.Join(8).PlaceNumber));
        world.LeaveUnseen(8);
        Assert.Equal((-500, (byte)BodyState.Healthy), (world.Join(8).Place.XCm, world.Join(8).Body));
    }

    [Fact]
    public void OneWhoWasHereReturns()
    {
        var world = Across();
        world.Join(7);
        world.Leave(7);
        world.Saw(7, new LastSeen(new State(90_000, 4_000, 0)));

        Assert.True(world.Join(7).Returns);
        Assert.True(world.Join(7).Returns);

        // And so it does when it was gone again before it came in.
        world.LeaveUnseen(7);
        Assert.True(world.Join(7).Returns);
    }

    // Nothing is known of it: it is new, or its server fell and told nothing.
    [Fact]
    public void AStrangerDoesNotReturn()
    {
        var world = Across();
        Assert.False(world.Join(7).Returns);
        Assert.False(world.Join(7).Returns);
        world.Leave(7);

        Assert.False(world.Join(7).Returns);
        Assert.False(world.Join(8).Returns);
    }

    [Fact]
    public void AJoinAfterAReplacementGoesToTheSurvivor()
    {
        var world = WorldOver(AcrossPreset(), out var registry);
        var t0 = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        registry.Register(1, 1, t0);
        registry.Register(2, 2, t0);
        registry.Report(1, 1, t0 + TimeSpan.FromSeconds(3));
        registry.ReplaceSilent(t0 + TimeSpan.FromSeconds(4), () => 3);

        world.Join(7);
        var second = world.Join(8);

        Assert.Equal(1, second.Server);
        Assert.Equal(500, second.Place.XCm);
    }

    // Everything was closed while it lay there, by the silo with ore. The next evening its time is long up: its goods stay where
    // it fell, and it stands in the outpost, whether or not one who stood would be where it stood.
    [Theory]
    [InlineData(0u, true)]
    [InlineData(1_150u, true)]
    [InlineData(0u, false)]
    [InlineData(1_150u, false)]
    public void OneSavedLyingDownWakesInTownAsBefore(uint calledAt, bool logOut)
    {
        var world = WorldOver(OutpostPresetTests.Load("evening") with { LogOut = logOut }, out _);
        world.Resume([Saved(1, BodyState.Downed, calledAt)]);

        var reply = world.Join(1);

        Assert.Equal(new JoinReply(2, Fell, 1, 0, 0, (byte)BodyState.Downed, calledAt == 0 ? SavedAt : calledAt, true), reply);
        var evening = new OutpostWorld();
        evening.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.StartOre(1, 300)));
        var cell = new Cell { Outpost = true, Distress = true, LogOut = logOut };
        cell.Tick(900_000);
        cell.Join(1, reply.Place, "abc", condition: new Condition(reply.Suit, (BodyState)reply.Body), calledAt: reply.CalledAt, returns: reply.Returns);
        evening.Tell(cell, 900_001);
        var fall = Assert.Single(cell.Falls(OutpostWorld.By(2), 900_001));
        Assert.Equal((Fell.XCm, Fell.ZCm), (fall.XCm, fall.ZCm));
        Assert.True(cell.SettleDistress(fall.Key, evening.Book.Book(OutpostWorld.ToTransfer(fall), fall.XCm, fall.ZCm), 900_002));

        var (x, z) = DistressSignal.WakesAt(1);
        var stands = Assert.Single(cell.Members).State;
        Assert.Equal((x, z, 0), (stands.XCm, stands.ZCm, cell.OreOf(1)));
        Assert.Equal((byte)BodyState.Healthy, cell.LastSeenOf(1)!.Body);
        Assert.Equal((0, 300), (evening.Ore(LedgerAccount.Player(1)), evening.Ore(LedgerAccount.Thing(Backpacks.IdOf(1, 1)))));
        evening.Holds();
    }

    // Closing the windows out there is no way home, and nor is a night: the suit and the body are as they were too.
    [Fact]
    public void OneSavedStandingFarOutStandsThereTheNextEvening()
    {
        var world = WorldOver(OutpostPresetTests.Load("evening"), out _);
        world.Resume([Saved(1, BodyState.Healthy), Saved(2, BodyState.Damaged)]);

        Assert.Equal(new JoinReply(2, Fell, 1, 0, 80, (byte)BodyState.Healthy, 0, true), world.Join(1));
        Assert.Equal(new JoinReply(2, Fell, 2, 0, 0, (byte)BodyState.Damaged, 0, true), world.Join(2));

        // Only they: one that nothing is saved of begins at its place.
        Assert.False(world.Join(3).Returns);
    }

    [Fact]
    public void OneSavedInTownStandsInTown()
    {
        var preset = OutpostPresetTests.Load("evening");
        var world = WorldOver(preset, out _);
        var atCounter = OutpostWorld.At(OutpostPlace.Counter);
        var saved = Saved(1, BodyState.Healthy);
        world.Resume([saved with { Player = saved.Player with { State = atCounter } }]);

        var reply = world.Join(1);

        Assert.Equal((1, atCounter, true), (reply.Server, reply.Place, reply.Returns));
        Assert.NotEqual(preset.PlaceFor(0), reply.Place);
    }

    // All was closed while its body stood there without a window, with a second left; and it had itself just come back. None of it
    // counts the next evening, which is a coming back of its own, even when the turns are those of the row.
    [Fact]
    public void OneSavedWhileLeavingIsNotLeavingTheNextEvening()
    {
        var world = WorldOver(OutpostPresetTests.Load("evening"), out _);
        var row = Saved(1, BodyState.Healthy);
        row = row with { Player = row.Player with { Away = true, LeavesAt = SavedAt + 10, ReadyAt = SavedAt + 900 } };
        world.Resume([row]);

        var reply = world.Join(1);

        Assert.Equal((Fell, true), (reply.Place, reply.Returns));
        var cell = new Cell { Outpost = true, Distress = true, LogOut = true };
        cell.Tick(SavedAt + 5);
        cell.Join(1, reply.Place, "abc", condition: new Condition(reply.Suit, (BodyState)reply.Body), calledAt: reply.CalledAt, returns: reply.Returns);
        cell.WearAgain(1, row.Player);
        const uint ready = SavedAt + 5 + 300;
        Assert.Equal(new LeavingNow(30, 0, ready), Assert.Single(cell.LeavingToTell()).Now);
        for (var turn = SavedAt + 6; turn <= ready; turn++)
        {
            Assert.True(cell.IsJustBack(1));
            cell.Tick(turn);
            Assert.Empty(cell.Leaving(turn));
        }

        Assert.False(cell.IsJustBack(1) || cell.IsAway(1));
    }

    [Fact]
    public void WithoutLogOutOneSavedStandingFarOutBeginsInTown()
    {
        var preset = OutpostPresetTests.Load("evening") with { LogOut = false };
        var world = WorldOver(preset, out _);
        world.Resume([Saved(1, BodyState.Healthy), Saved(2, BodyState.Damaged)]);

        Assert.Equal(new JoinReply(1, preset.PlaceFor(0), 1), world.Join(1));
        Assert.Equal(new JoinReply(1, preset.PlaceFor(1), 2), world.Join(2));
    }

    // Nobody wakes there, so it would lie where it fell for every evening to come. One who stood is where it stood.
    [Fact]
    public void WithoutDistressOneSavedLyingDownBeginsInTown()
    {
        var preset = OutpostPresetTests.Load("evening") with { Distress = false };
        var world = WorldOver(preset, out _);
        world.Resume([Saved(1, BodyState.Downed), Saved(2, BodyState.Healthy)]);

        Assert.Equal(new JoinReply(1, preset.PlaceFor(0), 1), world.Join(1));
        Assert.Equal((Fell, true), (world.Join(2).Place, world.Join(2).Returns));
    }

    // Woken and gone to another place before it leaves: the evening before is not told of again.
    [Fact]
    public void WhatIsKnownFromTheEveningBeforeHoldsUntilSomethingNewerIsTold()
    {
        var preset = OutpostPresetTests.Load("evening");
        var world = WorldOver(preset, out _);
        world.Resume([Saved(1, BodyState.Downed)]);

        // The window was closed before it came in.
        world.Join(1);
        world.LeaveUnseen(1);
        Assert.Equal((byte)BodyState.Downed, world.Join(1).Body);

        world.Leave(1);
        Assert.Equal(new JoinReply(1, preset.PlaceFor(0), 1), world.Join(1));
    }

    private const uint SavedAt = 1_225;

    private static readonly State Fell = new(-900, 0, 9_000);

    private static SavedPlayer Saved(int player, BodyState body, uint calledAt = 0) =>
        new(new HandOver(player, Fell, 40, Suit: body == BodyState.Healthy ? (byte)80 : (byte)0, Body: (byte)body, Ore: 300, DownedAt: body == BodyState.Downed ? 1_100u : 0, CalledAt: calledAt), 0, 0, 0, SavedAt, 7);
}

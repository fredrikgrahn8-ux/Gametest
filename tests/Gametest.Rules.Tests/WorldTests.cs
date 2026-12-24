using Gametest.Logic;
using Gametest.Rules.Protocol;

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

    [Fact]
    public void APlacePastTwoHundredAndFiftyFiveHasNoNumber()
    {
        var world = Across();
        for (var player = 1; player <= byte.MaxValue; player++)
        {
            Assert.Equal(player, world.Join(player).PlaceNumber);
        }

        Assert.Equal(0, world.Join(byte.MaxValue + 1).PlaceNumber);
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

        Assert.Equal(new JoinReply(2, new State(90_000, 4_000, 1_200), 1, 0, 35, (byte)BodyState.Downed), again);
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

        Assert.Equal(new JoinReply(2, new State(90_000, 4_000, 0), 1, 0, 35, body), world.Join(7));

        // The place it held is free for others, and a new player that never came in is new when it comes.
        world.LeaveUnseen(7);
        Assert.Equal((-500, (byte)1), (world.Join(8).Place.XCm, world.Join(8).PlaceNumber));
        world.LeaveUnseen(8);
        Assert.Equal((-500, (byte)BodyState.Healthy), (world.Join(8).Place.XCm, world.Join(8).Body));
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
}

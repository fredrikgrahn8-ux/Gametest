using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;
using MessagePack;

namespace Gametest.Rules.Tests.Outposts;

// Who wakes in the outpost is somebody new there: a sight from before the waking showed the way to it for up to two seconds, to
// whoever had stood by. Every message to every player is gone through, in every turn round the waking.
public class WakingUnseenTests
{
    private const int Wakes = 1;
    private const int StandsBy = 2;
    private const int InOutpost = 3;
    private const int StandsOff = 4;

    private static readonly (int XCm, int ZCm) There = DistressSignal.WakesAt(Wakes);

    // Where one falls, and where two others stand 5 and 30 m off: all by the silo; and on either side of the border between the
    // servers, the outpost's being the west one.
    private static readonly (State Falls, State Near, State Off)[] Places =
    [
        (DistressWorld.AtSilo, DistressWorld.AtSilo with { ZCm = DistressWorld.AtSilo.ZCm + 500 }, DistressWorld.AtSilo with { ZCm = DistressWorld.AtSilo.ZCm + 3_000 }),
        (new(-149_850, 40_000, 0), new(-150_350, 40_000, 0), new(-152_850, 40_000, 0)),
        (new(-150_150, 40_000, 0), new(-149_650, 40_000, 0), new(-153_150, 40_000, 0)),
    ];

    [Theory]
    [InlineData(0, 0, 100)]
    [InlineData(1, 0, 100)]
    [InlineData(2, 0, 100)]
    [InlineData(0, 3, 100)]
    [InlineData(1, 3, 100)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 0, 0)]
    [InlineData(2, 0, 0)]
    public void NobodyIsSentTheNewPlaceButByTheOrdinaryRules(int place, int slow, int ore)
    {
        var (falls, near, off) = Places[place];
        var world = new DistressWorld();
        world.Join(StandsBy, near);
        world.Join(StandsOff, off);
        world.Join(InOutpost, new State(There.XCm + 600, There.ZCm, 0));
        world.Join(Wakes, falls, ore, body: BodyState.Downed);
        world.Way = slow == 0 ? null : () => slow;
        Assert.True(world.Cell(Wakes).CallForHelp(Wakes));
        world.Run(150);
        Assert.All(new[] { StandsBy, StandsOff }, p => Assert.NotNull(Of(world, p, world.Turn, Wakes)));

        world.RunUntil(() => world.IsAwake(Wakes));
        var woke = world.Turn;
        world.Run(60);

        var around = world.Told.Where(t => t.Turn >= woke - 100).ToList();
        Assert.All(around.Where(t => t.Player is StandsBy or StandsOff), t => Assert.False(Names(t.Message, There), $"player {t.Player} was sent the new place in turn {t.Turn} by {t.Message}"));

        // Neither does the one who has woken see on where it lay.
        Assert.All(around.Where(t => t.Player == Wakes && t.Turn > woke), t => Assert.False(
            Names(t.Message, (near.XCm, near.ZCm)) || Names(t.Message, (off.XCm, off.ZCm)), $"the one who woke was sent the old place in turn {t.Turn} by {t.Message}"));

        // And who stands in the outpost sees them come, at once.
        Assert.Equal(There, Of(world, InOutpost, woke + 1, Wakes) is { } come ? (come.State.XCm, come.State.ZCm) : default);
        Assert.NotNull(Of(world, Wakes, woke + 1, InOutpost));
    }

    private static Other? Of(DistressWorld world, int player, uint turn, int other) =>
        world.Told.Where(t => t.Player == player && t.Turn == turn).Select(t => t.Message).OfType<WorldState>().Last().Others.SingleOrDefault(o => o.PlayerId == other);

    // Whether a place stands anywhere in a message, whatever the message is: every place is its two numbers after each other.
    private static bool Names(IMessage message, (int XCm, int ZCm) place) =>
        MessagePackSerializer.ConvertToJson(Codec.Encode(message)).Contains(string.Create(CultureInfo.InvariantCulture, $"{place.XCm},{place.ZCm}"), StringComparison.Ordinal);
}

using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Fights;

// Who is told that somebody takes aim, and until when: whoever sees him, for as long as he does. Only the one he has marked is told that
// it is at them. The tests' own aim is of 6 turns.
public partial class FightToldTests
{
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const uint Aim = 6;

    private static readonly State AtTwo = new(2_000, 0, 0);
    private static readonly State AtThree = new(0, 2_000, 0);

    [Theory]
    [InlineData("went")]
    [InlineData("broke")]
    [InlineData("stopped")]
    public void WhoSeesHimIsToldThatHeTakesAim(string how)
    {
        var cell = New(default, AtTwo, AtThree);
        var pressed = TakesAim(cell, Locks(cell, 0), default);
        for (var turn = pressed; turn < pressed + 3; turn++)
        {
            var states = turn == pressed ? cell.Tick(turn) : Turn(cell, turn);
            Assert.Equal((pressed + Aim, true), AimOf(states, Two, One));
            Assert.Equal((pressed + Aim, false), AimOf(states, Three, One));
            Assert.Equal([(0u, false), (0u, false)], new[] { AimOf(states, One, Two), AimOf(states, Three, Two) });
        }

        var ends = pressed + Aim;
        if (how == "broke")
        {
            ends = pressed + 3;
            cell.Update(One, new PlayerState(3, new(0, -100, 0)));
        }
        else if (how == "stopped")
        {
            // He aims at nobody from now on, and still to the end.
            Assert.True(cell.ClearMark(One));
        }

        for (var turn = pressed + 3; turn < ends; turn++)
        {
            var states = Turn(cell, turn);
            Assert.Equal((pressed + Aim, how == "went"), AimOf(states, Two, One));
            Assert.Equal((pressed + Aim, false), AimOf(states, Three, One));
        }

        for (var turn = ends; turn < ends + 3; turn++)
        {
            var states = Turn(cell, turn);
            Assert.Equal([(0u, false), (0u, false)], new[] { AimOf(states, Two, One), AimOf(states, Three, One) });
            Assert.Equal(how == "went" && turn == ends, cell.ShotsToTell().Any());
        }
    }

    // He steps out from behind the car, and it is the turn that is told, not the time that was left when it began.
    [Fact]
    public void WhoComesIntoSightInTheMiddleIsToldToo()
    {
        var half = Middle("K1");
        var (one, three) = (By(half, -1_000, 0), By(half, 1_000, 0));
        var cell = Place(new Cell { Fight = World(Ours), Car = true }, one, By(half, -1_000, -1_500), three);
        var pressed = TakesAim(cell, Locks(cell, 0), one);
        cell.Tick(pressed);
        Turn(cell, pressed + 1);
        Assert.Equal(UpdateResult.Updated, cell.Update(Three, new PlayerState(1, By(half, -1_000, 1_500))));
        Assert.Equal((pressed + Aim, false), AimOf(Turn(cell, pressed + 2), Three, One));
        Assert.Equal((pressed + Aim, true), AimOf(Turn(cell, pressed + 3), Two, One));
        Turn(cell, pressed + 4);
        Turn(cell, pressed + 5);
        Assert.Equal((0u, false), AimOf(Turn(cell, pressed + 6), Three, One));
    }

    // He is marked, and warned of the lock on him, and something solid stands between: what the other does he is not told.
    [Fact]
    public void WhoOnlyHearsHimIsNotTold()
    {
        var half = Middle("K1");
        var one = By(half, -1_000, 0);
        var cell = Place(new Cell { Fight = World(Ours), Car = true }, one, By(half, -1_000, -1_500), By(half, -1_000, 1_500));
        var turn = Locks(cell, 0);
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(1, By(half, 1_000, 0))));
        var pressed = TakesAim(cell, turn, one);
        for (turn = pressed; turn < pressed + Aim; turn++)
        {
            var states = turn == pressed ? cell.Tick(turn) : Turn(cell, turn);
            var him = OtherOf(states, Two, One)!;
            Assert.Equal((100, 0u, false), (him.WarnPercent, him.AimGoesAt, him.AimsAtYou));
            Assert.Equal((pressed + Aim, false), AimOf(states, Three, One));
        }
    }

    // As the gateway sends it, and as the window puts it together again.
    [Fact]
    public void ANewsOfAnAimIsSentOnceAndSurely()
    {
        var cell = New(default, AtTwo);
        var turn = Locks(cell, 0);
        var (outbox, view) = (new Outbox(Two), new View(Two));
        Told(cell.Tick(turn));
        var pressed = TakesAim(cell, turn, default);
        for (turn = pressed; turn < pressed + Aim + 5; turn++)
        {
            var (shown, news) = Told(turn == pressed ? cell.Tick(turn) : Turn(cell, turn));
            var isAiming = turn < pressed + Aim;
            Assert.Equal((isAiming ? pressed + Aim : 0, isAiming), (shown.AimGoesAt, shown.AimsAtYou));
            Assert.Equal(turn == pressed || turn == pressed + Aim ? [true] : [], news);
        }

        (Other Shown, bool[] News) Told(IReadOnlyList<(int PlayerId, WorldState Message)> states)
        {
            var sent = outbox.Next(states.Single(s => s.PlayerId == Two).Message, AtTwo);
            WorldState? shown = null;
            foreach (var (_, message) in sent)
            {
                shown = view.Take(Codec.Decode(Codec.Encode(message)))?.Snapshot ?? shown;
            }

            return (shown!.Others.Single(), [.. sent.Where(m => m.Message is Rarely).Select(m => m.Reliable)]);
        }
    }

    // Two on each side. The neighbour hears of it in the same turn when it is turned later, and else in the next.
    [Theory]
    [InlineData(West, East, false, 0)]
    [InlineData(East, West, false, 1)]
    [InlineData(West, East, true, 1)]
    public void AnAimIsSeenOverTheBorder(int first, int then, bool isLate, int late)
    {
        var world = OverTheBorder();
        world.Order = [first, then];
        world.IsLate = _ => isLate;
        world.Run(1);
        var at = world[West].SaveOf(One)!.State;
        world[West].Update(One, new PlayerState(1, at));
        world[West].Update(One, new PlayerState(2, at));
        var pressed = world.Turn + 1;
        world[West].Press(One, Heavy, 1, pressed);
        for (var turn = pressed; turn < pressed + Aim + 4; turn++)
        {
            world.Run(1);
            Assert.All(world[West].CopiesFor(East), c => Assert.False(c.AimsAtYou));
            Assert.Equal((IsOn(0) ? pressed + Aim : 0, false), Seen(Three));
            Assert.Equal((IsOn(late) ? pressed + Aim : 0, IsOn(late)), Seen(Two));
            Assert.Equal((IsOn(late) ? pressed + Aim : 0, false), Seen(Four));

            bool IsOn(int after) => turn >= pressed + after && turn < pressed + Aim + after;
        }

        Assert.Single(world.Told);

        (uint GoesAt, bool AtYou) Seen(int player) => world.StateOf(player).Others.Where(o => o.PlayerId == One).Select(o => (o.AimGoesAt, o.AimsAtYou)).Single();
    }

    // He is handed over in the middle of it: those who see him from the side he leaves are told of the same aim until his new server
    // says what became of it, and of nothing else between.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void WhoIsBetweenTwoServersIsStillSeenToAim(uint heldFor)
    {
        var world = OverTheBorder();
        var at = world[West].SaveOf(One)!.State;
        world[West].Update(One, new PlayerState(1, at));
        world[West].Update(One, new PlayerState(2, at));
        var pressed = world.Turn + 1;
        world[West].Press(One, Heavy, 1, pressed);
        world.HeldFor = heldFor;
        world.Run(2);
        world.HandsOver(One);
        for (var turn = pressed + 2; turn < pressed + Aim; turn++)
        {
            world.Run(1);
            var seen = world.StateOf(Three).Others.Single(o => o.PlayerId == One);
            Assert.Equal((pressed + Aim, false), (seen.AimGoesAt, seen.AimsAtYou));
        }

        // The one it is at is told so on the side he leaves too.
        world.Run(2);
        Assert.Equal((0u, East), (world.StateOf(Three).Others.Single(o => o.PlayerId == One).AimGoesAt, world.ServerOf(One)));
        Assert.Single(world.Told);
    }

    [Fact]
    public void TheMarkedOneIsToldSoWhileHeIsBetweenTwoServers()
    {
        var cell = New(default, AtTwo);
        var pressed = TakesAim(cell, Locks(cell, 0), default);
        Assert.NotNull(cell.Release(One));
        cell.Tick(pressed);
        var seen = OtherOf(Turn(cell, pressed + 1), Two, One)!;
        Assert.Equal((pressed + Aim, true, 0, 0, 0), (seen.AimGoesAt, seen.AimsAtYou, seen.LockTarget, seen.LockQuality, seen.WarnPercent));
    }

    // However hot he is, all that is told of him is the same, to the byte, until the shot has gone.
    [Fact]
    public void NobodyIsToldOfHeat()
    {
        Assert.Equal(
            ["PlayerId", "Place", "NoticesYou", "Suit", "Body", "WorkStep", "WorkGoes", "WorkJob", "Hands", "Strolls", "Leaves", "AimGoesAt", "AimsAtYou"],
            typeof(Rarely).GetConstructors().Single(c => c.GetParameters().Length > 1).GetParameters().Select(p => p.Name));

        var (cool, hot) = (All(0), All(8_000));
        Assert.Equal(12, cool.Count);
        Assert.Equal(cool, hot);

        static List<string> All(int heat)
        {
            var cell = New(default, AtTwo, AtThree);
            var turn = Locks(cell, 0);
            var he = cell.Release(One)!;
            cell.Adopt(he with { Fight = he.Fight! with { Heat = heat } });
            var pressed = TakesAim(cell, turn, default);
            var told = new List<string>();
            for (turn = pressed; turn < pressed + Aim; turn++)
            {
                var states = turn == pressed ? cell.Tick(turn) : Turn(cell, turn);
                told.AddRange(states.Where(s => s.PlayerId != One).Select(s => Convert.ToHexString(Codec.Encode(s.Message))));
            }

            Assert.Equal(heat == 0, cell.FighterOf(One)!.Heat == 0);
            return told;
        }
    }

    // What a window is sent of an aim: this once as it begins, and once as it ends.
    [Fact]
    public void ANewsOfAnAimIsTwentyTwoBytesAtMost()
    {
        var began = new Rarely(65_535, 99, 2, 100, 0, Hands: 2, AimGoesAt: 3_000_000_000, AimsAtYou: true);
        var ended = began with { AimGoesAt = 0, AimsAtYou = false };
        Assert.Equal((22, 18), (Codec.Encode(began).Length, Codec.Encode(ended).Length));
    }

    // In the turn after this one player 1, who stands there, begins to take aim. It has been run, and not shown yet.
    private static uint TakesAim(Cell cell, uint turn, State at)
    {
        cell.Update(One, new PlayerState(1, at));
        cell.Update(One, new PlayerState(2, at));
        cell.Press(One, Heavy, 1, turn + 1);
        Assert.Contains(cell.RunFight(turn + 1), e => e.Kind == FightEventKind.Began);
        return turn + 1;
    }

    private static IReadOnlyList<(int PlayerId, WorldState Message)> Turn(Cell cell, uint turn)
    {
        cell.RunFight(turn);
        return cell.Tick(turn);
    }

    private static Other? OtherOf(IReadOnlyList<(int PlayerId, WorldState Message)> states, int receiver, int who) =>
        states.Single(s => s.PlayerId == receiver).Message.Others.SingleOrDefault(o => o.PlayerId == who);

    private static (uint GoesAt, bool AtYou) AimOf(IReadOnlyList<(int PlayerId, WorldState Message)> states, int receiver, int who) =>
        OtherOf(states, receiver, who) is { } other ? (other.AimGoesAt, other.AimsAtYou) : throw new InvalidOperationException($"{receiver} is not shown {who}");
}

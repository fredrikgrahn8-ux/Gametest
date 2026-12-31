using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;
using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Fights;

// Who is told that somebody takes aim, and until when: whoever sees him, for as long as he does. Only the one he has marked is told that
// it is at them, and he is told it from beyond where he sees too, for a heavy shot is never fired without a warning. The tests' own aim is of 6 turns.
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

    // He marks another in the middle of it. That one is warned from then on for the whole of an aim, with the words that it is at them, and the first
    // no longer: they see him take aim at somebody else, as whoever stands beside does.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(Aim)]
    public void WhoIsMarkedInTheMiddleIsWarnedForTheWholeAim(uint after)
    {
        var cell = New(default, AtTwo, AtThree);
        cell.Join(Four, new(2_000, 2_000, 0), "abc");
        var pressed = TakesAim(cell, Locks(cell, 0), default);
        var states = cell.Tick(pressed);
        for (var turn = pressed + 1; turn < pressed + after; turn++)
        {
            states = Turn(cell, turn);
        }

        Assert.Equal([(pressed + Aim, true), (pressed + Aim, false), (pressed + Aim, false)], new[] { Two, Three, Four }.Select(p => AimOf(states, p, One)));
        Assert.Equal(Three, cell.Mark(One, cell.Turn, Three));
        var goes = pressed + after + Aim;
        for (var turn = pressed + after; turn < goes; turn++)
        {
            states = Turn(cell, turn);
            Assert.Equal([(goes, false), (goes, true), (goes, false)], new[] { Two, Three, Four }.Select(p => AimOf(states, p, One)));
            Assert.Empty(cell.ShotsToTell());
        }

        states = Turn(cell, goes);
        Assert.Equal([(0u, false), (0u, false), (0u, false)], new[] { Two, Three, Four }.Select(p => AimOf(states, p, One)));
        Assert.All(cell.ShotsToTell().SelectMany(t => t.Message.Shots), s => Assert.Equal(Three, s.Target));
        Assert.NotEmpty(cell.ShotsToTell());
    }

    // Esc, and the same one marked again as late as can be: he was told that it ended, so he is told the whole of it anew, and is hit after that.
    [Theory]
    [InlineData(1)]
    [InlineData(Aim - 1)]
    public void WhoIsLetGoOfAndMarkedAgainIsWarnedForTheWholeAim(uint after)
    {
        var cell = New(default, AtTwo);
        var pressed = TakesAim(cell, Locks(cell, 0), default);
        Assert.Equal((pressed + Aim, true), AimOf(cell.Tick(pressed), Two, One));
        Assert.True(cell.ClearMark(One));
        var turn = pressed + 1;
        for (; turn <= pressed + after; turn++)
        {
            Assert.Equal((pressed + Aim, false), AimOf(Turn(cell, turn), Two, One));
        }

        Assert.Equal(Two, cell.Mark(One, cell.Turn, Two));
        var goes = turn + Aim;
        for (; turn < goes; turn++)
        {
            Assert.Equal((goes, true), AimOf(Turn(cell, turn), Two, One));
            Assert.Empty(cell.ShotsToTell());
        }

        Assert.Equal((0u, false), AimOf(Turn(cell, turn), Two, One));
        Assert.Contains(cell.ShotsToTell(), t => t.PlayerId == Two && t.Message.Shots.Any(s => s.Target == Two));
    }

    // From beyond where he sees he is told of the aim that is at him alone, so to him it ends: the shooter is not there any more.
    [Fact]
    public void WhoWasWarnedFromAfarIsToldThatItEnds()
    {
        var (two, three) = (new State(9_000, 0, 0), new State(9_000, 1_000, 0));
        var cell = new Cell { Fight = World(Ours) };
        Place(cell, default, two, three);
        cell.Join(Four, new(1_000, 0, 0), "abc");
        var turn = Run(cell, 1, Seen);
        Runs(n => cell.Update(Two, n), two, () => turn = Run(cell, turn + 1));
        Assert.Equal(Two, cell.Mark(One, turn, Two));
        cell.Update(Two, new PlayerState(20, two));
        turn = Run(cell, turn + 1, 2);
        var pressed = TakesAim(cell, turn, default);
        Assert.Equal((pressed + Aim, true), AimOf(cell.Tick(pressed), Two, One));
        Assert.Equal(Four, cell.Mark(One, cell.Turn, Four));
        var states = Turn(cell, pressed + 1);
        Assert.Null(OtherOf(states, Two, One));
        Assert.Equal((pressed + 1 + Aim, true), AimOf(states, Four, One));
    }

    // He puts his hands to work in the middle of it: whoever is aimed at is warned no longer from that turn on, and sees what he does instead.
    [Fact]
    public void WhoIsAimedAtIsToldNoMoreWhenTheHandsAreAtWork()
    {
        var at = new State(Silo.XCm - 200, Silo.ZCm, 0);
        var cell = Place(new Cell { Fight = World(Ours), Silo = true }, at, at with { XCm = at.XCm - 2_000 }, at with { ZCm = at.ZCm + 2_000 });
        var pressed = TakesAim(cell, Locks(cell, 0), at);
        cell.Tick(pressed);
        var states = Turn(cell, pressed + 1);
        Assert.Equal([(pressed + Aim, true), (pressed + Aim, false)], new[] { AimOf(states, Two, One), AimOf(states, Three, One) });

        for (var turn = pressed + 2; turn < pressed + Aim + 3; turn++)
        {
            Assert.Equal(UpdateResult.Updated, cell.Update(One, PlayerState.Of(turn + 3, at, false, true, (byte)WorkWay.Fast)));
            states = Turn(cell, turn);
            Assert.Equal([(0u, false), (0u, false)], new[] { AimOf(states, Two, One), AimOf(states, Three, One) });
            Assert.Equal((byte)HandsHold.Nothing, OtherOf(states, Two, One)!.Hands);
            Assert.Empty(cell.ShotsToTell());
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

    // One who stands still is seen to 80 m on a clear day and to 40 in rain, and hits to 100. Whoever he aims at is told of him all the same, whatever
    // the helmet warns of; and that he aims is all: what else he does is told as little as before, and another who stands there is told nothing.
    [Theory]
    [InlineData(90, Weather.Clear, true)]
    [InlineData(99, Weather.Clear, true)]
    [InlineData(50, Weather.Rain, true)]
    [InlineData(50, Weather.Fog, true)]
    [InlineData(90, Weather.Clear, false)]
    [InlineData(50, Weather.Rain, false)]
    public void WhoIsAimedAtIsToldFromBeyondWhereHeSees(int metres, Weather weather, bool warnsOfLock)
    {
        var (two, beside) = (new State(metres * 100, 0, 0), new State(metres * 100, 1_000, 0));
        var cell = new Cell { Fight = World(Ours) };
        cell.SetDay(ClearDayBut(weather), Origin);
        var turn = MarksFromAfar(cell, default, two, beside, warnsOfLock ? FullOnStill : 2);
        var before = OtherOf(cell.Tick(turn), Two, One);
        Assert.Equal((warnsOfLock, 0u), (before is not null, before?.AimGoesAt ?? 0));
        var pressed = TakesAim(cell, turn, default);
        for (turn = pressed; turn < pressed + Aim; turn++)
        {
            var states = turn == pressed ? cell.Tick(turn) : Turn(cell, turn);
            var him = OtherOf(states, Two, One);
            Assert.NotNull(him);
            Assert.Equal((pressed + Aim, true, default), (him.AimGoesAt, him.AimsAtYou, him.State));
            Assert.Equal(warnsOfLock, him.WarnPercent > 0);
            Assert.Equal(((byte)HandsHold.NotTold, (byte)0, false, (byte)0, false), (him.Hands, him.WorkStep, him.WorkGoes, him.WorkJob, him.Leaves));
            Assert.Null(OtherOf(states, Three, One));
        }

        var after = OtherOf(Turn(cell, turn), Two, One);
        Assert.Equal((0u, false), (after?.AimGoesAt ?? 0, after?.AimsAtYou ?? false));
        Assert.Contains(cell.ShotsToTell(), t => t.PlayerId == Two);
    }

    // What is told is what comes: it is asked of the rule that the shot asks. Something solid between them stops the shot, and so does the land, and he is
    // told of nothing, as from near by. Past the corner that he stands at he is seen and hit, and so he is warned for the whole of the aim.
    [Theory]
    [InlineData("K1", false)]
    [InlineData("land", false)]
    [InlineData("K1's corner", true)]
    public void WhoIsAimedAtBehindSomethingIsToldWhenTheShotGetsThere(string what, bool gets)
    {
        var (one, two) = what switch
        {
            "land" => BehindARise(),
            "K1" => (By(Middle(what), -4_500, 0), By(Middle(what), 4_500, 0)),
            _ => (By(Middle("K1"), 1_500, -800), By(Middle("K1"), -460, -160)),
        };
        var open = gets ? By(two, 0, -740) : By(one, 0, -2_000);
        var cell = new Cell(what == "land" ? Ground.SmallWorld : null) { Fight = World(Ours), Car = what != "land" };
        cell.Join(One, one, "abc");
        cell.Join(Two, open, "abc");
        var turn = Locks(cell, 0);
        var number = 1u;
        for (var share = 1; share <= 250; share++)
        {
            var at = new State(open.XCm + ((two.XCm - open.XCm) * share / 250), open.ZCm + ((two.ZCm - open.ZCm) * share / 250), 0);
            Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(number++, at)));
            turn = Run(cell, turn + 1);
        }

        cell.Update(Two, new PlayerState(number, two));
        turn = Run(cell, turn + 1, FullOnStill);
        var pressed = TakesAim(cell, turn, one);
        for (turn = pressed; turn < pressed + Aim; turn++)
        {
            var him = OtherOf(turn == pressed ? cell.Tick(turn) : Turn(cell, turn), Two, One);
            Assert.Equal((gets ? pressed + Aim : 0, gets), (him?.AimGoesAt ?? 0, him?.AimsAtYou ?? false));
            Assert.True(!gets || (him!.State == one && him.Hands != (byte)HandsHold.NotTold), $"{him}");
            Assert.Empty(cell.ShotsToTell());
        }

        var harm = cell.FighterOf(Two)!.SuitTenths;
        Turn(cell, turn);
        Assert.Equal(gets, cell.ShotsToTell().Any(t => t.PlayerId == Two));
        Assert.Equal(gets, cell.FighterOf(Two)!.SuitTenths < harm);
    }

    // And so when the two stand on servers of their own: his own tells him of nothing, and the other's shot does not get over the rise.
    [Theory]
    [InlineData(West, East, 0)]
    [InlineData(East, West, 1)]
    public void WhoIsAimedAtOverARiseAndTheBorderIsNeitherToldNorHit(int first, int then, int late)
    {
        var (one, two) = BehindARise();
        var open = By(one, 0, -2_000);
        var world = new TwoServers(Ours, () => new Cell(Ground.SmallWorld) { Fight = new(Ours, TwoServers.Seed, "{}") }) { AllAreNear = true, Order = [first, then] };
        world[West].Join(One, one, "abc");
        world[East].Join(Two, open, "abc");
        world.Run(Seen);
        Assert.Equal(Two, world[West].Mark(One, world.Turn, Two));
        for (var share = 1; share <= 250; share++)
        {
            var at = new State(open.XCm + ((two.XCm - open.XCm) * share / 250), open.ZCm + ((two.ZCm - open.ZCm) * share / 250), 0);
            Assert.Equal(UpdateResult.Updated, world[East].Update(Two, new PlayerState((uint)share, at)));
            world.Run(1);
        }

        world[East].Update(Two, new PlayerState(251, two));
        world.Run(FullOnStill);
        world[West].Update(One, new PlayerState(1, one));
        world[West].Update(One, new PlayerState(2, one));
        var pressed = world.Turn + 1;
        world[West].Press(One, Heavy, 1, pressed);
        for (var turn = pressed; turn < pressed + Aim + late; turn++)
        {
            world.Run(1);
            Assert.Equal(turn < pressed + Aim ? pressed + Aim : 0, world[West].FighterOf(One)!.GoesAt);
            var him = world.StateOf(Two).Others.SingleOrDefault(o => o.PlayerId == One);
            Assert.Equal((0u, false), (him?.AimGoesAt ?? 0, him?.AimsAtYou ?? false));
        }

        world.Run(2);
        Assert.Empty(world.Told);
        Assert.Equal(Ours.SuitTenths, world[East].FighterOf(Two)!.SuitTenths);
    }

    // On the other side of a border it is his own server that tells him, of one it only has a copy of.
    [Theory]
    [InlineData(West, East, 0, true)]
    [InlineData(East, West, 1, true)]
    [InlineData(West, East, 0, false)]
    [InlineData(East, West, 1, false)]
    public void WhoIsAimedAtFromAfarOverTheBorderIsToldToo(int first, int then, int late, bool warnsOfLock)
    {
        var (one, two) = (new State(-4_500, 0, 0), new State(4_500, 0, 0));
        var world = new TwoServers(Ours) { AllAreNear = true, Order = [first, then] };
        world[West].Join(One, one, "abc");
        world[East].Join(Two, two, "abc");
        world[East].Join(Four, By(two, 0, 1_000), "abc");
        world.Run(Seen);
        Runs(n => world[East].Update(Two, n), two, () => world.Run(1));
        Assert.Equal(Two, world[West].Mark(One, world.Turn));
        world[East].Update(Two, new PlayerState(20, two));
        world.Run(warnsOfLock ? FullOnStill : 2);
        world[West].Update(One, new PlayerState(1, one));
        world[West].Update(One, new PlayerState(2, one));
        var pressed = world.Turn + 1;
        world[West].Press(One, Heavy, 1, pressed);
        for (var turn = pressed; turn < pressed + Aim + 3; turn++)
        {
            world.Run(1);
            var isOn = turn >= pressed + late && turn < pressed + Aim + late;
            var him = SeenBy(Two);
            Assert.Equal((isOn ? pressed + Aim : 0, isOn), (him?.AimGoesAt ?? 0, him?.AimsAtYou ?? false));
            Assert.True(!isOn || (him!.State == one && him.Hands == (byte)HandsHold.NotTold && him.WarnPercent > 0 == warnsOfLock), $"{him}");
            Assert.Equal((0u, false), (SeenBy(Four)?.AimGoesAt ?? 0, SeenBy(Four)?.AimsAtYou ?? false));
        }

        Assert.Single(world.Told);

        Other? SeenBy(int player) => world.StateOf(player).Others.SingleOrDefault(o => o.PlayerId == One);
    }

    // He comes to the window as anybody does who is new there, with his place in the same turn.
    [Fact]
    public void WhoWasNotShownIsThereInTheWindowWhenHeTakesAim()
    {
        var two = new State(9_000, 0, 0);
        var cell = new Cell { Fight = World(Ours) };
        var turn = MarksFromAfar(cell, default, two, new State(9_000, 1_000, 0), 2);
        var (outbox, view, grid) = (new Outbox(Two), new View(Two), new Neighbourhood([(One, default), (Two, two), (Three, new State(9_000, 1_000, 0))]));
        Assert.DoesNotContain(InTheWindow(cell.Tick(turn)), o => o.PlayerId == One);
        var pressed = TakesAim(cell, turn, default);
        for (turn = pressed; turn < pressed + Aim; turn++)
        {
            var him = InTheWindow(turn == pressed ? cell.Tick(turn) : Turn(cell, turn)).Single(o => o.PlayerId == One);
            Assert.Equal((pressed + Aim, true, default), (him.AimGoesAt, him.AimsAtYou, him.State));
        }

        Assert.DoesNotContain(InTheWindow(Turn(cell, turn)), o => o is { PlayerId: One, AimsAtYou: true });

        IReadOnlyList<Other> InTheWindow(IReadOnlyList<(int PlayerId, WorldState Message)> states)
        {
            WorldState? shown = null;
            foreach (var (_, message) in outbox.Next(states.Single(s => s.PlayerId == Two).Message, two, grid))
            {
                shown = view.Take(Codec.Decode(Codec.Encode(message)))?.Snapshot ?? shown;
            }

            return shown!.Others;
        }
    }

    private const long Origin = 1_766_000_000_000;

    private static WorldClock ClearDayBut(Weather weather) => new(Origin, DayClock.Parse("14:00"), true, weather, false);

    // Player 1 at one place and the two others at theirs, too far off for him to see one who stands: he marks player 2 while he runs. So many turns after it they all stand still.
    private static uint MarksFromAfar(Cell cell, State one, State two, State three, int turns)
    {
        Place(cell, one, two, three);
        var turn = Run(cell, 1, Seen);
        Runs(n => cell.Update(Two, n), two, () => turn = Run(cell, turn + 1));
        Assert.Equal(Two, cell.Mark(One, turn));
        cell.Update(Two, new PlayerState(20, two));
        return Run(cell, turn + 1, turns);
    }

    // To and fro, and back where it began.
    private static void Runs(Func<PlayerState, UpdateResult> says, State from, Action turn)
    {
        for (var i = 1u; i <= 10; i++)
        {
            Assert.Equal(UpdateResult.Updated, says(new PlayerState(i, By(from, 0, i % 2 == 0 ? 0 : 50))));
            turn();
        }
    }

    // Two places less than 90 m apart in the small world that do not see each other over the land.
    private static (State One, State Two) BehindARise()
    {
        for (var x = -200_000; x < 200_000; x += 2_500)
        {
            for (var z = -200_000; z < 200_000; z += 2_500)
            {
                if (!Sightline.Clear(Ground.SmallWorld, x, z, x + 8_800, z) && Sightline.Clear(Ground.SmallWorld, x, z, x, z - 2_000))
                {
                    return (new(x, z, 0), new(x + 8_800, z, 0));
                }
            }
        }

        throw new InvalidOperationException("the small world is flat");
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

    // He is long on his way in the middle of it, so his burst goes three turns late on the other side, and it is told late to one who is
    // himself on his way then: of each it is drawn and heard, once and whole.
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 5)]
    [InlineData(true, 5)]
    public void ABurstThatGoesLateAndIsToldLateIsSeenAndHeardOnce(bool isLate, uint heldFor)
    {
        var world = OverTheBorder();
        world.IsLate = _ => isLate;
        world.Run(1);
        var at = world[West].SaveOf(One)!.State;
        world[West].Update(One, new PlayerState(1, at));
        world[West].Update(One, new PlayerState(2, at));
        var goesAt = world.Turn + 1 + Aim;
        world[West].Press(One, Heavy, 1, world.Turn + 1);
        world.Run(1);
        world.HeldFor = Aim + 2 - (isLate ? 1u : 0);
        world.HandsOver(One);
        world.Run((int)Aim + 2);
        Assert.Empty(world.Told);
        world.HeldFor = heldFor;
        if (heldFor > 0)
        {
            world.HandsOver(Three);
        }

        world.Run(20);
        Assert.Equal(goesAt + AimTold.LetGoAfterTurns, Assert.Single(world.Told).Shot.Turn);
        var latest = 0;
        foreach (var player in Enumerable.Range(One, 4))
        {
            var told = Assert.Single(world.SeenBy, s => s.Player == player);
            Assert.Equal((player, One, Two, Heavy), (player, told.Shot.Shooter, told.Shot.Target, told.Shot.Ability));
            latest = Math.Max(latest, told.Shot.Ago);
            var (shots, ear) = (new ShotsShown(), new FightHeard());
            BodySeen[] bodies = [.. Enumerable.Range(One, 4).Select(id => new BodySeen(id, BodyState.Healthy, id == player ? null : new SoundPlace(10, id)))];
            var (drawn, heard) = (new HashSet<long>(), new HashSet<(int Id, int Rounds)>());
            for (var ms = 0; ms < 3_000; ms += 16)
            {
                if (ms == 160)
                {
                    shots.Take(new(told.Turn, [told.Shot]), player, ms);
                }

                drawn.UnionWith(shots.Now(ms).Where(s => s.Fires && s.Ability == FightAbility.CoveringFire).Select(s => s.Number));
                heard.UnionWith(ear.Look(new SoundSeen(), shots.Now(ms), bodies, player, ShotSounds.Weapon, ms).Fires.Select(f => (f.Id, f.Rounds)));
            }

            Assert.Single(drawn);
            Assert.Equal([ShotsShown.MostRounds], heard.Select(h => h.Rounds));
        }

        Assert.True(heldFor == 0 || latest >= 5, $"told at most {latest} turns late");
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

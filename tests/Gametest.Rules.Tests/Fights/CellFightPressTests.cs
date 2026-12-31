using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// A press in the cell, from the message to its answer: it goes, waits a little, or is refused, and the one who pressed is told which
// in the turn it is decided. The figures are the tests' own (OurFight): a pause of 10 turns, and a press is kept for 4.
public partial class CellFightPressTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;
    private const int One = 1;
    private const int Two = 2;
    private const int Three = 3;
    private const uint Pause = 10;
    private const uint Kept = 4;

    // So many turns one who presses at a run has, to be seen to run no more, and one who takes aim to be seen to stand.
    private const uint Stops = 3;

    // A lock on one who stands still and has not fired is full after so many turns.
    private const uint FullOnStill = 50;

    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json);

    // Half a metre outside the town's edge, and half a metre inside it.
    private static readonly State Outside = new(Outpost.XCm + Outpost.RadiusCm + 50, Outpost.ZCm, 0);
    private static readonly State Inside = Outside with { XCm = Outside.XCm - 100 };

    // At the silo's west side, within reach of it.
    private static readonly State AtIt = new(Silo.XCm - 200, Silo.ZCm, 0);

    [Fact]
    public void APressIsAnsweredInTheTurnItGoes()
    {
        var (cell, turn) = Locked();
        cell.Press(One, Burst, 7, ++turn);
        cell.Press(Two, Burst, 200, turn);

        var went = Assert.Single(cell.RunFight(turn));
        Assert.Equal((FightEventKind.Went, One, turn), (went.Kind, went.Who, went.Turn));
        Assert.Equal([(One, Went(7)), (Two, No(200, FightRefusal.NobodyMarked))], cell.AnswersToTell().OrderBy(a => a.PlayerId));
        Assert.True(cell.Tick(turn).Single(s => s.PlayerId == Two).Message.You!.Suit < 100, "he is hit, and it is not seen in the turn of the answer");

        Assert.Empty(Run(cell, turn, 1));
    }

    [Fact]
    public void APressHalfASecondEarlyGoesWhenItCan()
    {
        var (cell, turn) = Locked();
        var fired = turn + 1;
        Assert.Equal([(One, Went(1))], Presses(cell, fired, One, 1));
        Run(cell, fired, Pause - Kept - 1);

        cell.Press(One, Burst, 2, fired + Pause - Kept);
        for (var early = fired + Pause - Kept; early < fired + Pause; early++)
        {
            Assert.Empty(Turn(cell, early));
        }

        Assert.Equal([(One, Went(2))], Turn(cell, fired + Pause));
        Assert.Equal((fired + Pause, fired + (2 * Pause)), (ShotTurnOf(cell, One), cell.FighterOf(One)!.ActsFrom));

        // A turn earlier than that it is refused at once, and nothing goes off later.
        fired += Pause;
        Run(cell, fired, Pause - Kept - 2);
        Assert.Equal([(One, No(3, FightRefusal.Pause, Kept + 1))], Presses(cell, fired + Pause - Kept - 1, One, 3));
        Assert.Empty(Run(cell, fired + Pause - Kept - 1, 2 * Pause));
        Assert.Equal(fired, ShotTurnOf(cell, One));
    }

    // The ability's own recovery is waited for as the pause is, and the later of the two counts.
    [Fact]
    public void ARecoveryIsWaitedForAsThePauseIs()
    {
        const uint recovers = Pause + 3;
        var (cell, turn) = Locked(Ours with { Abilities = Abilities(burst => burst with { RecoveryTurns = (int)recovers }) });
        var fired = turn + 1;
        Assert.Equal([(One, Went(1, recovers))], Presses(cell, fired, One, 1));
        Run(cell, fired, recovers - Kept - 2);

        // The pause is over within the time, and the recovery is not.
        Assert.Equal([(One, No(2, FightRefusal.Pause, Kept + 1))], Presses(cell, fired + recovers - Kept - 1, One, 2));

        cell.Press(One, Burst, 3, fired + recovers - Kept);
        Assert.Empty(Run(cell, fired + recovers - Kept - 1, Kept));
        Assert.Equal([(One, Went(3, recovers))], Turn(cell, fired + recovers));
    }

    // What waits goes in the first turn that is run, if that comes in time. After a longer stall the one who pressed has given it up.
    [Theory]
    [InlineData(Pause, true)]
    [InlineData(Pause + 1, false)]
    public void AfterALongStallNothingGoesOff(uint next, bool goes)
    {
        var (cell, turn) = Locked();
        var fired = turn + 1;
        Presses(cell, fired, One, 1);
        Run(cell, fired, Pause - Kept - 1);
        Assert.Empty(Presses(cell, fired + Pause - Kept, One, 2));

        Assert.Equal([(One, goes ? Went(2) : No(2, FightRefusal.Pause))], Turn(cell, fired + next));
        Assert.Empty(Run(cell, fired + next, Pause));
        Assert.Equal(goes ? fired + next : fired, ShotTurnOf(cell, One));
    }

    [Theory]
    [InlineData("runs", Burst, FightRefusal.Runs)]
    [InlineData("nobody marked", Burst, FightRefusal.NobodyMarked)]
    [InlineData("down", Burst, FightRefusal.Down)]
    [InlineData("nobody marked", Heavy, FightRefusal.NobodyMarked)]
    [InlineData("down", Heavy, FightRefusal.Down)]
    [InlineData("ready", (byte)0, FightRefusal.NoSuchAbility)]
    [InlineData("ready", (byte)FightAbility.CoolingPulse, FightRefusal.NoSuchAbility)]
    [InlineData("ready", (byte)200, FightRefusal.NoSuchAbility)]
    public void ARefusedPressSaysWhy(string he, byte ability, FightRefusal why)
    {
        var (cell, turn) = Locked();
        turn++;
        if (he == "runs")
        {
            Runs(cell);
        }
        else if (he == "nobody marked")
        {
            Assert.True(cell.ClearMark(One));
        }
        else if (he == "down")
        {
            Fells(cell, turn, One);
            turn++;
        }

        cell.Press(One, ability, 9, turn);
        for (var stop = he == "runs" ? turn + Stops : turn; turn < stop; turn++)
        {
            Assert.Empty(Turn(cell, turn)); // he may be about to stop
        }

        Assert.Empty(cell.RunFight(turn));
        Assert.Equal([(One, No(9, why))], cell.AnswersToTell());

        cell.Tick(turn);
        Assert.Empty(Run(cell, turn, Kept + 1));
        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    // He stops running and fires in the same movement. What the server was sent last is older than the press and shows a run still, so
    // the press waits for the states that show him as he is.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(Stops)]
    public void APressAsOneStopsRunningGoesInTheFirstTurnThatShowsIt(uint shown)
    {
        var (cell, turn) = Locked();
        Runs(cell);
        cell.Press(One, Burst, 7, turn + 1);
        Assert.Empty(Run(cell, turn, shown));

        StopsRunning(cell);
        turn += shown + 1;
        Assert.Equal([(One, Went(7))], Turn(cell, turn));
        Assert.Equal((turn, turn + Pause), (ShotTurnOf(cell, One), cell.FighterOf(One)!.ActsFrom));

        // Once, and of what is pressed beside it nothing is left either.
        Assert.Empty(Run(cell, turn, 2 * Pause));
        Assert.Equal(turn, ShotTurnOf(cell, One));
    }

    // It is no other wait than the one for the pause: it has one place, ends when that ends, and is over at once where nothing is kept.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    [InlineData(20, 3)]
    public void WhoRunsOnWaitsNoLongerThanAPressIsKept(int kept, uint waits)
    {
        var (cell, turn) = Locked(Ours with { PressKeptTurns = kept });
        Runs(cell);
        cell.Press(One, Burst, 1, ++turn);
        cell.Press(One, Burst, 2, turn);
        var answers = Turn(cell, turn).OrderBy(a => a.Answer.Number).ToList();
        Assert.Equal((One, No(2, FightRefusal.Pause)), answers[^1]);
        answers.RemoveAt(answers.Count - 1);
        for (var turns = 0u; turns < waits; turns++)
        {
            Assert.Empty(answers);
            answers = Turn(cell, ++turn);
        }

        Assert.Equal([(One, No(1, FightRefusal.Runs))], answers);
        StopsRunning(cell);
        Assert.Empty(Run(cell, turn, 25));
        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    // The run is over and the pause is not: both are waited for, and together no longer than the pause alone. A press that could not go in
    // that time however soon he stops waits for nothing, and leaves its place.
    [Fact]
    public void TheRunAndThePauseAreWaitedForTogether()
    {
        var (cell, turn) = Locked();
        var fired = turn + 1;
        Presses(cell, fired, One, 1);
        Runs(cell);
        Run(cell, fired, Pause - Kept - 2);
        Assert.Equal([(One, No(2, FightRefusal.Runs, Kept + 1))], Presses(cell, fired + Pause - Kept - 1, One, 2));

        Assert.Empty(Presses(cell, fired + Pause - Kept, One, 3));
        StopsRunning(cell);
        Assert.Empty(Run(cell, fired + Pause - Kept, Kept - 1));
        Assert.Equal([(One, Went(3))], Turn(cell, fired + Pause));
    }

    // What ends a press that waits for the pause ends this one too, and nothing of it goes off when he is seen to have stopped.
    [Theory]
    [InlineData("asks to log out", FightRefusal.Pause)]
    [InlineData("is shot down", FightRefusal.Down)]
    [InlineData("closes the window", FightRefusal.NobodyMarked)]
    [InlineData("opens a new window", null)]
    [InlineData("goes to another server and back", null)]
    [InlineData("leaves, and another comes in", null)]
    public void APressThatWaitsForOneToStopEndsAsAnyOther(string he, FightRefusal? told)
    {
        var (cell, turn) = Locked(logOut: true);
        Runs(cell);
        Assert.Empty(Presses(cell, ++turn, One, 7));
        switch (he)
        {
            case "asks to log out":
                cell.AskLogOut(One, on: true);
                break;
            case "is shot down":
                new FightTurn(Ours, 1).Take(turn, cell.FighterOf(One)!, 99, 90_000, FightAbility.ControlledBurst, []);
                break;
            case "closes the window":
                Assert.True(cell.WindowLeft(One));
                break;
            case "opens a new window":
                Assert.True(cell.WindowBack(One));
                break;
            case "goes to another server and back":
                cell.Adopt(cell.Release(One)!);
                break;
            default:
                cell.Leave(One);
                cell.Join(One, default, "abc");
                Assert.Equal(Two, cell.Mark(One, turn));
                break;
        }

        Assert.Equal(told is { } why ? [(One, No(7, why))] : [], Turn(cell, ++turn));
        if (he is "asks to log out")
        {
            StopsRunning(cell);
        }

        Assert.Empty(Run(cell, turn, Pause));
        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    // He is told how long the key has to be dark also when it is something else that stands in the way.
    [Fact]
    public void ARefusalSaysHowLongThePauseLastsWhateverTheReason()
    {
        var (cell, turn) = Locked();
        Presses(cell, ++turn, One, 1);
        Assert.True(cell.ClearMark(One));

        Assert.Equal([(One, No(2, FightRefusal.NobodyMarked, Pause - 1))], Presses(cell, turn + 1, One, 2));
        cell.Press(One, 3, 3, turn + 2);
        Assert.Equal([(One, No(3, FightRefusal.NoSuchAbility))], Turn(cell, turn + 2));
    }

    [Fact]
    public void AFloodOfPressesIsOnePress()
    {
        const uint pause = 30;
        var (cell, turn) = Locked(Ours with { PauseTurns = (int)pause });
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        var end = turn + 20;
        var answers = new List<(int PlayerId, PressAnswer Answer)>();
        var others = new List<PressAnswer>();
        var shots = 0;
        long took = 0;
        while (turn++ < end)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var press = 0; press < 1_000; press++)
            {
                cell.Press(One, Burst, (byte)press, turn);
            }

            took += GC.GetAllocatedBytesForCurrentThread() - before;
            cell.Press(Two, Burst, (byte)turn, turn);
            shots += cell.RunFight(turn).Count(e => e is { Kind: FightEventKind.Went, Who: One });
            var his = cell.AnswersToTell().Where(a => a.PlayerId == One).ToList();
            Assert.Equal(4, his.Count);
            answers.AddRange(his);
            others.AddRange(cell.AnswersToTell().Where(a => a.PlayerId == Two).Select(a => a.Answer));
            cell.Tick(turn);
        }

        Assert.Equal(1, shots);
        Assert.Equal((One, new PressAnswer(0, 0, (ushort)pause)), Assert.Single(answers, a => a.Answer.Why == 0));
        Assert.All(answers.Where(a => a.Answer.Why != 0), a => Assert.Equal((byte)FightRefusal.Pause, a.Answer.Why));

        // The other one is answered in each turn as if nobody else pressed, and of twenty thousand presses nothing is left.
        Assert.Equal((20, 0), (others.Count, others[0].Why));
        Assert.True(took < 20_000, $"twenty turns of a thousand presses each take {took} bytes");
        Assert.Empty(Run(cell, end, pause));
    }

    // What is pressed beside one that waits is refused with the time that is left when the turn is over, whichever comes first.
    [Fact]
    public void APressBesideOneThatWaitsIsToldThePause()
    {
        var (cell, turn) = Locked();
        cell.Press(One, Burst, 1, ++turn);
        cell.Press(One, Burst, 2, turn);
        Assert.Equal([(One, Went(1)), (One, No(2, FightRefusal.Pause, Pause))], Turn(cell, turn).OrderBy(a => a.Answer.Number));

        // Also when the one that waits goes on waiting, and is answered later.
        Run(cell, turn, Pause - Kept);
        cell.Press(One, Burst, 3, turn + Pause - Kept + 1);
        cell.Press(One, 200, 4, turn + Pause - Kept + 1);
        Assert.Equal([(One, No(4, FightRefusal.NoSuchAbility))], Turn(cell, turn + Pause - Kept + 1));
        Assert.Equal([(One, No(5, FightRefusal.Pause, Kept - 2))], Presses(cell, turn + Pause - Kept + 2, One, 5));
        Assert.Equal([(One, Went(3))], Run(cell, turn + Pause - Kept + 2, Kept - 2));
    }

    // An ability that is not in the game never stands in the way of one that is, however many times it is pressed, and nothing that
    // waits stands in the way of its answer.
    [Theory]
    [InlineData(1, true)]
    [InlineData(1, false)]
    [InlineData(1_000, true)]
    [InlineData(1_000, false)]
    public void AnAbilityThatIsNotOpenTakesNoPlace(int times, bool first)
    {
        var (cell, turn) = Locked();
        turn++;
        if (!first)
        {
            cell.Press(One, Burst, 7, turn);
        }

        for (var press = 0; press < times; press++)
        {
            cell.Press(One, (byte)FightAbility.CoolingPulse, 1, turn);
        }

        if (first)
        {
            cell.Press(One, Burst, 7, turn);
        }

        var answers = Turn(cell, turn);
        Assert.Equal((One, Went(7)), Assert.Single(answers, a => a.Answer.Number == 7));
        Assert.Equal(Math.Min(times, 3), answers.Count(a => a == (One, No(1, FightRefusal.NoSuchAbility))));
        Assert.Equal(Math.Min(times, 3) + 1, answers.Count);
        Assert.Equal(turn, ShotTurnOf(cell, One));
        Assert.Empty(Run(cell, turn, Pause + 1));
    }

    // It is no shot, so the town has nothing to say of it.
    [Fact]
    public void AnAbilityThatIsNotOpenIsToldSoInTownToo()
    {
        var (cell, turn) = AtTheEdge();
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(1, Inside)));
        cell.Press(One, (byte)FightAbility.CoolingPulse, 1, turn + 1);
        Assert.Equal([(One, No(1, FightRefusal.NoSuchAbility))], Turn(cell, turn + 1));
        Assert.Empty(cell.StoppedByTown());
    }

    // The mark is still there when he presses, and goes first of all in the rules' own turn.
    [Fact]
    public void APressRightAfterTheKillIsRefused()
    {
        var (cell, turn) = Locked(Ours with { Abilities = Abilities(burst => burst with { HarmTenths = 9_000 }) });
        cell.Join(Three, new(2_500, 0, 0), "abc");
        Assert.Equal(Two, cell.Mark(Three, cell.Turn));
        turn = Run(cell, turn, FullOnStill, out _);

        Presses(cell, ++turn, One, 1);
        Assert.True(cell.FighterOf(Two)!.IsDown);
        Assert.Equal(Two, cell.FighterOf(Three)!.Marked);

        Assert.Equal([(Three, No(5, FightRefusal.NobodyMarked))], Presses(cell, turn + 1, Three, 5));
        Assert.Equal(0u, ShotTurnOf(cell, Three));
    }

    // He is shot down while his press waits, in the turn before it was to go, and stands up a second later.
    [Fact]
    public void AWaitingPressDiesWithTheFall()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var cell = new Cell { Fight = World(Ours), Car = true, Trial = new(new TrialRules(10, 200), _ => at) };
        cell.Join(One, at, "abc", 1);
        cell.Join(Two, at with { XCm = at.XCm + 500 }, "abc", 2);
        Assert.Equal((Two, One), (cell.Mark(One, cell.Turn), cell.Mark(Two, cell.Turn)));
        var turn = Run(cell, 0, FullOnStill, out _);
        Presses(cell, ++turn, Two, 1);
        Run(cell, turn, Pause - Kept - 1);
        new FightTurn(Ours, 1).Take(turn, cell.FighterOf(Two)!, 99, Ours.SuitTenths + Ours.BodyTenths - 1, FightAbility.ControlledBurst, []);
        Assert.Empty(Presses(cell, turn + Pause - Kept, Two, 2));
        Assert.Equal([(One, Went(1))], Presses(cell, turn + Pause - Kept + 1, One, 1));
        Assert.True(cell.FighterOf(Two)!.IsDown);

        Assert.Equal([(Two, No(2, FightRefusal.Down, Kept - 2))], Turn(cell, turn + Pause - Kept + 2));

        Assert.Empty(Run(cell, turn + Pause - Kept + 2, 40));
        Assert.False(cell.FighterOf(Two)!.IsDown, "he never stood up, so this says nothing");
        Assert.Equal(turn, ShotTurnOf(cell, Two));
    }

    [Theory]
    [InlineData("goes")]
    [InlineData("is refused")]
    [InlineData("is no ability")]
    public void APressBreaksAnAskedLogOut(string press)
    {
        var (cell, turn) = Locked(logOut: true);
        if (press == "is refused")
        {
            Assert.True(cell.ClearMark(One));
        }

        cell.AskLogOut(One, on: true);
        var leaves = LeavesAt(cell);
        Assert.Equal([One], cell.Leaving(leaves));

        cell.Press(One, press == "is no ability" ? (byte)200 : Burst, 2, turn + 1);
        Assert.Empty(cell.Leaving(leaves));
        Assert.Contains(Turn(cell, turn + 1), a => a.Answer.Number == 2 && (a.Answer.Why == 0) == (press == "goes"));
    }

    // Whoever asks to log out has let go of what he pressed before: nothing goes off while the clock counts.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AskingToLogOutDropsAPressThatWaits(bool inTheSameTurn)
    {
        var (cell, turn) = Locked(logOut: true);
        var fired = turn + 1;
        Presses(cell, fired, One, 1);
        turn = Run(cell, fired, Pause - Kept, out _);
        cell.Press(One, Burst, 2, turn + 1);
        if (!inTheSameTurn)
        {
            Assert.Empty(Turn(cell, ++turn));
        }

        cell.AskLogOut(One, on: true);
        Assert.Equal([One], cell.Leaving(LeavesAt(cell)));

        Assert.Equal([(One, No(2, FightRefusal.Pause, fired + Pause - turn - 1))], Turn(cell, turn + 1));
        Assert.Empty(Run(cell, turn + 1, Pause));
        Assert.Equal(fired, ShotTurnOf(cell, One));

        // One that asks for nothing new drops nothing: to stay, or to log out while the clock counts.
        cell.AskLogOut(One, on: false);
        cell.Press(One, Burst, 3, turn + Pause + 2);
        cell.AskLogOut(One, on: false);
        Assert.Equal([(One, Went(3))], Turn(cell, turn + Pause + 2));
    }

    // However often he asks and presses in one turn, he is answered as few times as for any other flood.
    [Fact]
    public void AskingAndPressingInTurnIsAFloodToo()
    {
        var (cell, turn) = Locked(logOut: true);
        for (byte press = 1; press <= 100; press++)
        {
            cell.Press(One, Burst, press, turn + 1);
            cell.AskLogOut(One, on: true);
        }

        Assert.Equal([1, 2, 3], Turn(cell, turn + 1).Select(a => (int)a.Answer.Number));
        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    [Fact]
    public void APressInAnotherWorldIsIgnored()
    {
        var cell = new Cell { LogOut = true };
        cell.Join(One, default, "abc");
        cell.Join(Two, new(2_000, 0, 0), "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        var turn = Run(cell, 0, FullOnStill, out _);
        cell.AskLogOut(One, on: true);
        var leaves = LeavesAt(cell);

        cell.Press(One, Burst, 1, turn + 1);
        Assert.Empty(cell.RunFight(turn + 1));
        Assert.Empty(cell.AnswersToTell());
        Assert.Empty(cell.StoppedByTown());
        cell.Tick(turn + 1);
        Assert.Equal([One], cell.Leaving(leaves));
        Assert.Equal((100, 0u), (cell.Copies.Single(c => c.PlayerId == Two).Suit, ShotTurnOf(cell, One)));
    }

    // He may not shoot yet, and his press is not kept either: he is told how long it is.
    [Fact]
    public void WhoHasJustComeBackIsAnsweredThePause()
    {
        var (cell, turn) = Locked(logOut: true);
        cell.Join(Three, new(1_000, 0, 0), "abc", returns: true, turn: turn);
        Assert.Equal(One, cell.Mark(Three, cell.Turn));
        var back = turn + (LogOut.BackSeconds * 10);

        Assert.Equal([(Three, No(1, FightRefusal.Pause, back - turn - 1))], Presses(cell, turn + 1, Three, 1));
        cell.Press(Three, 200, 2, turn + 2);
        Assert.Equal([(Three, No(2, FightRefusal.NoSuchAbility))], Turn(cell, turn + 2));
        turn = Run(cell, turn + 2, back - turn - 4, out _);

        Assert.Equal([(Three, No(3, FightRefusal.Pause, 1))], Presses(cell, turn + 1, Three, 3));
        Assert.Equal([(Three, Went(4))], Presses(cell, turn + 2, Three, 4));
        Assert.Equal(back, turn + 2);
    }

    // It is the first thing that stands in his way, whatever else does.
    [Theory]
    [InlineData("has marked nobody")]
    [InlineData("runs")]
    [InlineData("lies there")]
    [InlineData("stands in town")]
    public void WhoHasJustComeBackIsToldSoBeforeAnythingElse(string he)
    {
        var cell = new Cell { Fight = World(Ours), LogOut = true, Outpost = he == "stands in town" };
        cell.Join(One, he == "stands in town" ? Inside : default, "abc", condition: he == "lies there" ? new(0, BodyState.Downed) : null, returns: true);
        if (he == "runs")
        {
            Runs(cell);
        }

        cell.Press(One, Burst, 1, 1);
        Assert.Equal([(One, No(1, FightRefusal.Pause, (LogOut.BackSeconds * 10) - 1))], Turn(cell, 1));
        Assert.Empty(cell.StoppedByTown());
    }

    // The one who presses in town, the one whose press waits as he walks in, and the one whose target walks in just then.
    [Theory]
    [InlineData("stands there")]
    [InlineData("walks in while it waits")]
    [InlineData("fires at one who walks in")]
    public void InTownNothingGoesAndTheTownIsNamed(string he)
    {
        var (cell, turn) = AtTheEdge();
        var fired = 0u;
        if (he == "walks in while it waits")
        {
            fired = ++turn;
            Presses(cell, fired, One, 1);
            Run(cell, fired, Pause - Kept - 1);
            turn += Pause - Kept;
            Assert.Empty(Presses(cell, turn, One, 2));
            Assert.Empty(cell.StoppedByTown());
        }

        var (who, at) = he == "fires at one who walks in" ? (Two, Inside with { ZCm = Inside.ZCm + 500 }) : (One, Inside);
        Assert.Equal(UpdateResult.Updated, cell.Update(who, new PlayerState(1, at)));
        if (he != "walks in while it waits")
        {
            cell.Press(One, Burst, 2, turn + 1);
        }

        Assert.Empty(cell.RunFight(turn + 1));
        Assert.Equal([(One, No(2, FightRefusal.NobodyMarked, he == "walks in while it waits" ? Kept - 1 : 0))], cell.AnswersToTell());
        Assert.Equal([One], cell.StoppedByTown());
        cell.Tick(turn + 1);

        Assert.Empty(Turn(cell, turn + 2));
        Assert.Empty(cell.StoppedByTown());
        Assert.Equal(fired, ShotTurnOf(cell, One));
    }

    [Fact]
    public void NobodyIsLookedUpToAskAboutTheTown()
    {
        var (cell, _) = AtTheEdge();
        Assert.Equal(Two, cell.FighterOf(One)!.Marked);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var ask = 0; ask < 10_000; ask++)
        {
            Assert.False(cell.BarredFromShooting(One));
        }

        var took = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(took < 100_000, $"ten thousand presses take {took} bytes: somebody is looked up for each");

        // Where he stands himself is asked of the place he has now.
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(1, Inside)));
        Assert.True(cell.BarredFromShooting(One));
        Assert.False(cell.BarredFromShooting(Two));
        Assert.False(cell.BarredFromShooting(9));
    }

    // He holds the work and goes on holding it: he is told so when he has had the time to be seen to let go, and nothing goes off later.
    [Fact]
    public void NothingIsFiredWithWorkHeld()
    {
        var (cell, turn) = AtTheSilo();
        Assert.Empty(Works(cell, ++turn, holds: true));

        cell.Press(One, Burst, 7, ++turn);
        for (var stop = turn + Stops; turn < stop; turn++)
        {
            Assert.Empty(Works(cell, turn, holds: true));
        }

        Assert.Equal([(One, No(7, FightRefusal.HandsBusy))], Works(cell, turn, holds: true));
        for (var end = turn + 20; turn < end;)
        {
            Assert.Empty(Works(cell, ++turn, holds: true));
        }

        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    // He lets go and presses in the same moment, and the state that says so comes after the press.
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void WhoHasJustLetGoGetsHisShot(uint later, bool goes)
    {
        var (cell, turn) = AtTheSilo();
        Works(cell, ++turn, holds: true);

        var pressed = turn + 1;
        cell.Press(One, Burst, 1, pressed);
        var answered = pressed + Math.Min(later, Stops);
        while (++turn < answered)
        {
            Assert.Empty(Works(cell, turn, holds: true));
        }

        Assert.Equal([(One, goes ? Went(1) : No(1, FightRefusal.HandsBusy))], Works(cell, turn, holds: turn < pressed + later));

        // Once, and one that was refused does not go when the hands are free.
        while (++turn < answered + (2 * Pause))
        {
            Assert.Empty(Works(cell, turn, holds: turn < pressed + later));
        }

        Assert.Equal(goes ? answered : 0u, ShotTurnOf(cell, One));
    }

    [Fact]
    public void WhatWaitsForThePauseDoesNotGoFromHandsAtWork()
    {
        var (cell, turn) = AtTheSilo();
        var fired = turn + 1;
        Assert.Equal([(One, Went(1))], Presses(cell, fired, One, 1));
        Run(cell, fired, Pause - Kept - 1);
        Assert.Empty(Presses(cell, fired + Pause - Kept, One, 2));

        Assert.Empty(Works(cell, fired + 7, holds: true));
        Assert.Empty(Works(cell, fired + 8, holds: true));
        Assert.Equal([(One, No(2, FightRefusal.HandsBusy, 1))], Works(cell, fired + 9, holds: true));
        for (turn = fired + 10; turn <= fired + 30; turn++)
        {
            Assert.Empty(Works(cell, turn, holds: true));
        }

        Assert.Equal(fired, ShotTurnOf(cell, One));
    }

    // The press is older than one who lets go has: he is seen at work first in the turn the pause ends, and is told so in that turn.
    [Fact]
    public void AnOldPressIsRefusedAtOnceByHandsAtWork()
    {
        var (cell, turn) = AtTheSilo();
        var fired = turn + 1;
        Assert.Equal([(One, Went(1))], Presses(cell, fired, One, 1));
        Run(cell, fired, Pause - Kept - 1);
        Assert.Empty(Presses(cell, fired + Pause - Kept, One, 2));
        for (turn = fired + Pause - Kept + 1; turn < fired + Pause; turn++)
        {
            Assert.Empty(Works(cell, turn, holds: false));
        }

        Assert.Equal([(One, No(2, FightRefusal.HandsBusy))], Works(cell, fired + Pause, holds: true));
        Assert.Empty(Works(cell, fired + Pause + 1, holds: false));
        Assert.Equal(fired, ShotTurnOf(cell, One));
    }

    // That he has just come back, the town and the fall are said before the work, and at once. The run and the mark he has not are said after it.
    [Theory]
    [InlineData("lies there", FightRefusal.Down)]
    [InlineData("has just come back", FightRefusal.Pause)]
    [InlineData("stands in town", FightRefusal.NobodyMarked)]
    [InlineData("runs", FightRefusal.HandsBusy)]
    [InlineData("has marked nobody", FightRefusal.HandsBusy)]
    public void WhatIsSaidBeforeTheHands(string he, FightRefusal why)
    {
        var (cell, turn) = he is "has just come back" or "stands in town" ? (new Cell { Fight = World(Ours), Silo = true, LogOut = true, Outpost = true }, 0u) : AtTheSilo();
        var left = 0u;
        switch (he)
        {
            case "lies there":
                Says(cell, turn, AtIt, holds: true);
                Fells(cell, ++turn, One);
                break;
            case "has just come back":
                cell.Join(One, AtIt, "abc", returns: true);
                Says(cell, turn, AtIt, holds: true);
                left = (LogOut.BackSeconds * 10) - 1;
                break;
            case "stands in town":
                // The silo works by itself, and what he does there ends no sooner than the turn's work is counted.
                cell.Join(One, AtIt, "abc");
                Assert.True(cell.AskSafely(One, true));
                cell.Work(turn);
                Says(cell, turn, Inside, holds: false);
                break;
            case "runs":
                Says(cell, turn - 2, AtIt, holds: true);
                Says(cell, turn, AtIt with { ZCm = AtIt.ZCm + 100 }, holds: true);
                Assert.Equal(Movement.Running, cell.MovementOf(One));
                break;
            default:
                Says(cell, turn, AtIt, holds: true);
                Assert.True(cell.ClearMark(One));
                break;
        }

        Assert.True(cell.HandsAreBusy(One));
        cell.Press(One, Burst, 9, ++turn);
        for (var stop = why == FightRefusal.HandsBusy ? turn + Stops : turn; turn < stop; turn++)
        {
            Assert.Empty(Turn(cell, turn));
        }

        Assert.Equal([(One, No(9, why, left))], Turn(cell, turn));
        Assert.Equal(he == "stands in town" ? [One] : [], cell.StoppedByTown());
    }

    // The silo is worked by one, and the other, who guards him, has free hands.
    [Fact]
    public void OnlyHisOwnHandsAreBusy()
    {
        var (cell, turn) = AtTheSilo();
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        turn = Run(cell, turn, FullOnStill, out _);
        Works(cell, ++turn, holds: true);
        Assert.True(cell.JobOf(One)!.Working);

        cell.Press(Two, Burst, 3, ++turn);
        Assert.Equal([(Two, Went(3))], Works(cell, turn, holds: true));
    }

    // A new server has no turn behind it when the first messages come: the turn of the message counts, not nought.
    [Fact]
    public void AMarkInTheFirstInboxOfAServerBeginsAtNought()
    {
        var cell = new Cell { Fight = World(Ours) };
        const uint first = 1_700_000_000;
        cell.Join(One, default, "abc");
        cell.Join(Two, new(2_000, 0, 0), "abc");

        Assert.Equal(Two, cell.Mark(One, first));
        Turn(cell, first);
        Assert.Equal((Two, 0), (cell.FighterOf(One)!.Marked, cell.FighterOf(One)!.Lock));
        Turn(cell, first + 1);
        Assert.Equal(Ours.LockGrowsSlow, cell.FighterOf(One)!.Lock);
    }

    // The turns of a stall are time for a lock that was there before it, and none for one that begins after it.
    [Fact]
    public void AMarkAfterAStallBeginsAtNought()
    {
        var cell = new Cell { Fight = World(Ours) };
        cell.Join(One, default, "abc");
        cell.Join(Two, new(2_000, 0, 0), "abc");
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        Run(cell, 0, 5);

        Assert.Equal(Two, cell.Mark(One, 17));
        Turn(cell, 17);
        Assert.Equal((0, 17 * Ours.LockGrowsSlow), (cell.FighterOf(One)!.Lock, cell.FighterOf(Two)!.Lock));
        Turn(cell, 18);
        Assert.Equal((Ours.LockGrowsSlow, 18 * Ours.LockGrowsSlow), (cell.FighterOf(One)!.Lock, cell.FighterOf(Two)!.Lock));
    }

    private static PressAnswer Went(byte number, uint left = Pause) => new(number, 0, (ushort)left);

    private static PressAnswer No(byte number, FightRefusal why, uint left = 0) => new(number, (byte)why, (ushort)left);

    private static FightWorld World(FightFigures figures) => new(figures, 0x9E37_79B9_7F4A_7C15, OurFight.Json);

    private static Dictionary<FightAbility, FightAbilityFigures> Abilities(Func<FightAbilityFigures, FightAbilityFigures> burst) =>
        new(Ours.Abilities) { [FightAbility.ControlledBurst] = burst(Ours.Of(FightAbility.ControlledBurst)!) };

    // Player 2 20 m east of player 1, who has a full lock on him; both still, and nobody else.
    private static (Cell Cell, uint Turn) Locked(FightFigures? figures = null, bool logOut = false)
    {
        var cell = new Cell { Fight = World(figures ?? Ours), LogOut = logOut };
        cell.Join(One, default, "abc");
        cell.Join(Two, new(2_000, 0, 0), "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        return (cell, Run(cell, 0, FullOnStill, out _));
    }

    // Both just outside the town, player 1 with a full lock on player 2.
    private static (Cell Cell, uint Turn) AtTheEdge()
    {
        var cell = new Cell { Fight = World(Ours), Outpost = true };
        cell.Join(One, Outside, "abc");
        cell.Join(Two, Outside with { ZCm = Outside.ZCm + 500 }, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        return (cell, Run(cell, 0, FullOnStill, out _));
    }

    // Player 1 within reach of the silo, with a full lock on player 2, who stands 20 m west of him.
    private static (Cell Cell, uint Turn) AtTheSilo()
    {
        var cell = new Cell { Fight = World(Ours), Silo = true };
        cell.Join(One, AtIt, "abc");
        cell.Join(Two, AtIt with { XCm = AtIt.XCm - 2_000 }, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        return (cell, Run(cell, 0, FullOnStill, out _));
    }

    private static State Middle(string thing)
    {
        var on = TheCar.Place.Things.Single(t => t.Name == thing).Solid.On;
        return new((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2, 0);
    }

    // As the cell server runs a turn: the fight, its answers, the tick.
    private static List<(int PlayerId, PressAnswer Answer)> Turn(Cell cell, uint turn)
    {
        cell.RunFight(turn);
        List<(int PlayerId, PressAnswer Answer)> answers = [.. cell.AnswersToTell()];
        cell.Tick(turn);
        return answers;
    }

    // A turn in which player 1 says, where he stands at the silo, whether he holds the work.
    private static List<(int PlayerId, PressAnswer Answer)> Works(Cell cell, uint turn, bool holds)
    {
        Says(cell, turn, AtIt, holds);
        cell.RunFight(turn);
        List<(int PlayerId, PressAnswer Answer)> answers = [.. cell.AnswersToTell()];
        cell.Work(turn);
        cell.Tick(turn);
        return answers;
    }

    private static void Says(Cell cell, uint turn, State at, bool holds) =>
        Assert.Equal(UpdateResult.Updated, cell.Update(One, PlayerState.Of(turn, at, false, holds, (byte)WorkWay.Fast)));

    private static List<(int PlayerId, PressAnswer Answer)> Presses(Cell cell, uint turn, int who, byte number)
    {
        cell.Press(who, Burst, number, turn);
        return Turn(cell, turn);
    }

    // So many turns after one, and all that is answered in them.
    private static List<(int PlayerId, PressAnswer Answer)> Run(Cell cell, uint after, uint turns)
    {
        List<(int PlayerId, PressAnswer Answer)> answers = [];
        for (var turn = after + 1; turn <= after + turns; turn++)
        {
            answers.AddRange(Turn(cell, turn));
        }

        return answers;
    }

    private static uint Run(Cell cell, uint after, uint turns, out List<(int PlayerId, PressAnswer Answer)> answers)
    {
        answers = Run(cell, after, turns);
        return after + turns;
    }

    // Shot down from nowhere before the turn is run.
    private static void Fells(Cell cell, uint turn, int whom)
    {
        new FightTurn(Ours, 1).Take(turn, cell.FighterOf(whom)!, 99, 90_000, FightAbility.ControlledBurst, []);
        cell.RunFight(turn);
        cell.Tick(turn);
        Assert.True(cell.FighterOf(whom)!.IsDown);
    }

    // Its last two states are a metre apart in two of its turns, 7.5 m a second; and then less than that, a jog, which counts as a walk.
    private static void Runs(Cell cell)
    {
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(1, default)));
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(3, new(0, 100, 0))));
        Assert.Equal(Movement.Running, cell.MovementOf(One));
    }

    private static void StopsRunning(Cell cell)
    {
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(5, new(0, 180, 0))));
        Assert.Equal(Movement.Walking, cell.MovementOf(One));
    }

    private static uint ShotTurnOf(Cell cell, int who) => cell.Copies.Single(c => c.PlayerId == who).ShotTurn;

    // The turn player 1 leaves in.
    private static uint LeavesAt(Cell cell)
    {
        var leaves = cell.LeavingToTell().Single(l => l.PlayerId == One).Now.LeavesAt;
        Assert.NotEqual(0u, leaves);
        return leaves;
    }
}

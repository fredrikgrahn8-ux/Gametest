using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// A press on a heavy shot: the aim that it begins, and how the one who aims is told that it ended. The figures are the tests' own: an aim
// of 6 turns, 55 until it is ready again, and one that came to nothing costs 30 % of the heat and 60 % of that wait. The feet send two
// states a turn, a little oftener than a window does.
public partial class CellFightPressTests
{
    private const byte Heavy = (byte)FightAbility.CoveringFire;
    private const uint Aim = 6;
    private const uint Recovers = 55;
    private const uint RecoversWhenItCameToNothing = 33;
    private const int CameToNothing = 750;

    // In centimetres a state, and a second is twenty of them here: a walk, a jog and a run.
    private const int Walk = 8;
    private const int Jog = 25;
    private const int Sprint = 40;

    [Fact]
    public void TwoTakesAimAndGoesWhenItIsDone()
    {
        var (cell, turn, _) = Stands();
        var pressed = turn + 1;
        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, pressed, 1));
        Assert.Equal((FightAbility.CoveringFire, pressed + Aim), (cell.FighterOf(One)!.Aims, cell.FighterOf(One)!.GoesAt));
        for (turn = pressed + 1; turn < pressed + Aim; turn++)
        {
            Assert.Empty(cell.RunFight(turn));
            Assert.Empty(cell.AnswersToTell());
            cell.Tick(turn);
        }

        Assert.Equal((0, 0u), (cell.FighterOf(One)!.Heat, ShotTurnOf(cell, One)));
        var went = Assert.Single(cell.RunFight(turn));
        Assert.Equal((FightEventKind.Went, One, Two, FightAbility.CoveringFire), (went.Kind, went.Who, went.At, went.Ability));
        Assert.True(went.HarmTenths >= 800, $"it did {went.HarmTenths}");
        Assert.Empty(cell.AnswersToTell());
        cell.Tick(turn);
        Assert.Equal((2_500, turn), (cell.FighterOf(One)!.Heat, ShotTurnOf(cell, One)));

        // The pause counts from when it was to go, and its own recovery from the press.
        Assert.Empty(Run(cell, turn, Pause - 1));
        Assert.Equal([(One, Went(2))], Presses(cell, pressed + Aim + Pause, One, 2));
        Assert.Empty(Run(cell, pressed + Aim + Pause, Recovers - Aim - Pause - 1));
        Assert.Equal([(One, Went(3, Recovers))], PressesHeavy(cell, pressed + Recovers, 3));
    }

    // The two keys share one pause, and the one that is pressed a little early waits for it, whichever it is.
    [Fact]
    public void TwoWaitsForThePauseAfterOne()
    {
        var (cell, turn, _) = Stands();
        var fired = turn + 1;
        Assert.Equal([(One, Went(1))], Presses(cell, fired, One, 1));
        Run(cell, fired, Pause - Kept - 1);
        Assert.Empty(PressesHeavy(cell, fired + Pause - Kept, 2));
        Assert.Empty(Run(cell, fired + Pause - Kept, Kept - 1));
        Assert.Equal([(One, Went(2, Recovers))], Turn(cell, fired + Pause));
        Assert.Equal(fired + Pause, cell.FighterOf(One)!.AimsFrom);
    }

    // He lets go of the key he walks by and presses in the same moment. The last states that have come show him on his way still.
    [Theory]
    [InlineData(Walk)]
    [InlineData(Sprint)]
    public void WhoHasJustStoppedGetsHisAim(int step)
    {
        var (cell, turn, feet) = Stands();
        var pressed = turn + 1;
        feet.Go(step);
        Assert.Empty(PressesHeavy(cell, pressed, 1));
        feet.Go(step);
        Assert.Empty(Turn(cell, pressed + 1));

        feet.Stand();
        Assert.Equal([(One, Went(1, Recovers))], Turn(cell, pressed + 2));
        Assert.Equal(pressed + 2, cell.FighterOf(One)!.AimsFrom);
        for (var stands = 1u; stands <= Aim; stands++)
        {
            feet.Stand();
            Assert.Empty(Turn(cell, pressed + 2 + stands));
        }

        Assert.Equal(pressed + 2 + Aim, ShotTurnOf(cell, One));
    }

    // Also when a turn goes by without a state of his.
    [Theory]
    [InlineData(Walk, 0)]
    [InlineData(Jog, 0)]
    [InlineData(Sprint, 0)]
    [InlineData(Walk, 1)]
    [InlineData(Jog, 2)]
    [InlineData(Sprint, Stops)]
    public void WhoGoesOnIsToldToStandStill(int step, uint silentAfter)
    {
        var (cell, turn, feet) = Stands();
        var pressed = ++turn;
        feet.Go(step);
        cell.Press(One, Heavy, 1, turn);
        for (var stop = turn + Stops; turn < stop; turn++)
        {
            Assert.Empty(Turn(cell, turn));
            if (silentAfter == 0 || turn + 1 != pressed + silentAfter)
            {
                feet.Go(step);
            }
        }

        Assert.Equal([(One, No(1, FightRefusal.Moves))], Turn(cell, turn));
        Assert.Equal((0, (FightAbility?)null), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.Aims));

        // It has cost him nothing: he stands, and has it.
        feet.Stand();
        Assert.Equal([(One, Went(2, Recovers))], PressesHeavy(cell, turn + 1, 2));
    }

    // In the turn the shot was to go in as well, and not in the one after it.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(Aim)]
    public void AStepEndsItAndIsAnswered(uint after)
    {
        var (cell, turn, feet) = Stands();
        var pressed = turn + 1;
        feet.Stand();
        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, pressed, 1));
        for (turn = pressed + 1; turn < pressed + after; turn++)
        {
            feet.Stand();
            Assert.Empty(Turn(cell, turn));
        }

        feet.Go(Walk);
        Assert.Equal([(One, No(0, FightRefusal.Broke, RecoversWhenItCameToNothing))], Turn(cell, turn));
        Assert.Equal((CameToNothing, (FightAbility?)null), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.Aims));
        NothingIsFired(cell, turn, Recovers);
    }

    [Fact]
    public void AStepAfterTheShotBreaksNothing()
    {
        var (cell, turn, feet) = Stands();
        PressesHeavy(cell, ++turn, 1);
        Run(cell, turn, Aim);
        feet.Go(Jog);
        Assert.Empty(Turn(cell, turn + Aim + 1));
        Assert.Equal((turn + Aim, 2_500 - Ours.HeatCools), (ShotTurnOf(cell, One), cell.FighterOf(One)!.Heat));
    }

    // To turn round on the spot, and to be hit, are no steps.
    [Fact]
    public void ToTurnRoundAndToBeHitBreakNothing()
    {
        var (cell, turn, feet) = Stands();
        Assert.Equal(One, cell.Mark(Two, cell.Turn));
        feet.Stand();
        PressesHeavy(cell, ++turn, 1);
        feet.Turns();
        Assert.Equal([(Two, Went(1))], Presses(cell, turn + 1, Two, 1));
        Assert.True(cell.FighterOf(One)!.SuitTenths < 2_000, "he is not hit, so this says nothing");
        feet.Turns();
        Assert.Empty(Run(cell, turn + 1, Aim - 1));
        Assert.Equal(turn + Aim, ShotTurnOf(cell, One));
    }

    // Where he stood when it began is where he stands. More than forty centimetres from there he has taken a step, in however many small
    // ways he took it, and at whatever pace.
    [Theory]
    [InlineData(false, 10, 10, 10, 10)]
    [InlineData(true, 10, 10, 10, 11)]
    [InlineData(false, 40)]
    [InlineData(true, 41)]
    [InlineData(true, -20, -21)]
    [InlineData(false, 30, -30, -30, 30)]
    public void ManySmallWaysAreAStepToo(bool breaks, params int[] ways)
    {
        var (cell, turn, feet) = Stands();
        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, ++turn, 1));
        for (var way = 0; way < ways.Length; way++)
        {
            feet.Steps(20, ways[way]);
            Assert.Equal(Movement.Still, cell.MovementOf(One));
            var isTheLast = way == ways.Length - 1;
            Assert.Equal(breaks && isTheLast ? [(One, No(0, FightRefusal.Broke, RecoversWhenItCameToNothing))] : [], Turn(cell, ++turn));
        }

        Assert.Empty(Run(cell, turn, Aim));
        Assert.Equal(breaks, ShotTurnOf(cell, One) == 0);
    }

    [Fact]
    public void ThereAndBackInOneTurnIsAStepToo()
    {
        var (cell, turn, feet) = Stands();
        PressesHeavy(cell, ++turn, 1);
        feet.Steps(20, 41);
        feet.Steps(20, -41);
        Assert.Equal([(One, No(0, FightRefusal.Broke, RecoversWhenItCameToNothing))], Turn(cell, turn + 1));
    }

    // Each aim has its own place: where the last one began says nothing of the next.
    [Fact]
    public void TheNextAimBeginsWhereHeStandsThen()
    {
        var (cell, turn, feet) = Stands();
        PressesHeavy(cell, ++turn, 1);
        feet.Go(Jog);
        Assert.Single(Turn(cell, ++turn));
        feet.Go(Jog);
        turn = Run(cell, turn, RecoversWhenItCameToNothing, out _);

        feet.Stand();
        Assert.Equal([(One, Went(2, Recovers))], PressesHeavy(cell, ++turn, 2));
        feet.Stand();
        Assert.Empty(Run(cell, turn, Aim));
        Assert.Equal(turn + Aim, ShotTurnOf(cell, One));
    }

    // Whoever stands has his shot: his place is told a little to this side and that, he turns round, a turn goes by without him and the
    // next brings all he sent meanwhile, and a state that is refused moves nobody.
    [Fact]
    public void WhoStandsIsNeverSaidToHaveStepped()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var cell = new Cell(Ground.SmallWorld) { Fight = World(Ours) };
        cell.Join(One, at, "abc");
        cell.Join(Two, at with { XCm = at.XCm + 500 }, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Says(1, at);
        Says(2, at);
        var turn = Run(cell, 0, FullOnStill, out _);

        Says(60, at);
        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, ++turn, 1));
        Says(61, at with { ZCm = at.ZCm + 2 });
        Assert.Empty(Turn(cell, turn + 1));
        Says(63, at with { XCm = at.XCm - 2, HeadingCentiDegrees = -9_000 });
        Assert.Empty(Turn(cell, turn + 2));
        Assert.Empty(Turn(cell, turn + 3));
        Says(64, at with { HeadingCentiDegrees = 17_000 });
        Says(65, at with { ZCm = at.ZCm - 2 });
        Says(66, at);
        Says(66, at);
        Assert.Empty(Turn(cell, turn + 4));
        Assert.Equal(UpdateResult.Refused, cell.Update(One, new PlayerState(67, at with { ZCm = at.ZCm + 3_000 }), out var refusal));
        Assert.Equal(66u, refusal!.PutBack!.Turn);
        Assert.Empty(Turn(cell, turn + 5));
        Says(68, at);
        Assert.Empty(Turn(cell, turn + Aim));
        Assert.Equal((turn + Aim, 2_500), (ShotTurnOf(cell, One), cell.FighterOf(One)!.Heat));

        void Says(uint clientTurn, State where) => Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(clientTurn, where)));
    }

    // Of one who has just come to this server nobody knows how he moves until he is heard of: he is waited for as one who has just stopped.
    [Theory]
    [InlineData("stands", 0)]
    [InlineData("stands", 2)]
    [InlineData("goes on", 0)]
    [InlineData("is silent", 0)]
    public void WhoHasJustComeHereIsWaitedForUntilAStateTells(string he, uint silent)
    {
        var (cell, turn, feet) = Stands();
        cell.Adopt(cell.Release(One)!);
        var pressed = turn + 1;
        Assert.Empty(PressesHeavy(cell, pressed, 1));
        Assert.Empty(Run(cell, pressed, silent));
        turn = pressed + silent;
        for (var end = he == "stands" ? turn + 1 : pressed + Stops; turn < end;)
        {
            if (he != "is silent")
            {
                feet.Go(he == "stands" ? 0 : Jog);
            }

            var answers = Turn(cell, ++turn);
            Assert.Equal(turn < end ? [] : [(One, he == "stands" ? Went(1, Recovers) : No(1, FightRefusal.Moves))], answers);
        }

        Assert.Equal(0, cell.FighterOf(One)!.Heat);
    }

    // His window has gone, and with it whom he had marked: the aim is stopped when it is done.
    [Fact]
    public void WhoseWindowGoesIsStoppedAndNotBroken()
    {
        var (cell, turn, _) = Stands(logOut: true);
        PressesHeavy(cell, ++turn, 1);
        Assert.True(cell.WindowLeft(One));
        Assert.Equal([(One, No(0, FightRefusal.Stopped, RecoversWhenItCameToNothing))], Run(cell, turn, Aim));
    }

    // The pause is over and its own recovery is not.
    [Fact]
    public void TwoIsRefusedWhileItRecovers()
    {
        var (cell, turn, _) = Stands();
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        Run(cell, pressed, Aim + Pause);
        const uint early = Recovers - Kept;
        Assert.Equal([(One, No(2, FightRefusal.Recovers, Recovers - Aim - Pause - 1))], PressesHeavy(cell, pressed + Aim + Pause + 1, 2));
        Assert.Empty(Run(cell, pressed + Aim + Pause + 1, early - Aim - Pause - 3));
        Assert.Equal([(One, No(3, FightRefusal.Recovers, Kept + 1))], PressesHeavy(cell, pressed + early - 1, 3));

        // A little early it waits for that as for the pause.
        Assert.Empty(PressesHeavy(cell, pressed + early, 4));
        Assert.Equal([(One, Went(4, Recovers))], Run(cell, pressed + early, Kept));
    }

    [Fact]
    public void InTownNoAimBegins()
    {
        var (cell, turn) = AtTheEdge();
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(1, Inside)));
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(2, Inside)));
        Assert.Equal([(One, No(1, FightRefusal.NobodyMarked))], PressesHeavy(cell, turn + 1, 1));
        Assert.Equal([One], cell.StoppedByTown());
        Assert.Equal((0, (FightAbility?)null), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.Aims));
    }

    // How he moves is read off the last two states, and the last two say here that he stands.
    [Theory]
    [InlineData("a step, and then still")]
    [InlineData("a step at the client turn before, and then still")]
    [InlineData("there and back at one client turn")]
    public void AStepAndAStopInsideOneTurnEndIt(string he)
    {
        var (cell, turn, feet) = Stands();
        feet.Stand();
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        feet.Stand();
        Run(cell, pressed, 2);

        switch (he)
        {
            case "a step, and then still":
                feet.Steps(1, Walk);
                feet.Steps(1, 0);
                break;
            case "a step at the client turn before, and then still":
                feet.Steps(0, Walk);
                feet.Steps(1, 0);
                break;
            default:
                feet.Steps(0, Walk);
                feet.Steps(0, -Walk);
                break;
        }

        Assert.Equal(Movement.Still, cell.MovementOf(One));
        Assert.Equal([(One, No(0, FightRefusal.Broke, RecoversWhenItCameToNothing))], Turn(cell, pressed + 3));
        NothingIsFired(cell, pressed + 3, Recovers);
    }

    [Fact]
    public void WhoStepsAndStopsInEachTurnNeverBegins()
    {
        var (cell, turn, feet) = Stands();
        turn++;
        cell.Press(One, Heavy, 1, turn);
        for (var stop = turn + Stops; turn <= stop; turn++)
        {
            feet.Steps(1, Walk);
            feet.Steps(1, 0);
            Assert.Equal(Movement.Still, cell.MovementOf(One));
            Assert.Equal(turn == stop ? [(One, No(1, FightRefusal.Moves))] : [], Turn(cell, turn));
        }

        Assert.Equal(0, cell.FighterOf(One)!.Heat);
    }

    // For everybody else all is as before: for him who fires the light shot, and for him whom somebody has marked.
    [Fact]
    public void ForEverybodyElseAllIsAsBefore()
    {
        var (cell, turn, feet) = Stands();
        Assert.Equal(One, cell.Mark(Two, turn));
        for (var turns = 1; turns <= 5; turns++)
        {
            feet.Steps(1, Sprint);
            feet.Steps(1, 0);
            Turn(cell, ++turn);
            Assert.Equal((Movement.Still, turns * Ours.LockGrowsSlow), (cell.FighterOf(One)!.Movement, cell.FighterOf(Two)!.Lock));
        }

        feet.Steps(1, Sprint);
        feet.Steps(1, 0);
        Assert.Equal([(One, Went(1))], Presses(cell, turn + 1, One, 1));
    }

    // How fast a step was goes by the turns the server judged it by.
    [Fact]
    public void AClockThatRunsAheadIsNoStandingStill()
    {
        var at = Middle("M") with { ZCm = Middle("M").ZCm + 1_000 };
        var cell = new Cell(Ground.SmallWorld) { Fight = World(Ours) };
        cell.Join(One, at, "abc");
        cell.Join(Two, at with { XCm = at.XCm + 500 }, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(1, at)));
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(2, at)));
        var turn = Run(cell, 0, FullOnStill, out _);

        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, ++turn, 1));
        List<(int PlayerId, PressAnswer Answer)> answers = [];
        for (var step = 1; step <= 3; step++)
        {
            // Four and a half metres a second, by the server's clock.
            Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState((uint)(2 + (1_001 * step)), at with { ZCm = at.ZCm + (45 * step) })));
            answers.AddRange(Turn(cell, turn + (uint)step));
        }

        Assert.Equal((0, (byte)FightRefusal.Broke), (Assert.Single(answers).Answer.Number, answers[0].Answer.Why));
        NothingIsFired(cell, turn + 3, Aim);
    }

    [Fact]
    public void NobodyMarkedAtTheEndIsStopped()
    {
        var (cell, turn, _) = Stands();
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        Assert.Empty(Turn(cell, pressed + 1));
        Assert.True(cell.ClearMark(One));
        Assert.Empty(Run(cell, pressed + 1, Aim - 2));

        Assert.Equal([(One, No(0, FightRefusal.Stopped, RecoversWhenItCameToNothing))], Turn(cell, pressed + Aim));
        Assert.Equal((CameToNothing, (FightAbility?)null), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.Aims));
        NothingIsFired(cell, pressed + Aim, Recovers);
    }

    // The marked one goes behind half the car. If he comes out again in time he is hit all the same.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SomethingSolidBetweenIsStopped(bool staysThere)
    {
        var half = Middle("K1");
        var (west, east) = (half with { XCm = half.XCm - 1_000 }, half with { XCm = half.XCm + 1_000 });
        var open = east with { ZCm = east.ZCm + 1_500 };
        var cell = new Cell { Fight = World(Ours), Car = true };
        cell.Join(One, west with { ZCm = west.ZCm + 1_500 }, "abc");
        cell.Join(Two, open, "abc");
        Assert.Equal(Two, cell.Mark(One, cell.Turn));
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(1, west)));
        Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(2, west)));
        var pressed = Run(cell, 0, FullOnStill, out _) + 1;

        Assert.Equal([(One, Went(1, Recovers))], PressesHeavy(cell, pressed, 1));
        Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(1, east)));
        Assert.Empty(Run(cell, pressed, 3));
        if (!staysThere)
        {
            Assert.Equal(UpdateResult.Updated, cell.Update(Two, new PlayerState(2, open)));
        }

        Assert.Empty(Run(cell, pressed + 3, Aim - 4));
        Assert.Equal(staysThere ? [(One, No(0, FightRefusal.Stopped, RecoversWhenItCameToNothing))] : [], Turn(cell, pressed + Aim));
        Assert.Equal((staysThere ? CameToNothing : 2_500, staysThere ? 0 : pressed + Aim), (cell.FighterOf(One)!.Heat, ShotTurnOf(cell, One)));
    }

    [Theory]
    [InlineData(Burst)]
    [InlineData(Heavy)]
    public void OneDoesNothingDuringAnAim(byte ability)
    {
        var (cell, turn, _) = Stands();
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        Assert.Empty(Turn(cell, pressed + 1));
        cell.Press(One, ability, 2, pressed + 2);
        var left = ability == Burst ? Aim + Pause : Recovers;
        Assert.Equal([(One, No(2, FightRefusal.Aims, left - 2))], Turn(cell, pressed + 2));

        Assert.Empty(Run(cell, pressed + 2, Aim - 2));
        Assert.Equal((pressed + Aim, 2_500), (ShotTurnOf(cell, One), cell.FighterOf(One)!.Heat));
    }

    // Aims are seen to before hits, so one who falls in the turn it was to go in has fired.
    [Theory]
    [InlineData(3, false)]
    [InlineData(Aim, true)]
    public void WhoFallsDuringHisAimFiresNothing(uint after, bool fires)
    {
        var (cell, turn, _) = Stands();
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        Assert.Empty(Run(cell, pressed, after - 1));
        cell.TakeShots([new FightShot(9, 1, pressed + after, One, 9_000, Burst, (byte)FightHeft.Hit)], pressed + after);
        Assert.Empty(Turn(cell, pressed + after));

        Assert.True(cell.FighterOf(One)!.IsDown);
        Assert.Equal((fires ? pressed + after : 0, fires ? 2_500 : 0), (ShotTurnOf(cell, One), cell.FighterOf(One)!.Heat));
        Assert.Empty(Run(cell, pressed + after, Recovers));
        Assert.Equal(fires ? pressed + after : 0, ShotTurnOf(cell, One));
    }

    // Nothing goes off while that clock counts. What he waits for he waits for still.
    [Fact]
    public void WhoAsksToLogOutLetsGoOfHisAim()
    {
        var (cell, turn, _) = Stands(logOut: true);
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        Assert.Empty(Turn(cell, pressed + 1));
        cell.AskLogOut(One, on: true);
        Assert.Null(cell.FighterOf(One)!.Aims);
        Assert.Equal([One], cell.Leaving(LeavesAt(cell)));
        Assert.Equal((0, pressed + Recovers), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.ReadyFrom(FightAbility.CoveringFire)));
        NothingIsFired(cell, pressed + 1, Recovers);
        Assert.Equal(0, cell.FighterOf(One)!.Heat);
    }

    // As it forgets what the old window had pressed: the new one knows of no aim, and is told of none.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ANewWindowDuringAnAimLetsGoOfIt(bool wasGone)
    {
        var (cell, turn, _) = Stands(logOut: true);
        var pressed = turn + 1;
        PressesHeavy(cell, pressed, 1);
        if (wasGone)
        {
            Assert.True(cell.WindowLeft(One));
        }

        Assert.Empty(Turn(cell, pressed + 1));
        Assert.True(cell.WindowBack(One));
        Assert.Null(cell.FighterOf(One)!.Aims);
        Assert.Equal((0, pressed + Aim + Pause, pressed + Recovers), (cell.FighterOf(One)!.Heat, cell.FighterOf(One)!.ActsFrom, cell.FighterOf(One)!.ReadyFrom(FightAbility.CoveringFire)));
        NothingIsFired(cell, pressed + 1, Recovers);
        Assert.Equal(0, cell.FighterOf(One)!.Heat);
    }

    [Fact]
    public void AFloodOfTwosIsOneAim()
    {
        var (cell, turn, _) = Stands();
        var (began, went, ended) = (0, 0, 0);
        long took = 0;
        for (var end = turn++ + Recovers; turn <= end; turn++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var press = 0; press < 1_000; press++)
            {
                cell.Press(One, Heavy, (byte)((press % byte.MaxValue) + 1), turn);
            }

            took += GC.GetAllocatedBytesForCurrentThread() - before;
            var events = cell.RunFight(turn);
            began += events.Count(e => e.Kind == FightEventKind.Began);
            went += events.Count(e => e.Kind == FightEventKind.Went);
            ended += cell.AnswersToTell().Count(a => a.Answer.Number == 0);
            Assert.InRange(cell.AnswersToTell().Count, 1, 4);
            cell.Tick(turn);
        }

        Assert.Equal((1, 1, 0), (began, went, ended));
        Assert.True(took < 40_000, $"fifty-five turns of a thousand presses each take {took} bytes");
    }

    [Fact]
    public void TheCoolingPulseIsNotOpenYet()
    {
        var (cell, turn, _) = Stands();
        cell.Press(One, (byte)FightAbility.CoolingPulse, 1, ++turn);
        Assert.Empty(cell.RunFight(turn));
        Assert.Equal([(One, No(1, FightRefusal.NoSuchAbility))], cell.AnswersToTell());
    }

    // As Locked, and player 1 has sent the states that show it standing.
    private static (Cell Cell, uint Turn, Feet Feet) Stands(bool logOut = false)
    {
        var (cell, turn) = Locked(logOut: logOut);
        return (cell, turn, new(cell));
    }

    private static List<(int PlayerId, PressAnswer Answer)> PressesHeavy(Cell cell, uint turn, byte number)
    {
        cell.Press(One, Heavy, number, turn);
        return Turn(cell, turn);
    }

    // Nothing goes off in so many turns, nothing is answered, and nobody is told of a shot.
    private static void NothingIsFired(Cell cell, uint after, uint turns)
    {
        for (var turn = after + 1; turn <= after + turns; turn++)
        {
            Assert.Empty(Turn(cell, turn));
            Assert.Empty(cell.ShotsToTell());
        }

        Assert.Equal(0u, ShotTurnOf(cell, One));
    }

    // Player 1's feet, on a line away from player 2, and the turns its window counts. It has stood there for a while.
    private sealed class Feet
    {
        private readonly Cell cell;
        private uint clientTurn = 1;
        private State at;

        public Feet(Cell cell)
        {
            this.cell = cell;
            Steps(0, 0);
            Steps(1, 0);
        }

        // The two states of a turn, each so far on.
        public void Go(int cm)
        {
            Steps(1, cm);
            Steps(1, cm);
        }

        public void Stand() => Go(0);

        public void Turns()
        {
            at = at with { HeadingCentiDegrees = (short)(at.HeadingCentiDegrees == 0 ? 9_000 : 0) };
            Stand();
        }

        // One state, so many of its turns after the last.
        public void Steps(uint turns, int cm)
        {
            clientTurn += turns;
            at = at with { ZCm = at.ZCm + cm };
            Assert.Equal(UpdateResult.Updated, cell.Update(One, new PlayerState(clientTurn, at)));
        }
    }
}

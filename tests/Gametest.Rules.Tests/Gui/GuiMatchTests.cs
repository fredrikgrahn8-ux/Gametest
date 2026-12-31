using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The screen's state from what the client has been told, and the job as a real cell tells it.
public class GuiMatchTests
{
    private const int TurnMs = 100;
    private static readonly ClientSees Sees = new() { WorldAtMs = null, E = EHeld.No };
    private static readonly ClientSees AtTheSilo = Sees with { HasSilo = true, XCm = Silo.XCm - 200, ZCm = Silo.ZCm };
    private static readonly ThingCarried Tool = new(7, GearThings.TestTool, GearPlace.None);
    private static readonly ThingCarried Torch = new(8, GearThings.CuttingTorch, GearPlace.None);

    [Fact]
    public void TheSiloIsThereFromTenMetresAndWorkedWithinReach()
    {
        Assert.Null(GuiMatch.StateOf(AtTheSilo with { HasSilo = false }).Silo);
        Assert.Null(GuiMatch.StateOf(AtTheSilo with { XCm = Silo.XCm - JobText.ShowWithinCm - 1 }).Silo);
        Assert.Equal(JobPause.OutOfReach, GuiMatch.StateOf(AtTheSilo with { XCm = Silo.XCm - Silo.ReachCm - 1 }).Silo!.Pause);
        var here = GuiMatch.StateOf(AtTheSilo).Silo!;
        Assert.Equal((0, WorkWay.Safe, JobPause.None), (here.StepsDone, here.Way, here.Pause));
    }

    // Two at a real cell from first to last, with the key E of each as a client reads it: what the two screens say at each
    // stage. The second holds on from the casing to the lift, as a person does who waits for their turn.
    [Fact]
    public void TwoPlayTheSiloAndEachIsToldWhatTheOtherDoes()
    {
        var two = new TwoAtACell(Silo.Numbers);
        two.Key(1, true);
        two.Run(5);
        Assert.Equal((true, 0), (two.SiloOf(1).Working, two.SiloOf(1).StepsDone));
        Assert.Equal(["your comrade is at it"], two.Card(2).Facts);
        two.Key(2, true);
        two.Run(5);
        Assert.Equal(["your comrade is at it"], two.Card(2).Facts);

        Assert.Equal((false, EHeld.Waits), (two.SiloOf(2).Working, two.HeldBy(2)));
        two.UntilCounts(1);
        Assert.Equal(("1", "Free the cut", "Cut lost in 10 s"), (two.Doing(1).Key, two.Doing(1).Action, two.Doing(1).Title));
        Assert.Equal(("Cut lost soon", "your comrade's cut is jammed"), (two.Doing(2).Title, two.Doing(2).Facts[0]));
        two.Answer(1);
        two.UntilStep(1, 1);

        // The casing done, both still hold, and each has a step of their own: the second's begins by itself.
        two.Run(3);
        Assert.Equal(("Bypass the lock", "Free the ore tank"), (two.Card(1).Title, two.Card(2).Title));
        Assert.Equal(["The casing: done", "The lock: you", "The ore tank: your comrade", "The lift: needs you both"], two.Steps(1));
        Assert.Equal(["The casing: done", "The lock: your comrade", "The ore tank: you", "The lift: needs you both"], two.Steps(2));

        // The lock counts in the first's step. The second answers it, with their own work going on.
        two.UntilCounts(1);
        Assert.Equal((GuiKind.Countdown, "Alarm soon", "your comrade's lock"), (two.Doing(2).Kind, two.Doing(2).Title, two.Doing(2).Facts[0]));
        Assert.Equal("Alarm in 10 s", two.Doing(1).Title);
        two.Answer(2);
        two.Run(1);
        Assert.Equal((GuiKind.Card, "Bypass the lock"), (two.Doing(1).Kind, two.Doing(1).Title));
        Assert.True(two.SiloOf(2).Working);

        // Alone at the lift the first waits, and the second is told so.
        two.UntilStep(1, 3);
        two.Key(2, false);
        two.Run(3);
        Assert.Equal("waits for your comrade", two.Card(1).Facts[0]);
        Assert.Contains("your comrade waits", two.Card(2).Facts);
        two.Key(2, true);
        two.Run(3);
        Assert.All([1, 2], p => Assert.Equal(("Lift aboard together", true), (two.Card(p).Title, two.SiloOf(p).Working)));
        two.UntilStep(1, 4);
        Assert.All([1, 2], p => Assert.Equal(("The silo is open", "you hold 450 ore"), (two.Card(p).Title, two.Card(p).Facts[0])));
    }

    // N1: the one who is done first holds on, and the lift begins when the other is done, with no key let go.
    [Fact]
    public void TheOneWhoIsDoneFirstHoldsOnAndTheLiftBeginsByItself()
    {
        var two = new TwoAtACell(Silo.Numbers);
        two.Key(1, true);
        two.UntilCounts(1);
        two.One(1);
        two.UntilStep(1, 1);
        two.Run(100);
        two.Key(2, true);
        two.UntilCounts(1);
        two.One(2);
        two.UntilStep(1, 2);
        two.Run(5);
        Assert.Equal((false, EHeld.Waits, "your comrade is at it"), (two.SiloOf(1).Working, two.HeldBy(1), two.Card(1).Facts[0]));
        two.UntilStep(2, 3);
        two.Run(5);
        Assert.All([1, 2], p => Assert.Equal(("Lift aboard together", true), (two.Card(p).Title, two.SiloOf(p).Working)));
    }

    // N2: the comrade jams the casing and leaves it. Nothing runs, and the screen says what E does and what that costs.
    [Fact]
    public void AStepLeftWhileItCountsIsTakenOverWithANewPress()
    {
        var two = new TwoAtACell(Silo.Numbers);
        two.Key(1, true);
        two.Run(5);
        two.Key(2, true);
        two.UntilCounts(1);
        Assert.Equal(("Cut lost soon", GuiDo.Wait), (two.Doing(2).Title, two.Doing(2).Does));
        two.Key(1, false);
        two.Run(30);
        var left = two.Doing(2);
        Assert.Equal(("Cut jammed", "E", "Take over", GuiDo.TakeOver), (left.Title, left.Key, left.Action, left.Does));
        // N7: the comrade who let go stands beside it still, and E is told without being asked for.
        Assert.Equal(["starts over", "your comrade let go"], left.Facts);
        Assert.False(left.Now);
        Assert.Equal((false, "let go, then hold"), (two.SiloOf(2).Working, left.KeySays));
        two.Key(2, false);
        two.Run(5);
        Assert.Equal("hold", two.Doing(2).KeySays);
        two.Key(2, true);
        two.Run(5);
        Assert.Equal((GuiKind.Card, true, 0), (two.Doing(2).Kind, two.SiloOf(2).Working, two.SiloOf(2).SecondsDone));
        Assert.True(two.SiloOf(1).BegunByOther);
    }

    // C1 of the review: a hold of E is for the player's own step. Held on, it never takes what the comrade has begun, and
    // the comrade who lets go for a moment finds their step where they left it.
    [Fact]
    public void AHoldOfENeverTakesAStepThatTheComradeHasBegun()
    {
        var two = new TwoAtACell(Silo.Numbers);
        two.Key(1, true);
        two.Run(5);
        two.Key(2, true);
        two.UntilCounts(1);
        two.Key(1, false);
        two.Run(30);
        Assert.False(two.SiloOf(2).Working);
        Assert.False(two.SiloOf(1).BegunByOther);
        Assert.Equal(GuiKind.Countdown, two.Doing(1).Kind);

        // A new press is what takes it, and the card says first what that costs.
        two.Answer(1);
        two.Run(1);
        Assert.Contains("starts over", two.Card(2).Aside, StringComparison.Ordinal);
        two.Key(2, false);
        two.Run(2);
        two.Key(2, true);
        two.Run(5);
        Assert.True(two.SiloOf(2).Working);
        Assert.True(two.SiloOf(1).BegunByOther);
    }

    // The first lets go in the countdown to take the tool out, goes on, and has answered when the second is done with the ore
    // tank and holds on. What the server makes of a step whose hand has let go in the very turn when the tank is done is its
    // own rule, and is not asked here.
    [Fact]
    public void OneLetsGoForTheToolAndTheComradeWhoIsDoneTakesNothing()
    {
        var two = new TwoAtACell(Silo.Numbers);
        two.Key(1, true);
        two.UntilCounts(1);
        two.One(1);
        two.UntilStep(1, 1);
        two.Key(2, true);
        two.UntilCounts(1);
        two.Key(1, false);
        two.Run(5);
        Assert.Equal((false, "paused"), (two.SiloOf(1).Working, two.Doing(1).Facts[0]));
        Assert.Equal(("Alarm paused", "1"), (two.Doing(2).Title, two.Doing(2).Key));
        Assert.Equal($"Take out the breaching tool, takes {GearPlaces.SwapSeconds} s", two.Doing(1).Action);
        two.One(1);
        two.Run((GearPlaces.SwapSeconds * 10) + 1);
        Assert.Equal((false, "1", "Stop the countdown"), (two.SiloOf(1).BegunByOther, two.Doing(1).Key, two.Doing(1).Action));
        two.Key(1, true);
        two.Run(2);
        two.One(1);
        Assert.Equal((GuiKind.Card, 1, true), (two.Doing(1).Kind, two.SiloOf(1).StepsDone, two.SiloOf(1).Working));

        // The second is done and holds on; at the lock's card their hold is over, and it is the first's still.
        two.UntilStep(2, 1);
        two.Run(5);
        Assert.Equal((false, "your comrade is at it"), (two.SiloOf(2).Working, two.Card(2).Facts[0]));
        two.Key(1, false);
        two.Run(20);
        Assert.False(two.SiloOf(2).Working);
        Assert.False(two.SiloOf(1).BegunByOther);
        Assert.Equal(("E", "let go, then hold", "starts over"), (two.Card(2).Key, two.Card(2).KeySays, two.Card(2).Aside));
        two.Key(1, true);
        two.Run(5);
        Assert.True(two.SiloOf(1).Working);
    }

    // The same with the key held all through: 1 takes the tool out, and the step is the player's all the way.
    [Fact]
    public void TheToolComesOutWithTheKeyHeld()
    {
        var one = new TwoAtACell(Silo.Numbers);
        one.Key(1, true);
        one.UntilCounts(1);
        one.One(1);
        one.UntilStep(1, 1);
        one.UntilCounts(1);
        one.One(1);
        one.Run((GearPlaces.SwapSeconds * 10) + 1);
        one.One(1);
        Assert.Equal((GuiKind.Card, 1, true), (one.Doing(1).Kind, one.SiloOf(1).StepsDone, one.SiloOf(1).Working));
    }

    // I1: the work let go with little time left, E held over the tool: the countdown stands still all the way.
    [Fact]
    public void TakingTheToolOutWithELetGoDoesNotStartTheCountdownAgain()
    {
        var one = new TwoAtACell(Silo.Numbers);
        one.Key(1, true);
        one.UntilCounts(1);
        one.One(1);
        one.UntilStep(1, 1);
        one.UntilCounts(1);
        one.Run(80);
        one.Key(1, false);
        one.Run(2);
        var left = one.Doing(1).Title;
        one.Key(1, true);
        one.Run(100);
        Assert.Equal((left, "Stop the countdown"), (one.Doing(1).Title, one.Doing(1).Action));

        // N1: the countdown stopped, the same hold goes on with the player's own step.
        one.One(1);
        one.Run(2);
        Assert.Equal((GuiKind.Card, true, "hold"), (one.Doing(1).Kind, one.SiloOf(1).Working, one.Doing(1).KeySays));
    }

    // The pause of the countdown, asked of the cell: let go, it stands still however long; held again, it goes on; and a
    // swap of tools holds it too.
    [Fact]
    public void LettingGoAndSwappingPauseTheCountdownInTheCell()
    {
        var one = new TwoAtACell(Silo.Numbers);
        one.Hold(1, true);
        one.UntilCounts(1);
        one.Run(30);
        Assert.Equal("Cut lost in 7 s", one.Doing(1).Title);
        one.Hold(1, false);
        one.Run(1);
        var left = one.Doing(1).Title;
        one.Run(300);
        Assert.Equal((GuiKind.Countdown, left), (one.Doing(1).Kind, one.Doing(1).Title));
        Assert.Equal(("1", "Free the cut"), (one.Doing(1).Key, one.Doing(1).Action));
        one.Hold(1, true);
        one.Run(20);
        Assert.Equal("Cut lost in 5 s", one.Doing(1).Title);
        one.Swap(1);
        one.Run(1);
        left = one.Doing(1).Title;
        one.Run(30);
        Assert.Equal((GuiKind.Countdown, left), (one.Doing(1).Kind, one.Doing(1).Title));

        // The torch leaves the hand last, and answers until then.
        Assert.Equal(("1", "Free the cut"), (one.Doing(1).Key, one.Doing(1).Action));
        one.Run(200);
        Assert.Equal(GuiKind.Card, one.Doing(1).Kind);
    }

    // A cell whose lock is worn to half: its step runs to the end with no countdown. The cell tells today only the lock
    // it starts from, so what the client cannot be told is said in the report; told, the card promises nothing.
    [Fact]
    public void ALockWornToHalfNeverCountsInTheCellAndTheCardFollowsWhatIsTold()
    {
        var worn = new TwoAtACell(new SiloNumbers(Disturbances.LockAlarmDeadFromWearPercent, 1));
        worn.Hold(1, true);
        worn.UntilStep(1, 2);
        Assert.False(worn.HasCounted);
        var told = AtTheSilo with { Job = new JobNow(1, 0, false, 0, Step: 1, DoneSteps: 1, LockNow: 50, LockMax: 100) };
        Assert.DoesNotContain("alarm", GuiNow.Of(GuiMatch.StateOf(told), Learned.Nothing, false)[0].Why, StringComparison.Ordinal);
        Assert.Contains("alarm", GuiNow.Of(GuiMatch.StateOf(told with { Job = told.Job with { LockNow = 70 } }), Learned.Nothing, false)[0].Why, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWayIsTheServersAtWorkAndThePlayersBefore()
    {
        var job = new JobNow(0, 200, true, 0, (byte)WorkWay.Safe, Step: 0, DoneSteps: 0);
        var sees = AtTheSilo with { WayWanted = WorkWay.Fast, Job = job };
        Assert.Equal((WorkWay.Safe, 20), (GuiMatch.StateOf(sees).Silo!.Way, GuiMatch.StateOf(sees).Silo!.SecondsDone));
        var rests = GuiMatch.StateOf(sees with { Job = job with { Working = false } }).Silo!;

        // A sixth of the step is done, in whichever way it is counted.
        Assert.Equal((WorkWay.Fast, 40 / 6), (rests.Way, rests.SecondsDone));
        Assert.Equal(21, GuiMatch.StateOf(sees with { NowMs = 1500, JobAtMs = 0 }).Silo!.SecondsDone);
    }

    // The fault of the rehearsal of 22 December: the other window counted in its own way.
    [Fact]
    public void AStepBegunByAnotherCountsInTheirWayAndNoTimeIsShown()
    {
        var job = new JobNow(0, 320, false, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.CasingBinds, DisturbancePhase: (byte)DisturbancePhase.Counting, OtherHand: true, Step: 0, DoneSteps: 0, OthersOn: 1);
        var countdown = GuiMatch.StateOf(AtTheSilo with { Job = job }).Countdown!;
        Assert.Equal((true, null), (countdown.Comrades, countdown.SecondsLeft));
        Assert.Null(GuiMatch.StateOf(AtTheSilo with { Job = job, XCm = 0 }).Countdown);
        Assert.Null(GuiMatch.StateOf(AtTheSilo with { Job = job with { DisturbancePhase = (byte)DisturbancePhase.Answered } }).Countdown);
    }

    [Fact]
    public void AnOlderServerThatTellsNoStepsHasNoParty()
    {
        var silo = GuiMatch.StateOf(AtTheSilo with { Job = new JobNow(3, 0, false, 0) }).Silo!;
        Assert.Equal((3, null, false), (silo.StepsDone, silo.Party, silo.NeedsTwo));
        Assert.True(GuiMatch.StateOf(AtTheSilo with { Job = new JobNow(3, 0, false, 0, Step: 3, DoneSteps: 7) }).Silo!.NeedsTwo);
    }

    [Fact]
    public void OnlyWithARepairDoesFastBreakTheLock()
    {
        var job = new JobNow(1, 0, false, 0, Step: 1, DoneSteps: 1);
        Assert.False(GuiMatch.StateOf(AtTheSilo with { WayWanted = WorkWay.Fast, Job = job }).Silo!.BreaksLock);
        Assert.True(GuiMatch.StateOf(AtTheSilo with { WayWanted = WorkWay.Fast, Job = job with { LockNow = 70, LockMax = 100 } }).Silo!.BreaksLock);
        Assert.False(GuiMatch.StateOf(AtTheSilo with { WayWanted = WorkWay.Safe, Job = job with { LockNow = 70, LockMax = 100 } }).Silo!.BreaksLock);

        // A broken lock's repair still counts down: its alarm follows the silo's own figure.
        var repair = GuiMatch.StateOf(AtTheSilo with { Job = job with { Job = 1, Step = 2, LockNow = 0, LockMax = 100 } }).Silo!;
        Assert.Equal(DisturbanceKind.LockCountdown, repair.CanHappen!.Kind);
    }

    [Theory]
    [InlineData(0, 0, -100, GuiSide.Ahead)]
    [InlineData(0, 100, 0, GuiSide.Right)]
    [InlineData(0, -100, 0, GuiSide.Left)]
    [InlineData(0, 0, 100, GuiSide.Behind)]
    [InlineData(90, 100, 0, GuiSide.Ahead)]
    [InlineData(90, 0, 100, GuiSide.Right)]
    [InlineData(-90, 0, 100, GuiSide.Left)]
    [InlineData(180, 100, 0, GuiSide.Left)]
    public void TheSideIsAsThePlayerLooks(double looks, int xCm, int zCm, GuiSide side) =>
        Assert.Equal(side, GuiMatch.SideOf(Sees with { LooksDegrees = looks }, xCm, zCm));

    [Fact]
    public void APlayerBesideYouIsNoNewsAndABuoyIs()
    {
        var other = new OtherSeen(2, 2, 0, -GuiMatch.BesideCm, Perception.Seen);
        var sees = Sees with { Others = [other] };
        Assert.Null(GuiMatch.StateOf(sees).Notice);
        Assert.Equal(
            new Notice(NoticedBy.Player, 2, Channels.Light, GuiSide.Ahead),
            GuiMatch.StateOf(sees with { Others = [other with { ZCm = -GuiMatch.BesideCm - 1 }] }).Notice);
        Assert.Null(GuiMatch.StateOf(sees with { Others = [other with { ZCm = -9000, Notices = Perception.NotNoticed }] }).Notice);
        var atSilo = AtTheSilo with { Buoys = [new(1, (byte)Channels.Sound)], LooksDegrees = 90 };
        Assert.Equal(new Notice(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Behind), GuiMatch.StateOf(atSilo).Notice);
        Assert.Null(GuiMatch.StateOf(atSilo with { Buoys = [new(1, 0)] }).Notice);
    }

    [Fact]
    public void WhoAimsIsSaidAsTheHelmetTells()
    {
        var sees = Sees with { Others = [new(3, 3, -3000, 4000, AimPercent: 40), new(2, 2, 0, 100, AimPercent: 30)] };
        Assert.Equal(new AimedAt(40, null), GuiMatch.StateOf(sees).AimedAt);
        Assert.Equal(new AimedAt(40, (GuiSide.Behind, 50)), GuiMatch.StateOf(sees with { Helmet = HelmetKind.Sensor }).AimedAt);
        Assert.Null(GuiMatch.StateOf(Sees with { Others = [new(3, 3, 0, 0)] }).AimedAt);
    }

    [Fact]
    public void WhatIsMarkedIsShotWithOne()
    {
        var sees = Sees with { Others = [new(2, 2, 0, -5000)], TargetId = 2, AimPercent = 40, NowMs = 10_000, Carried = [Tool with { Place = GearPlace.Tool }] };
        var state = GuiMatch.StateOf(sees);
        Assert.Equal((new Target(2, 40), "Aimed shot", 0), (state.Target, Assert.Single(state.InHand).Name, state.InHand[0].ReadyInSeconds));
        Assert.Equal(AimedShot.CooldownTurns / 10, GuiMatch.StateOf(sees with { ShotAtMs = 10_000 }).InHand[0].ReadyInSeconds);
        Assert.Equal(1, GuiMatch.StateOf(sees with { ShotAtMs = 10_000 - ((AimedShot.CooldownTurns - 1) * TurnMs) }).InHand[0].ReadyInSeconds);
        Assert.Equal(["Stop the countdown"], GuiMatch.StateOf(sees with { TargetId = 0 }).InHand.Select(a => a.Name));
        Assert.Null(GuiMatch.StateOf(sees with { TargetId = 9 }).Target);

        // While something counts 1 answers it, and Alt does not name it a second time for the shot.
        var counts = AtTheSilo with
        {
            Others = [new(2, 2, 0, -5000)], TargetId = 2, Carried = sees.Carried,
            Job = new JobNow(1, 170, true, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting, Step: 1, DoneSteps: 1),
        };
        Assert.Equal(["Stop the countdown"], GuiMatch.StateOf(counts).InHand.Select(a => a.Name));
    }

    // What one has clicked is what E is for, also when something else lies nearer the feet; beyond the hand's reach it is the nearer again.
    [Fact]
    public void TheMarkedThingComesBeforeTheNearer()
    {
        var pack = CrateRecipeWire.Of(CellThings.Pack);
        ClientSees With(int farther, int marked) => Sees with { Things = [new(4, 60, 0, pack), new(5, farther, 0, pack)], Marked = new(PointedKind.Thing, marked) };
        Assert.Equal(4, GuiMatch.ThingNear(With(150, 0))!.Value.Id);
        Assert.Equal(5, GuiMatch.ThingNear(With(150, 5))!.Value.Id);
        Assert.Equal(5, GuiMatch.ThingNear(With(Cell.PickUpReachCm, 5))!.Value.Id);
        Assert.Equal(4, GuiMatch.ThingNear(With(Cell.PickUpReachCm + 1, 5))!.Value.Id);
        Assert.Equal(4, GuiMatch.ThingNear(With(150, 5) with { Carried = [new(5, CellThings.Pack, GearPlace.None)] })!.Value.Id);
        Assert.Equal((true, true, false), (GuiMatch.StateOf(With(150, 4)).MarkedIsInReach, GuiMatch.StateOf(With(150, 5)).MarkedIsInReach, GuiMatch.StateOf(With(201, 5)).MarkedIsInReach));
        Assert.Equal(new Pointed(PointedKind.Thing, 5), GuiMatch.StateOf(With(201, 5)).Marked);
        Assert.Equal((default, false), (GuiMatch.StateOf(Sees).Marked, GuiMatch.StateOf(Sees).MarkedIsInReach));
    }

    // It stands beside the old screen too, where E is for the same one; the person has the old frame there.
    [Fact]
    public void WhatIsMarkedIsShownBesideTheOldScreenToo()
    {
        var state = GuiMatch.WithoutOldLines(new() { Marked = new(PointedKind.Silo), MarkedIsInReach = true, Target = new(2, 72), Silo = new(1, WorkWay.Fast, Silo.Ore) });
        var item = Assert.Single(GuiNow.Of(state, Learned.Nothing, false));
        Assert.Equal((GuiKind.Marked, new Pointed(PointedKind.Silo)), (item.Kind, item.Marks));
    }

    [Fact]
    public void ThingsAndComradesAreThoseWithinReach()
    {
        var pack = CrateRecipeWire.Of(CellThings.Pack);
        var sees = Sees with { Things = [new(4, 150, 0, pack), new(5, Cell.PickUpReachCm + 1, 0, pack)], Others = [new(2, 2, Cell.GiveReachCm, 0) { AtStep = 1 }], Carried = [Tool, Torch] };
        Assert.Equal(4, GuiMatch.ThingNear(sees)!.Value.Id);
        Assert.Null(GuiMatch.ThingNear(sees with { Carried = [Tool with { Id = 4 }] }));
        Assert.Null(GuiMatch.ThingNear(sees with { Things = [new(4, 0, 0, default)] }));
        Assert.Equal((2, 7), (GuiMatch.ToGive(sees)!.Value.To.Id, GuiMatch.ToGive(sees)!.Value.Thing.Id));
        Assert.Null(GuiMatch.ToGive(sees with { Others = [new(2, 2, Cell.GiveReachCm + 1, 0) { AtStep = 1 }] }));
        Assert.Null(GuiMatch.ToGive(sees with { Carried = [Tool with { Place = GearPlace.Tool }] }));
        Assert.Equal(new ComradeHere(2, ThingKind.Tool), GuiMatch.StateOf(sees).Comrade);
    }

    // He who keeps watch is no comrade: he takes nothing, and hides nobody who does, however near he stands.
    [Fact]
    public void NoCardOffersToGiveHimAnything()
    {
        OtherSeen he = new(Watch.Id, Watch.Place, 200, 0) { AtStep = 1 };
        var sees = Sees with { Others = [he], Carried = [Tool, Torch] };
        Assert.Null(GuiMatch.ToGive(sees));
        Assert.Null(GuiMatch.StateOf(sees).Comrade);
        Assert.DoesNotContain(GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, true), i => i.Does == GuiDo.Give);
        Assert.Equal(2, GuiMatch.ToGive(sees with { Others = [he, new(2, 2, Cell.GiveReachCm, 0) { AtStep = 1 }] })!.Value.To.Id);

        // The old screen's key gives to whoever stands nearest, and he is not asked there either.
        Assert.Contains("var players = others.Where(o => o.Key != Watch.Id).Select(", ClientProject.RepoFile("client", "Match.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheWheelGoesThroughTheBagAndStopsAtItsEnds()
    {
        var sees = Sees with { BagOpen = true, Carried = [Tool, Torch, new(9, CellThings.Pack, GearPlace.Tool)] };
        Assert.Equal(7, GuiMatch.ChosenIn(sees)!.Id);
        Assert.Equal(0, GuiMatch.StateOf(sees).ChosenSlot);
        Assert.Equal((1, 0), (GuiMatch.ChooseNext(sees, up: false), GuiMatch.ChooseNext(sees, up: true)));
        Assert.Equal(1, GuiMatch.ChooseNext(sees with { ChosenSlot = 1 }, up: false));
        Assert.Equal(0, GuiMatch.ChooseNext(Sees, up: false));
        Assert.Null(GuiMatch.StateOf(sees with { BagOpen = false }).ChosenSlot);
        Assert.Null(GuiMatch.StateOf(Sees with { BagOpen = true }).ChosenSlot);

        // From filled slot to filled slot, over the empty ones, and over the ore as well.
        var apart = sees with { Ore = 10, Slots = [new(2, ThingKind.Torch, [8], 0), new(9, null, [], 10), new(15, ThingKind.Tool, [7], 0)], ChosenSlot = 9 };
        Assert.Equal((15, 2), (GuiMatch.ChooseNext(apart, up: false), GuiMatch.ChooseNext(apart, up: true)));
        Assert.Null(GuiMatch.ChosenIn(apart));
        Assert.Equal(7, GuiMatch.ChosenIn(apart with { ChosenSlot = 15 })!.Id);
    }

    // The mouse on an empty square, or a thing that comes into the bag, moves the choice nowhere. What was chosen and is gone
    // gives it to the first; and there it stays, whatever comes to lie where it was.
    [Fact]
    public void TheChoiceStaysWhereItWas()
    {
        BagSlot torch = new(2, ThingKind.Torch, [8], 0), tool = new(5, ThingKind.Tool, [7], 0);
        var sees = Sees with { BagOpen = true, Carried = [Tool, Torch], Slots = [torch, tool], ChosenSlot = 5 };
        Assert.Equal((2, 5, 5), (GuiMatch.Choose(sees, 2), GuiMatch.Choose(sees, 3), GuiMatch.Choose(sees, null)));
        Assert.Equal(5, GuiMatch.Choose(sees with { Carried = [Tool, Torch, new(9, CellThings.Cassette, GearPlace.None)], Slots = [new(0, ThingKind.Cassette, [9], 0), torch, tool] }, null));

        var gone = sees with { Carried = [Torch], Slots = [torch] };
        Assert.Equal((2, 8), (GuiMatch.Choose(gone, null), GuiMatch.ChosenIn(gone)!.Id));
        Assert.Equal(2, GuiMatch.StateOf(gone).ChosenSlot);
        Assert.Equal(5, GuiMatch.Choose(Sees with { ChosenSlot = 5 }, null));
    }

    [Fact]
    public void TheScreenIsToldWhatLiesInEachSlot()
    {
        ThingCarried[] packs = [new(11, CellThings.Pack, GearPlace.None, 250), new(12, CellThings.Pack, GearPlace.None, 500)];
        var sees = Sees with { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, .. packs, Torch], Ore = 60 };
        BagSlotHere[] inOrder = [new(0, CellThings.Pack, 2, 250) { AllWh = 750 }, new(1, GearThings.CuttingTorch, 1, 0), new(2, null, 50, 0), new(3, null, 10, 0)];
        Assert.Equal(inOrder, GuiMatch.StateOf(sees).Slots);

        var put = sees with { Ore = 0, Slots = [new(4, ThingKind.Torch, [8], 0), new(6, ThingKind.Pack, [12, 11], 0)] };
        Assert.Equal([new(4, GearThings.CuttingTorch, 1, 0), new BagSlotHere(6, CellThings.Pack, 2, 500) { AllWh = 750 }], GuiMatch.StateOf(put).Slots);
    }

    [Fact]
    public void AMoveIsASwapWhenTheHandIsFull()
    {
        var sees = Sees with { Carried = [Tool, Torch with { Place = GearPlace.Tool }], MovingId = 7, MovingTo = GearPlace.Tool, MovingTurnsLeft = 25, NowMs = 600 };
        Assert.Equal(new Coming(ThingKind.Tool, 2) { Swaps = true }, GuiMatch.StateOf(sees).Coming);
        Assert.Equal(1, GuiMatch.StateOf(sees with { NowMs = 9000 }).Coming!.SecondsLeft);
        Assert.False(GuiMatch.StateOf(sees with { Carried = [Tool] }).Coming!.Swaps);
        Assert.Null(GuiMatch.StateOf(sees with { MovingId = 0 }).Coming);
        Assert.Null(GuiMatch.StateOf(sees with { MovingId = 99 }).Coming);
    }

    [Fact]
    public void TheLampIsAsTheOldLineHasIt()
    {
        ThingCarried cell = new(3, CellThings.Pack, GearPlace.None, 28);
        LampNow? Lamp(int id, params ThingCarried[] carried) => GuiMatch.StateOf(Sees with { LampWanted = true, LampThingId = id, Carried = carried }).Lamp;
        Assert.Null(GuiMatch.StateOf(Sees with { Carried = [cell] }).Lamp);
        Assert.Equal(new LampNow(LampIs.On, 28), Lamp(3, cell));
        Assert.Equal(new LampNow(LampIs.Lighting), Lamp(0, cell));
        Assert.Equal(new LampNow(LampIs.Empty), Lamp(0, cell with { ChargeWh = 0 }));
        Assert.Equal(new LampNow(LampIs.NoCell), Lamp(0, Tool));
    }

    [Fact]
    public void OneWhoIsDownIsToldSo()
    {
        Assert.Equal(WordKind.Down, GuiMatch.StateOf(Sees with { Suit = new(0, BodyState.Downed) }).Word!.Kind);
        Assert.Null(GuiMatch.StateOf(Sees with { Suit = new(0, BodyState.Damaged) }).Word);
        Assert.Equal(WordKind.Lost, GuiMatch.StateOf(Sees with { Suit = new(0, BodyState.Downed), Word = new(WordKind.Lost) }).Word!.Kind);
    }

    // I6: the server does not count the work of one who is down, nor give or take their things.
    [Fact]
    public void OneWhoIsDownIsOfferedNothing()
    {
        var sees = AtTheSilo with
        {
            Suit = new(0, BodyState.Downed), Carried = [Tool, Torch], Others = [new(2, 2, AtTheSilo.XCm, AtTheSilo.ZCm) { AtStep = 1 }], Things = [new(4, AtTheSilo.XCm, AtTheSilo.ZCm, CrateRecipeWire.Of(CellThings.Pack))],
            Job = new JobNow(1, 170, true, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting, Step: 1, DoneSteps: 1),
        };
        var state = GuiMatch.StateOf(sees);
        Assert.Equal((null, null, null, null), (state.Silo, state.Thing, state.Comrade, state.Countdown));
        Assert.Equal(GuiDo.None, GuiNow.EDoes(GuiNow.Of(state, Learned.Nothing, false)));
        state = GuiMatch.StateOf(sees with { Suit = new(0, BodyState.Damaged) });
        Assert.All(new object?[] { state.Silo, state.Thing, state.Comrade, state.Countdown }, Assert.NotNull);
    }

    // I4: nothing is counted further than the server has told, and no one is said to see or aim who was last seen to.
    [Fact]
    public void ASilentServersClocksStandStill()
    {
        var sees = AtTheSilo with
        {
            WorldAtMs = 2_000, NowMs = 2_000, Carried = [Tool], MovingId = Tool.Id, MovingTo = GearPlace.Tool, MovingTurnsLeft = 40,
            Others = [new(2, 2, AtTheSilo.XCm, AtTheSilo.ZCm - 5000, Perception.Seen, 40)], TargetId = 2, Buoys = [new(1, (byte)Channels.Sound)],
            Job = new JobNow(1, 150, true, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting, Step: 1, DoneSteps: 1),
        };
        var last = GuiMatch.StateOf(sees);
        Assert.Equal((8, 17, 2), (last.Countdown!.SecondsLeft, last.Silo!.SecondsDone, last.Coming!.SecondsLeft));
        Assert.All(new object?[] { last.Notice, last.AimedAt, last.Target }, Assert.NotNull);
        var silent = GuiMatch.StateOf(sees with { NowMs = 30_000, Word = new(WordKind.Silent, 28) });
        Assert.Equal((last.Countdown, last.Silo, last.Coming), (silent.Countdown, silent.Silo, silent.Coming));
        Assert.Equal((null, null, null), (silent.Notice, silent.AimedAt, silent.Target));

        // A message newer than the world's own counts from itself.
        Assert.Equal(15, GuiMatch.StateOf(sees with { NowMs = 30_000, JobAtMs = 2_050 }).Silo!.SecondsDone);
    }

    [Fact]
    public void SomeoneHearsWithinTheSafeWaysReach()
    {
        var reach = (int)Safely.HearingCm(Silo.Steps[0]);
        bool Hears(int xCm) => GuiMatch.StateOf(AtTheSilo with { Others = [new(2, 2, xCm, Silo.ZCm)] }).Silo!.SomeoneHears;
        Assert.Equal((true, false), (Hears(Silo.XCm - reach), Hears(Silo.XCm - reach - 1)));
    }

    [Fact]
    public void WhileThePlayerIsNotInTheWorldNothingElseIsShown()
    {
        foreach (var kind in new[] { WordKind.Connecting, WordKind.MakingGround, WordKind.Lost })
        {
            Assert.Equal([GuiKind.Word], GuiNow.Of(GuiMatch.StateOf(AtTheSilo with { Word = new(kind) }), Learned.Nothing, true).Select(i => i.Kind));
        }

        Assert.Contains(GuiNow.Of(GuiMatch.StateOf(AtTheSilo with { Word = new(WordKind.Silent, 9) }), Learned.Nothing, false), i => i.Kind == GuiKind.Card);
    }

    [Fact]
    public void TheToolWantedIsTheOneThatAnswers()
    {
        Assert.Equal(ThingKind.Torch, GuiMatch.ToolWanted(new() { Silo = new(0, WorkWay.Safe, 1000) }));
        Assert.Equal(ThingKind.Tool, GuiMatch.ToolWanted(new() { Silo = new(0, WorkWay.Safe, 1000), Countdown = new(DisturbanceKind.LockCountdown, null) }));
        Assert.Null(GuiMatch.ToolWanted(new() { Silo = new(3, WorkWay.Safe, 1000) }));
        Assert.Null(GuiMatch.ToolWanted(new() { Silo = new(4, WorkWay.Safe, 1000) }));
        Assert.Equal(7, GuiMatch.InBagOf(Sees with { Carried = [Torch, Tool] }, ThingKind.Tool)!.Id);
    }

    [Fact]
    public void TheWheelUpIsFasterAndDownSlowerAndTheEndsStay()
    {
        Assert.Equal([WorkWay.Safe, WorkWay.Fast, WorkWay.Fast], new[] { WorkWay.Quiet, WorkWay.Safe, WorkWay.Fast }.Select(w => GuiMatch.WheelTo(w, up: true)));
        Assert.Equal([WorkWay.Quiet, WorkWay.Quiet, WorkWay.Safe], new[] { WorkWay.Quiet, WorkWay.Safe, WorkWay.Fast }.Select(w => GuiMatch.WheelTo(w, up: false)));
    }
}

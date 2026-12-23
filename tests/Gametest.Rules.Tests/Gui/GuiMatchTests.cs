using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The screen's state from what the client has been told, and the job as a real cell tells it.
public class GuiMatchTests
{
    private const int TurnMs = 100;
    private static readonly ClientSees AtTheSilo = new() { HasSilo = true, XCm = Silo.XCm - 200, ZCm = Silo.ZCm };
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

    // Two at a real cell from first to last: what each of the two screens says at each stage.
    [Fact]
    public void TwoPlayTheSiloAndEachIsToldWhatTheOtherDoes()
    {
        var two = new TwoAtACell(Silo.Numbers);
        two.Hold(1, true);
        two.Run(5);
        Assert.Equal((true, 0), (two.SiloOf(1).Working, two.SiloOf(1).StepsDone));
        Assert.Equal(["your comrade is at it"], two.Card(2).Facts);
        two.Hold(2, true);
        two.Run(5);
        Assert.Equal(["your comrade is at it"], two.Card(2).Facts);
        two.Hold(2, false);
        two.UntilCounts(1);
        Assert.Equal(("1", "Cool the Cut", "10 s"), (two.Doing(1).Key, two.Doing(1).Title, two.Doing(1).Facts[0]));
        Assert.Equal(["in your comrade's step"], two.Doing(2).Facts);
        two.Answer(1);
        two.UntilStep(1, 1);

        // The casing done, both hold, and each has a step of their own.
        two.Hold(2, true);
        two.Run(3);
        Assert.Equal(("Bypass the lock", "Release the vessel"), (two.Card(1).Title, two.Card(2).Title));
        Assert.Equal(["The casing: done", "The lock: you", "The ore tank: your comrade", "The lift: takes both"], two.Steps(1));
        Assert.Equal(["The casing: done", "The lock: your comrade", "The ore tank: you", "The lift: takes both"], two.Steps(2));

        // The lock counts in the first's step. The second answers it, with their own work going on.
        two.UntilCounts(1);
        Assert.Equal((GuiKind.Countdown, "in your comrade's step"), (two.Doing(2).Kind, two.Doing(2).Facts[0]));
        Assert.Equal("10 s", two.Doing(1).Facts[0]);
        two.Answer(2);
        two.Run(1);
        Assert.Equal((GuiKind.Card, "Bypass the lock"), (two.Doing(1).Kind, two.Doing(1).Title));
        Assert.True(two.SiloOf(2).Working);

        // Alone at the lift the first waits, and the second is told so.
        two.UntilStep(1, 3);
        two.Hold(2, false);
        two.Run(3);
        Assert.Equal("waits for your comrade", two.Card(1).Facts[1]);
        Assert.Contains("your comrade waits", two.Card(2).Facts);
        two.Hold(2, true);
        two.Run(3);
        Assert.All([1, 2], p => Assert.Contains("together", two.Card(p).Facts));
        two.UntilStep(1, 4);
        Assert.All([1, 2], p => Assert.Equal(("The silo is open", "you hold 450 ore"), (two.Card(p).Title, two.Card(p).Facts[0])));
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
        Assert.Equal("7 s", one.Doing(1).Facts[0]);
        one.Hold(1, false);
        one.Run(1);
        var left = one.Doing(1).Facts[0];
        one.Run(300);
        Assert.Equal((GuiKind.Countdown, left), (one.Doing(1).Kind, one.Doing(1).Facts[0]));
        Assert.StartsWith("Press [1] to free your cut. It pauses until you work again.", one.Doing(1).Why, StringComparison.Ordinal);
        one.Hold(1, true);
        one.Run(20);
        Assert.Equal("5 s", one.Doing(1).Facts[0]);
        one.Swap(1);
        one.Run(1);
        left = one.Doing(1).Facts[0];
        one.Run(30);
        Assert.Equal((GuiKind.Countdown, left), (one.Doing(1).Kind, one.Doing(1).Facts[0]));

        // The torch leaves the hand last, and answers until then.
        Assert.StartsWith("Press [1] to free your cut. It pauses until you work again.", one.Doing(1).Why, StringComparison.Ordinal);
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
        Assert.Equal(side, GuiMatch.SideOf(new() { LooksDegrees = looks }, xCm, zCm));

    [Fact]
    public void APlayerBesideYouIsNoNewsAndABuoyIs()
    {
        var other = new OtherSeen(2, 2, 0, -GuiMatch.BesideCm, Perception.Seen);
        var sees = new ClientSees { Others = [other] };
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
        var sees = new ClientSees { Others = [new(3, 3, -3000, 4000, AimPercent: 40), new(2, 2, 0, 100, AimPercent: 30)] };
        Assert.Equal(new AimedAt(40, null), GuiMatch.StateOf(sees).AimedAt);
        Assert.Equal(new AimedAt(40, (GuiSide.Behind, 50)), GuiMatch.StateOf(sees with { Helmet = HelmetKind.Sensor }).AimedAt);
        Assert.Null(GuiMatch.StateOf(new() { Others = [new(3, 3, 0, 0)] }).AimedAt);
    }

    [Fact]
    public void WhatIsMarkedIsShotWithOne()
    {
        var sees = new ClientSees { Others = [new(2, 2, 0, -5000)], TargetId = 2, AimPercent = 40, NowMs = 10_000, Carried = [Tool with { Place = GearPlace.Tool }] };
        var state = GuiMatch.StateOf(sees);
        Assert.Equal((new Target(2, 40), "Aimed shot", 0), (state.Target, Assert.Single(state.InHand).Name, state.InHand[0].ReadyInSeconds));
        Assert.Equal(AimedShot.CooldownTurns / 10, GuiMatch.StateOf(sees with { ShotAtMs = 10_000 }).InHand[0].ReadyInSeconds);
        Assert.Equal(1, GuiMatch.StateOf(sees with { ShotAtMs = 10_000 - ((AimedShot.CooldownTurns - 1) * TurnMs) }).InHand[0].ReadyInSeconds);
        Assert.Equal(["Freeze the Counter", "Read the Lock"], GuiMatch.StateOf(sees with { TargetId = 0 }).InHand.Select(a => a.Name));
        Assert.Null(GuiMatch.StateOf(sees with { TargetId = 9 }).Target);
    }

    [Fact]
    public void ThingsAndComradesAreThoseWithinReach()
    {
        var pack = CrateRecipeWire.Of(CellThings.Pack);
        var sees = new ClientSees { Things = [new(4, 150, 0, pack), new(5, Cell.PickUpReachCm + 1, 0, pack)], Others = [new(2, 2, Cell.GiveReachCm, 0)], Carried = [Tool, Torch] };
        Assert.Equal(4, GuiMatch.ThingNear(sees)!.Value.Id);
        Assert.Null(GuiMatch.ThingNear(sees with { Carried = [Tool with { Id = 4 }] }));
        Assert.Null(GuiMatch.ThingNear(sees with { Things = [new(4, 0, 0, default)] }));
        Assert.Equal((2, 7), (GuiMatch.ToGive(sees)!.Value.To.Id, GuiMatch.ToGive(sees)!.Value.Thing.Id));
        Assert.Null(GuiMatch.ToGive(sees with { Others = [new(2, 2, Cell.GiveReachCm + 1, 0)] }));
        Assert.Null(GuiMatch.ToGive(sees with { Carried = [Tool with { Place = GearPlace.Tool }] }));
        Assert.Equal(new ComradeHere(2, ThingKind.Tool), GuiMatch.StateOf(sees).Comrade);
    }

    [Fact]
    public void TheWheelGoesThroughTheBagAndStopsAtItsEnds()
    {
        var sees = new ClientSees { BagOpen = true, Carried = [Tool, Torch, new(9, CellThings.Pack, GearPlace.Tool)] };
        Assert.Equal(7, GuiMatch.ChosenIn(sees)!.Id);
        Assert.Equal([true, false, false], GuiMatch.StateOf(sees).Carried.Select(c => c.Chosen));
        Assert.Equal((8, 7), (GuiMatch.ChooseNext(sees, up: false), GuiMatch.ChooseNext(sees, up: true)));
        Assert.Equal(8, GuiMatch.ChooseNext(sees with { ChosenId = 8 }, up: false));
        Assert.Equal(0, GuiMatch.ChooseNext(new(), up: false));
        Assert.DoesNotContain(GuiMatch.StateOf(sees with { BagOpen = false }).Carried, c => c.Chosen);
    }

    [Fact]
    public void AMoveIsASwapWhenTheHandIsFull()
    {
        var sees = new ClientSees { Carried = [Tool, Torch with { Place = GearPlace.Tool }], MovingId = 7, MovingTo = GearPlace.Tool, MovingTurnsLeft = 25, NowMs = 600 };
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
        LampNow? Lamp(int id, params ThingCarried[] carried) => GuiMatch.StateOf(new() { LampWanted = true, LampThingId = id, Carried = carried }).Lamp;
        Assert.Null(GuiMatch.StateOf(new() { Carried = [cell] }).Lamp);
        Assert.Equal(new LampNow(LampIs.On, 28), Lamp(3, cell));
        Assert.Equal(new LampNow(LampIs.Lighting), Lamp(0, cell));
        Assert.Equal(new LampNow(LampIs.Empty), Lamp(0, cell with { ChargeWh = 0 }));
        Assert.Equal(new LampNow(LampIs.NoCell), Lamp(0, Tool));
    }

    [Fact]
    public void OneWhoIsDownIsToldSo()
    {
        Assert.Equal(WordKind.Down, GuiMatch.StateOf(new() { Suit = new(0, BodyState.Downed) }).Word!.Kind);
        Assert.Null(GuiMatch.StateOf(new() { Suit = new(0, BodyState.Damaged) }).Word);
        Assert.Equal(WordKind.Lost, GuiMatch.StateOf(new() { Suit = new(0, BodyState.Downed), Word = new(WordKind.Lost) }).Word!.Kind);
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
        Assert.Equal(7, GuiMatch.InBagOf(new() { Carried = [Torch, Tool] }, ThingKind.Tool)!.Id);
    }

    [Fact]
    public void TheWheelUpIsFasterAndDownSlowerAndTheEndsStay()
    {
        Assert.Equal([WorkWay.Safe, WorkWay.Fast, WorkWay.Fast], new[] { WorkWay.Quiet, WorkWay.Safe, WorkWay.Fast }.Select(w => GuiMatch.WheelTo(w, up: true)));
        Assert.Equal([WorkWay.Quiet, WorkWay.Quiet, WorkWay.Safe], new[] { WorkWay.Quiet, WorkWay.Safe, WorkWay.Fast }.Select(w => GuiMatch.WheelTo(w, up: false)));
    }
}

using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What the few keys do.
public class GuiKeysTests
{
    [Fact]
    public void ATapDoesWhatTheCardSaysOnce()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.PickUp, Look(e, true, GuiDo.PickUp));
        Assert.Equal(GuiDo.None, Look(e, true, GuiDo.PickUp));
        Assert.Equal(GuiDo.None, Look(e, false, GuiDo.PickUp));
        Assert.Equal(GuiDo.PickUp, Look(e, true, GuiDo.PickUp));
        Assert.False(e.Works);
    }

    [Fact]
    public void WorkIsHeldAndGoesOnThroughEverythingUntilTheKeyIsLetGo()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.None, Look(e, true, GuiDo.Work));
        Assert.True(e.Works);
        Look(e, true, GuiDo.TakeOut);
        Assert.True(e.Works);
        Look(e, true, GuiDo.None);
        Assert.True(e.Works);
        Look(e, false, GuiDo.Work);
        Assert.False(e.Works);
    }

    // The tool that the work needs, and then the work, in one hold.
    [Fact]
    public void HeldOverTheToolItWorksWhenTheToolIsThere()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.TakeOut, Look(e, true, GuiDo.TakeOut));
        Look(e, true, GuiDo.None);
        Assert.False(e.Works);
        Look(e, true, GuiDo.Work);
        Assert.True(e.Works);
    }

    // A thing picked up beside the silo does not begin a step, which could undo a comrade's.
    [Fact]
    public void HeldOverAnythingElseItNeverWorks()
    {
        foreach (var does in new[] { GuiDo.PickUp, GuiDo.Give, GuiDo.PutOn, GuiDo.Cross, GuiDo.ThrowAway, GuiDo.None })
        {
            var e = new EKey();
            Look(e, true, does);
            Look(e, true, GuiDo.Work);
            Assert.False(e.Works);
        }
    }

    // The card says "let go, then" while the key is still down from the lift.
    [Fact]
    public void AHoldThroughTheLiftTakesNothing()
    {
        var state = new GuiState { Silo = new SiloHere(4, WorkWay.Fast, 25) { Holds = 475 }, Ore = 475, Carried = [new(GearThings.TestTool, GearPlace.None)] };
        var key = new EKey();
        Assert.Equal(GuiDo.None, Look(key, true, GuiDo.Work, nowMs: 1_000));
        Assert.True(key.Works);

        Assert.Equal(GuiDo.None, key.Look(down: true, AtTheRest(), state, 21_000));
        Assert.False(key.Works);
        Assert.Equal(EHeld.Over, key.Held);
        Assert.Equal("let go, then", AtTheRest()[0].KeySays);

        _ = key.Look(down: false, AtTheRest(), state, 21_100);
        Assert.Equal(GuiDo.OpenBeside, key.Look(down: true, AtTheRest(), state, 21_200));

        // And held on from there it neither takes again nor begins on the lock.
        Assert.Equal(GuiDo.None, key.Look(down: true, AtTheRest(), state, 22_000));
        Look(key, true, GuiDo.TakeOver, nowMs: 23_000);
        Look(key, true, GuiDo.Work, nowMs: 24_000);
        Assert.Equal((false, EHeld.Over), (key.Works, key.Held));

        IReadOnlyList<GuiItem> AtTheRest() => GuiNow.Of(state with { E = key.Held }, Learned.Nothing, false);
    }

    // A question ends a hold for good: neither under it nor when it is answered does the key work on.
    [Fact]
    public void AHoldEndsAtAQuestion()
    {
        var state = new GuiState { BagOpen = true, Ore = 75, ChosenSlot = 0, ThrowsAway = new(0, null, 75, 0) };
        var key = new EKey();
        Look(key, true, GuiDo.Work, nowMs: 1_000);
        Assert.True(key.Works);
        Assert.Equal(GuiDo.None, key.Look(down: true, GuiNow.Of(state, Learned.Nothing, false), state, 2_000));
        Assert.Equal((false, EHeld.Over), (key.Works, key.Held));
        Look(key, true, GuiDo.Work, nowMs: 3_000);
        Assert.False(key.Works);
    }

    // A comrade fetches the rest while the key is still down: the card is then the lock's repair, which nobody has pressed for.
    [Fact]
    public void AHoldStoppedAtTheOreDoesNotWakeForTheRepair()
    {
        var state = new GuiState { Silo = new SiloHere(0, WorkWay.Safe, 25) { Job = JobKind.Repair, Lock = new(0, 100), Holds = 475 }, Ore = 475 };
        var key = new EKey();
        Look(key, true, GuiDo.Work, nowMs: 1_000);
        Assert.Equal(GuiDo.OpenBeside, GuiNow.EDoes(Screen()));
        _ = key.Look(down: true, Screen(), state, 21_000);
        Assert.False(key.Works);

        state = state with { Silo = state.Silo with { Ore = 0 } };
        Assert.Equal(GuiDo.Work, GuiNow.EDoes(Screen()));
        _ = key.Look(down: true, Screen(), state, 22_000);
        Assert.False(key.Works);
        Assert.Equal("let go, then hold", Screen()[0].KeySays);

        _ = key.Look(down: false, Screen(), state, 22_100);
        _ = key.Look(down: true, Screen(), state, 22_200);
        Assert.True(key.Works);

        IReadOnlyList<GuiItem> Screen() => GuiNow.Of(state with { E = key.Held }, Learned.Nothing, false);
    }

    // C1: the hold ends at a step that the comrade has or has begun, and only a new press takes that one.
    [Theory]
    [InlineData(GuiDo.Wait)]
    [InlineData(GuiDo.TakeOver)]
    public void AHoldEndsAtTheComradesStep(GuiDo theirs)
    {
        var e = new EKey();
        Look(e, true, GuiDo.Work);
        Look(e, true, theirs);
        Assert.False(e.Works);
        Look(e, true, GuiDo.TakeOver);
        Assert.False(e.Works);

        // Nor does the hold that took the tool out begin with theirs.
        Look(e, false, GuiDo.TakeOut);
        Look(e, true, GuiDo.TakeOut);
        Look(e, true, theirs);
        Assert.False(e.Works);
    }

    [Fact]
    public void ANewPressTakesTheStepOverAndHoldsItOnce()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.None, Look(e, true, GuiDo.TakeOver));
        Assert.True(e.Works);

        // Until the server has said whose it is, the screen still says that the comrade has begun it.
        Look(e, true, GuiDo.TakeOver);
        Assert.True(e.Works);
        Look(e, true, GuiDo.Work);
        Assert.True(e.Works);

        // The next step is another: that the comrade has begun it too is not what this press was made for.
        Look(e, true, GuiDo.TakeOver);
        Assert.False(e.Works);
    }

    // The owner's rule, 24 December 2026: only a new press takes over. One that was made for it is spent once the comrade is back.
    [Fact]
    public void APressThatTookOverIsSpentWhenTheComradeIsBack()
    {
        var e = new EKey();
        Look(e, true, GuiDo.TakeOver);
        Assert.True(e.Works);
        Look(e, true, GuiDo.Wait);
        Assert.False(e.Works);
        Look(e, true, GuiDo.TakeOver);
        Assert.False(e.Works);
        Look(e, false, GuiDo.TakeOver);
        Look(e, true, GuiDo.TakeOver);
        Assert.True(e.Works);
    }

    // N1 again: a countdown in the comrade's step does not keep a hold from the player's own.
    [Fact]
    public void AHoldBeginsAgainWhileSomethingOfTheComradesCounts()
    {
        var theirs = new GuiState { Silo = new(2, WorkWay.Safe, Silo.Ore) { Party = new(1, 0b010, true) }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } };
        var e = new EKey();
        Look(e, true, GuiDo.Wait);
        Assert.False(e.Works);
        Assert.Equal(GuiDo.Work, GuiNow.EDoes(GuiNow.Of(theirs, Learned.Nothing, false)));
        e.Look(true, GuiNow.Of(theirs, Learned.Nothing, false), theirs, 0);
        Assert.True(e.Works);
    }

    [Fact]
    public void APressWhileTheComradeWorksDoesNothingEvenWhenTheyLetGo()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.None, Look(e, true, GuiDo.Wait));
        Look(e, true, GuiDo.TakeOver);
        Assert.False(e.Works);
    }

    // N1: where nothing of anybody's can be lost, a hold that was made for work begins again by itself: at the lift, and at
    // a step that no one else has begun. Both are what the card offers as the player's own work.
    [Theory]
    [InlineData(GuiDo.Work, GuiDo.Wait)]
    [InlineData(GuiDo.Work, GuiDo.TakeOver)]
    [InlineData(GuiDo.Wait, GuiDo.Wait)]
    [InlineData(GuiDo.TakeOut, GuiDo.Wait)]
    [InlineData(GuiDo.TakeOver, GuiDo.Wait)]
    public void AHoldMadeForWorkBeginsAgainAtTheNextStepOfItsOwn(GuiDo pressed, GuiDo between)
    {
        var e = new EKey();
        Look(e, true, pressed);
        Look(e, true, between);
        Look(e, true, between, nowMs: EKey.TapMs);
        Assert.Equal((pressed == GuiDo.TakeOver && between == GuiDo.TakeOver, between == GuiDo.Wait || pressed == GuiDo.Work), (e.Works, e.Held == EHeld.Waits));
        Look(e, true, GuiDo.Work, nowMs: EKey.TapMs);
        Assert.Equal((true, EHeld.Works), (e.Works, e.Held));
    }

    // A safe run goes on alone, and the hold that waited does not end it.
    [Fact]
    public void AHoldThatWaitsDoesNotTakeOverFromASafeRun()
    {
        var e = new EKey();
        var run = new GuiState { Silo = new(0, WorkWay.Safe, Silo.Ore) { ByItself = true, Working = true } };
        Look(e, true, GuiDo.Wait);
        e.Look(true, GuiNow.Of(run, Learned.Nothing, false), run, 0);
        Assert.False(e.Works);
        e.Look(false, GuiNow.Of(run, Learned.Nothing, false), run, 0);
        e.Look(true, GuiNow.Of(run, Learned.Nothing, false), run, 0);
        Assert.True(e.Works);
    }

    [Fact]
    public void TheScreenIsToldHowTheKeyIsHeldButNotOfATap()
    {
        var e = new EKey();
        Look(e, true, GuiDo.PickUp);
        Look(e, true, GuiDo.Work, nowMs: EKey.TapMs - 1);
        Assert.Equal(EHeld.No, e.Held);
        Look(e, true, GuiDo.Work, nowMs: EKey.TapMs);
        Assert.Equal((false, EHeld.Over), (e.Works, e.Held));
        Look(e, false, GuiDo.Work, nowMs: EKey.TapMs);
        Assert.Equal(EHeld.No, e.Held);
        Look(e, true, GuiDo.Work, nowMs: EKey.TapMs);
        Assert.Equal(EHeld.Works, e.Held);
        Look(e, true, GuiDo.TakeOver, nowMs: 2 * EKey.TapMs);
        Assert.Equal(EHeld.Waits, e.Held);
    }

    // F3: the old screen has the key for itself, and a hold of it is no press here later.
    [Fact]
    public void WithTheOldScreenAHoldEndsAndDoesNotComeBack()
    {
        var e = new EKey();
        Look(e, true, GuiDo.Work);
        Assert.Equal(GuiDo.None, e.Look(true, null, new(), 0));
        Assert.False(e.Works);
        Look(e, true, GuiDo.Work, nowMs: EKey.TapMs);
        Assert.Equal((false, EHeld.Over), (e.Works, e.Held));
        Assert.Equal(GuiDo.None, new EKey().Look(true, null, new(), 0));
    }

    // Nothing on the screen is for E: the server says why. In the bag a press is the bag's.
    [Fact]
    public void APressWhereNothingIsForEAsksForTheNearestThing()
    {
        Assert.Equal(GuiDo.PickUp, new EKey().Look(true, [], new(), 0));
        Assert.Equal(GuiDo.None, new EKey().Look(true, [], new() { BagOpen = true }, 0));
        Assert.Equal(GuiDo.None, new EKey().Look(false, [], new(), 0));
    }

    // I1: with two seconds left and the work let go, the hold that takes the tool out would start the countdown again.
    [Fact]
    public void HeldOverTheToolWhileSomethingCountsItNeverWorks()
    {
        var e = new EKey();
        Assert.Equal(GuiDo.TakeOut, Look(e, true, GuiDo.TakeOut, counts: true));
        Look(e, true, GuiDo.Work, counts: true);
        Assert.False(e.Works);


        // N1: the countdown answered, the same hold goes on with the work: it is the player's own, and nothing counts.
        Look(e, true, GuiDo.Work);
        Assert.True(e.Works);
        Look(e, false, GuiDo.Work, counts: true);
        Look(e, true, GuiDo.Work, counts: true);
        Assert.True(e.Works);
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("2", true)]
    [InlineData("3", false)]
    public void WhereTheScreenSaysSoOneTakesTheToolOut(string key, bool takesOut)
    {
        foreach (var tool in new[] { false, true })
        {
            NumbersPressed Pressed(bool oldScreen) => new NumberKeys().Look(key == "1", key == "2", key == "3", tool, oldScreen ? null : [Counts with { KeyDoes = GuiDo.TakeOut }], 0);
            Assert.Equal(takesOut, Pressed(oldScreen: false).TakesOut);
            Assert.False(Pressed(oldScreen: false).Fires);
            Assert.False(Pressed(oldScreen: true).TakesOut);
        }
    }

    // With the bag open while something counts, E is the one that the screen names it for.
    [Fact]
    public void EDoesWhatTheScreenNamesItFor()
    {
        static GuiDo Does(GuiState state) => GuiNow.EDoes(GuiNow.Of(state, Learned.Nothing, false));
        Carried torch = new(GearThings.CuttingTorch, GearPlace.None);
        Carried tool = new(GearThings.TestTool, GearPlace.Tool);
        var counts = new GuiState { Silo = new(1, WorkWay.Fast, Silo.Ore) { SecondsDone = 16 }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [tool, torch], ChosenSlot = 0 };
        Assert.Equal(GuiDo.Work, Does(counts));
        Assert.Equal(GuiDo.PutOn, Does(counts with { BagOpen = true }));
        Assert.Equal(GuiDo.TakeOut, Does(counts with { Carried = [tool with { Place = GearPlace.None }] }));
        Assert.Equal(GuiDo.None, Does(counts with { Coming = new(ThingKind.Tool, 3), Carried = [], Countdown = null, Silo = null }));
        Assert.Equal(GuiDo.PickUp, Does(new() { Thing = CellThings.Pack }));
        Assert.Equal(GuiDo.Give, Does(new() { Comrade = new(2, ThingKind.Pack) }));
        var pack = new GuiState { BagOpen = true, Carried = [new(CellThings.Pack, GearPlace.None)], ChosenSlot = 0 };
        Assert.Equal(GuiDo.None, Does(pack));
        Assert.Equal(GuiDo.Cross, Does(pack with { Beside = new(BesideKind.Silo, []) }));
        Assert.Equal(GuiDo.None, Does(pack with { ThrowsAway = new(0, CellThings.Pack, 1, 0) }));
        Assert.Equal(GuiDo.None, Does(pack with { ThrowsAway = new(0, CellThings.Pack, 1, 0), Beside = new(BesideKind.Silo, []) }));
        Assert.Equal(GuiDo.OpenBeside, Does(new() { Silo = new(4, WorkWay.Fast, 0) { Holds = 0, Inside = 1 } }));
        Assert.Equal(GuiDo.None, Does(new() { Silo = new(1, WorkWay.Fast, Silo.Ore) { Pause = JobPause.OutOfReach } }));
        Assert.Equal(GuiDo.None, Does(new() { Silo = new(4, WorkWay.Fast, 0) }));
        Assert.Equal(GuiDo.None, Does(new()));
    }

    [Theory]
    [InlineData("1", false, false, 1, false)]
    [InlineData("1", false, true, 1, false)]
    [InlineData("1", true, false, 0, true)]
    [InlineData("1", true, true, 1, false)]
    [InlineData("2", false, false, 2, false)]
    [InlineData("2", false, true, 1, false)]
    [InlineData("3", false, true, 2, false)]
    [InlineData("3", false, false, 2, false)]
    public void WithTheQuietScreenTheNumbersAreWhatItShows(string key, bool marked, bool counts, int slot, bool fires) =>
        Assert.Equal(new NumbersPressed(slot, fires), Press(key, oldScreen: false, tool: true, marked, counts));

    [Theory]
    [InlineData("1", 0, true)]
    [InlineData("2", 1, false)]
    [InlineData("3", 2, false)]
    public void WithTheOldScreenTheyAreAsBefore(string key, int slot, bool fires)
    {
        foreach (var (marked, counts) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            Assert.Equal(new NumbersPressed(slot, fires), Press(key, oldScreen: true, tool: true, marked, counts));
        }

        Assert.Equal(new NumbersPressed(0, fires), Press(key, oldScreen: true, tool: false, marked: true, counts: true));
    }

    [Fact]
    public void WithEmptyHandsOnlyOneDoesAnything()
    {
        Assert.Equal(new NumbersPressed(0, true), Press("1", false, false, true, false));

        // I2: nor at anyone whom the screen does not mark: one behind the camera, or while the bag is open.
        Assert.Equal(default, Press("1", false, false, false, false));
        var bag = new GuiState { BagOpen = true, Target = new(2, 50) };
        Assert.Equal(default, new NumberKeys().Look(true, false, false, false, GuiNow.Of(bag, Learned.Nothing, false), 0));

        // While something counts the screen shows no shot, so 1 fires none.
        Assert.Equal(default, Press("1", false, false, true, true));
        Assert.Equal(default, Press("2", false, false, true, true));
        Assert.Equal(default, Press("", false, true, true, true));
    }

    // Where 1 is the burst, 2 is the heavy shot; a tool and what counts have it as before.
    [Fact]
    public void TwoIsCoveringFireWhereOneIsTheBurst()
    {
        NumbersPressed Two(bool tool, bool burst, params GuiItem[] items) => new NumberKeys().Look(false, true, false, tool, items, 10_000, burst);
        var covers = new NumbersPressed(0, false, Covers: true);
        Assert.Equal(covers, Two(false, true));
        Assert.Equal(covers, Two(false, true, Marked));
        Assert.Equal(covers, Two(true, true, Marked));
        Assert.Equal(covers, new NumberKeys().Look(false, true, false, false, null, 10_000, burst: true));

        // With a tool in hand and nobody marked 1 is no burst, and with a countdown neither is.
        Assert.Equal(new NumbersPressed(2, false), Two(true, false));
        Assert.Equal(new NumbersPressed(1, false), Two(true, false, Counts, Marked));
        Assert.Equal(new NumbersPressed(1, false), Two(true, true, Counts, Marked));
        Assert.Equal(default, Two(false, true, new GuiItem(GuiKind.Bag, GuiPlace.Bag, "B", string.Empty, [], null, null)));

        // In a world without a fight nobody has it.
        Assert.Equal(default, Two(false, false));
        Assert.Equal(default, Two(false, false, Marked));
        Assert.Equal(new NumbersPressed(2, false), Two(true, false, Marked));

        // A second press in a hurry after a countdown is no shot, and of two keys at once one alone goes.
        var keys = new NumberKeys();
        keys.Look(false, true, false, true, [Counts, Marked], 10_000, burst: false);
        Assert.Equal(default, keys.Look(false, true, false, true, [Marked], 10_999, burst: true));
        Assert.Equal(covers, keys.Look(false, true, false, true, [Marked], 11_000, burst: true));
        Assert.Equal(new NumbersPressed(0, true), new NumberKeys().Look(true, true, false, false, [Marked], 10_000, burst: true));

        // And the match does as it says.
        var gui = ClientProject.RepoFile("client", "MatchGui.cs").ReplaceLineEndings("\n");
        Assert.Contains("if (pressed.Covers)\n            {\n                Cover(now);\n            }", gui, StringComparison.Ordinal);
        var cover = gui[gui.IndexOf("private void Cover(ulong now)", StringComparison.Ordinal)..];
        Assert.InRange(cover.IndexOf("PressCover((long)now)", StringComparison.Ordinal), cover.IndexOf("outpost.RefusesShot(", StringComparison.Ordinal), cover.IndexOf("\n    }\n", StringComparison.Ordinal));
    }

    // 1 twice in a hurry: the first stops the countdown, and the second is no shot at the comrade who is marked.
    [Fact]
    public void AfterACountdownOneFiresOnlyWhenItHasBeenGoneForAWhile()
    {
        var keys = new NumberKeys();
        NumbersPressed One(long nowMs, params GuiItem[] items) => keys.Look(true, false, false, true, items, nowMs);
        Assert.Equal(new NumbersPressed(1, false), One(1_000, Counts, Marked));
        Assert.Equal(default, One(1_050, Marked));
        Assert.Equal(default, One(999 + NumberKeys.AfterCountdownMs, Marked));
        Assert.Equal(new NumbersPressed(0, true), One(1_000 + NumberKeys.AfterCountdownMs, Marked));
        Assert.Equal(new NumbersPressed(0, true), keys.Look(true, false, false, true, null, 1_050));
    }

    // N5: the shot is the only one there is. 1 is a countdown's only where that names it, and is silent only after a press that
    // was spent on one: not after a comrade's answer, nor for one who walked away from it.
    [Fact]
    public void OneFiresUnlessACountdownNamesIt()
    {
        var keys = new NumberKeys();
        NumbersPressed One(long nowMs, params GuiItem[] items) => keys.Look(true, false, false, true, items, nowMs);
        void Sees(long nowMs, params GuiItem[] items) => keys.Look(false, false, false, true, items, nowMs);
        var others = Counts with { Key = string.Empty };
        Sees(1_000, Counts, Marked);
        Assert.Equal(new NumbersPressed(0, true), One(1_050, Marked));
        Assert.Equal(new NumbersPressed(0, true), One(1_100, others, Marked));
        Assert.Equal(new NumbersPressed(0, true), One(1_150, Counts with { Key = "E" }, Marked));
        Assert.Equal(new NumbersPressed(1, false), One(1_200, Counts, Marked));
        Assert.Equal(1_200, keys.SpentAtMs);
        Assert.Equal(default, One(1_300, others, Marked));
    }

    // Whoever is marked has the corners beside the open bag too, and no more: 1 does there what it did, which is no shot.
    [Fact]
    public void WithTheBagOpenOneFiresAtNobodyMarked()
    {
        var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, NowMs = 10_000, TargetId = 9, AimPercent = 100, Others = [new(9, 3, 0, -5_000)] };
        IReadOnlyList<GuiItem> Of(ClientSees at) => GuiNow.Of(GuiMatch.StateOf(at), Learned.Nothing, false);
        Assert.True(new NumberKeys().Look(true, false, false, false, Of(sees), 10_000).Fires);

        var open = Of(sees with { BagOpen = true });
        Assert.Contains(open, i => i.Kind == GuiKind.Marked);
        Assert.DoesNotContain(open, i => i.Kind == GuiKind.Target);
        Assert.Equal(default, new NumberKeys().Look(true, false, false, false, open, 10_000));
    }

    // And the row says so: beside a countdown that has no use for 1 it is there and orange, and just after a spent press it is not.
    [Fact]
    public void TheShotIsOrangeWhereOneFiresAndNowhereElse()
    {
        var sees = new ClientSees
        {
            WorldAtMs = null, E = EHeld.No, HasSilo = true, NowMs = 10_000, XCm = Silo.XCm - Silo.ReachCm - 200, ZCm = Silo.ZCm, TargetId = 9, AimPercent = 100, Others = [new(9, 3, Silo.XCm, -90_000)],
            Carried = [new(1, GearThings.TestTool, GearPlace.Tool)],
            Job = new JobNow(1, 170, true, 0, (byte)WorkWay.Fast, Disturbance: (byte)DisturbanceKind.LockCountdown, DisturbancePhase: (byte)DisturbancePhase.Counting, OtherHand: true, Step: 1, DoneSteps: 1, OthersOn: 0b010),
        };
        IReadOnlyList<GuiItem> Of(ClientSees at) => GuiNow.Of(GuiMatch.StateOf(at), Learned.Nothing, false);
        var far = Of(sees);
        Assert.Equal((GuiKind.Countdown, string.Empty), (far[0].Kind, far[0].Key));
        Assert.Equal((GuiKind.Ability, "1", "Aimed shot"), far.Where(i => i.Now).Select(i => (i.Kind, i.Key, i.Title)).Single());
        Assert.True(new NumberKeys().Look(true, false, false, true, far, 10_000).Fires);

        // In reach 1 stops it, and is not told of a second time.
        var near = Of(sees with { XCm = Silo.XCm - 100 });
        Assert.Equal((GuiKind.Countdown, "1"), near.Where(i => i.Now).Select(i => (i.Kind, i.Key)).Single());
        Assert.False(new NumberKeys().Look(true, false, false, true, near, 10_000).Fires);

        var over = sees with { Job = null, HasSilo = false, OneSpentAtMs = 10_000 - NumberKeys.AfterCountdownMs + 1 };
        Assert.DoesNotContain(Of(over), i => i.Now);
        Assert.Contains(Of(over), i => i.Facts.Contains("ready in 1 s"));
        Assert.Contains(Of(over with { NowMs = 10_001 }), i => i.Now);
    }

    // Whoever is marked is shown whatever else is, so that 1 never means what the screen does not say.
    [Fact]
    public void TheOneWhoIsMarkedIsAlwaysShown()
    {
        var crowd = new GuiState
        {
            Target = new(2, 72), Word = new(WordKind.Hit, 26), Suit = new(34, BodyState.Healthy), AimedAt = new(100, (GuiSide.Left, 60)), Silo = new(1, WorkWay.Fast, Silo.Ore), KeysElsewhere = true,
        };
        foreach (var state in new[] { crowd, crowd with { Silo = null }, crowd with { Countdown = new(DisturbanceKind.LockCountdown, 8) } })
        {
            Assert.Contains(GuiNow.Of(state, Learned.Nothing, false), i => i.Kind == GuiKind.Target);
        }
    }

    // The wheel in the bag chooses there, whatever counts beside it, and the way out does not name it.
    [Fact]
    public void TheWheelDoesWhatTheScreenSays()
    {
        static IReadOnlyList<GuiItem> On(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);
        var counts = new GuiState { Silo = new(1, WorkWay.Fast, Silo.Ore) { SecondsDone = 17 }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [new(CellThings.Pack, GearPlace.None)], ChosenSlot = 0 };
        Assert.Equal((WheelDo.Way, "Wheel"), (GuiKeys.Wheel(On(counts)), On(counts)[0].Key));
        var open = On(counts with { BagOpen = true });
        Assert.Equal((WheelDo.Choose, "B", "Close the backpack: the wheel stops it", false), (GuiKeys.Wheel(open), open[0].Key, open[0].Action, open[0].HasWays));
        Assert.True(open[0].Now);
        Assert.Equal(WheelDo.Zoom, GuiKeys.Wheel(On(new())));
        Assert.Equal(WheelDo.Zoom, GuiKeys.Wheel(On(new() { Silo = counts.Silo! with { ByItself = true, Working = true } })));
    }

    // At the open silo with somebody marked Esc shuts what is open, one a press, and only then lets go of the mark: the mark is what the
    // heavy shot is aimed by.
    [Fact]
    public void AtTheOpenSiloTheMarkIsLetGoAfterWhatIsOpen()
    {
        Assert.Equal(EscDoes.ShutsSplit, GuiKeys.Esc(false, false, false, true, false, true, true, splits: true));
        Assert.Equal(EscDoes.LetsGo, GuiKeys.Esc(false, true, false, true, false, true, true));
        Assert.Equal(EscDoes.ShutsBeside, GuiKeys.Esc(false, false, false, true, false, true, true));
        Assert.Equal(EscDoes.ShutsBag, GuiKeys.Esc(false, false, false, false, false, true, true));
        Assert.Equal(EscDoes.Unmarks, GuiKeys.Esc(false, false, false, false, false, false, true));
    }

    // All that Esc can close, up at once and somebody marked: what lies on top goes, one a press, then the mark, and last it is the way out.
    [Fact]
    public void OnePressClosesOneThing()
    {
        var (holds, asks, beside, rows, bag, marked) = (true, true, true, true, true, true);
        var did = new List<EscDoes>();
        for (var i = 0; i < 7; i++)
        {
            did.Add(GuiKeys.Esc(false, holds, asks, beside, rows, bag, marked));
            _ = did[^1] switch
            {
                EscDoes.LetsGo => holds = false,
                EscDoes.Declines => asks = false,
                EscDoes.ShutsBeside => beside = false,
                EscDoes.ShutsRows => rows = false,
                EscDoes.ShutsBag => bag = false,
                EscDoes.Unmarks => marked = false,
                _ => false,
            };
        }

        Assert.Equal([EscDoes.LetsGo, EscDoes.Declines, EscDoes.ShutsBeside, EscDoes.ShutsRows, EscDoes.ShutsBag, EscDoes.Unmarks, EscDoes.WayOut], did);
    }

    // One press shuts one thing, from the top: the window that asks how many, then what hangs at the pointer, then the box.
    [Fact]
    public void EscShutsTheWindowThenLetsGoThenShutsTheBox()
    {
        Assert.Equal(EscDoes.ShutsSplit, GuiKeys.Esc(false, false, false, true, false, true, false, splits: true));
        Assert.Equal(EscDoes.LetsGo, GuiKeys.Esc(false, true, false, true, false, true, false));
        Assert.Equal(EscDoes.ShutsBeside, GuiKeys.Esc(false, false, false, true, false, true, false));
        Assert.Equal(EscDoes.WayOut, GuiKeys.Esc(true, false, false, true, false, true, false, splits: true));
        Assert.Equal(EscDoes.ShutsSplit, GuiKeys.Esc(false, true, true, true, true, true, true, splits: true));
    }

    // The wheel neither chooses another square nor moves the camera, and E and 1 do nothing, while a number is asked for or something hangs. The countdown
    // beside the bag names B as ever.
    [Fact]
    public void TheWheelAndEWaitForTheNumberAndForWhatHangs()
    {
        var open = GuiStates.BesideTheBag[0].State;
        Assert.Equal((WheelDo.Choose, GuiDo.Cross), Does(open));
        Assert.Equal((WheelDo.Keep, GuiDo.None), Does(open with { Asks = new(Spots.BoxFirst, 25, "13") }));
        Assert.Equal((WheelDo.Keep, GuiDo.None), Does(open with { Asks = new(Spots.BoxFirst, 25, string.Empty) }));
        Assert.Equal((WheelDo.Keep, GuiDo.None), Does(open with { Hangs = (Spots.BoxFirst, 13) }));

        static (WheelDo, GuiDo) Does(GuiState state)
        {
            var items = GuiNow.Of(state, Learned.Nothing, false);
            var e = new EKey();
            e.Look(false, items, state, 0);
            Assert.Equal(GuiNow.EDoes(items), e.Look(true, items, state, 60_000));
            return (GuiKeys.Wheel(items), GuiNow.EDoes(items));
        }
    }

    // The card that is up is what Esc takes away, and what counts is what it stops: the mark is as it was.
    [Fact]
    public void TheWayOutComesFirstWhenItIsUp()
    {
        Assert.Equal(EscDoes.WayOut, GuiKeys.Esc(true, false, false, false, false, false, marked: true));
        Assert.Equal(EscDoes.WayOut, GuiKeys.Esc(true, true, true, true, true, true, true));

        var held = new MarkHeld();
        held.Click(7, 0);
        Assert.Equal(EscDoes.WayOut, GuiKeys.Esc(true, false, false, false, false, false, held.Holds(10)));
        Assert.True(held.Holds(10));
    }

    [Fact]
    public void WithNothingMarkedItIsTheWayOut()
    {
        Assert.Equal(EscDoes.WayOut, GuiKeys.Esc(false, false, false, false, false, false, false));
        Assert.Equal(EscDoes.Unmarks, GuiKeys.Esc(false, false, false, false, false, false, true));
    }

    // A key that is held repeats, and the engine tells of a repeat as a press of the action only where it is asked for: nowhere is it.
    [Fact]
    public void AHeldEscClosesNoMore()
    {
        var match = ClientProject.RepoFile("client", "Match.cs");
        Assert.Equal(2, match.Split("\"release_mouse\"").Length);
        Assert.Contains("case not null when @event.IsActionPressed(actionNames[\"release_mouse\"]):", match, StringComparison.Ordinal);
        Assert.All(ClientProject.Code(), f => Assert.DoesNotContain("allowEcho", f.Text, StringComparison.Ordinal));
    }

    [Fact]
    public void TheBagSaysWhyItDoesNotOpenAtWork()
    {
        Assert.Equal((true, null), GuiKeys.Bag(pressed: true, open: false, works: false));
        Assert.Equal((false, null), GuiKeys.Bag(pressed: true, open: true, works: false));
        Assert.Equal((true, null), GuiKeys.Bag(pressed: false, open: true, works: false));
        Assert.Equal((false, WordKind.BagAtWork), GuiKeys.Bag(pressed: true, open: false, works: true));
        Assert.Equal((false, null), GuiKeys.Bag(pressed: false, open: true, works: true));
        Assert.Equal("The backpack stays closed while you work", Assert.Single(GuiNow.Of(new() { Word = new(WordKind.BagAtWork) }, Learned.Nothing, false)).Title);
        Assert.Equal(3_000, WordNow.StandsForMs(WordKind.BagAtWork));
    }

    [Fact]
    public void AWordStandsForItsTimeAndAHeavierOneIsNotPushedAside()
    {
        var said = new WordNow();
        Assert.Null(said.Now(0));
        said.Say(new(WordKind.Refused, 1), 0);
        Assert.Equal(WordKind.Refused, said.Now(2_999)!.Kind);
        Assert.Null(said.Now(3_000));
        said.Say(new(WordKind.Hit, 40), 10_000);
        said.Say(new(WordKind.Refused, 1), 10_100);
        Assert.Equal(WordKind.Hit, said.Now(10_200)!.Kind);
        said.Say(new(WordKind.Hit, 20), 10_300);
        Assert.Equal(20, said.Now(12_200)!.Number);
    }

    [Fact]
    public void TheOldLookHasNoWord() => Assert.Null(GuiWords.Said(new(WordKind.Look, (int)LandLook.Old)));

    [Fact]
    public void TheKeyForTheLookIsAnsweredAlsoWhileTheGameSaysThatItHasChangedIt()
    {
        var said = new WordNow();
        said.Say(new(WordKind.Plainer), 0);
        said.Say(new(WordKind.Look, (int)LandLook.Rich), 1_000);
        Assert.Equal(new Word(WordKind.Look, (int)LandLook.Rich), said.Now(5_999));
        Assert.Null(said.Now(6_000));

        said.Say(new(WordKind.Woke), 10_000);
        said.Say(new(WordKind.Look, (int)LandLook.Middle), 11_000);
        Assert.Equal(WordKind.Look, said.Now(11_000)!.Kind);
        said.Say(new(WordKind.Hit, 20), 12_000);
        said.Say(new(WordKind.Look, (int)LandLook.Cheap), 12_100);
        Assert.Equal(WordKind.Hit, said.Now(12_100)!.Kind);
    }

    [Fact]
    public void WhatLastsStandsUntilItIsTakenBackAndTheWorstComesFirst()
    {
        var said = new WordNow();
        said.Say(new(WordKind.Connecting), 0);
        said.Say(new(WordKind.Silent, 3), 0);
        said.Say(new(WordKind.Hit, 40), 0);
        Assert.Equal(new Word(WordKind.Silent, 3), said.Now(100_000));
        said.Say(new(WordKind.Silent, 4), 0);
        Assert.Equal(4, said.Now(0)!.Number);
        said.TakeBack(WordKind.Silent);
        said.TakeBack(WordKind.Connecting);
        Assert.Equal(WordKind.Hit, said.Now(0)!.Kind);
    }

    // The first E carries over what is chosen. When the answer has come the choice is on another thing, which nobody chose: a
    // second press in a hurry does nothing to it, and one that comes later does.
    [Theory]
    [InlineData(GuiDo.Cross, 0, GuiDo.None)]
    [InlineData(GuiDo.Cross, EKey.AfterChoiceMs - 1, GuiDo.None)]
    [InlineData(GuiDo.Cross, EKey.AfterChoiceMs, GuiDo.Cross)]
    [InlineData(GuiDo.PutOn, EKey.AfterChoiceMs - 1, GuiDo.None)]
    [InlineData(GuiDo.PutOn, EKey.AfterChoiceMs, GuiDo.PutOn)]
    public void ASecondPressDoesNothingToWhatWasChosenByItself(GuiDo does, long afterMs, GuiDo second)
    {
        var e = new EKey();
        Assert.Equal(GuiDo.Cross, InBag(e, true, GuiDo.Cross, 2, ThreeInBag, 1_000));
        InBag(e, false, GuiDo.Cross, 2, ThreeInBag, 1_050);
        InBag(e, false, does, 0, ThreeInBag[..2], 1_100);
        Assert.Equal(second, InBag(e, true, does, 0, ThreeInBag[..2], 1_100 + afterMs));
    }

    // In the same frame as the answer, which is the hurry at its worst.
    [Fact]
    public void ThePressThatComesWithTheAnswerDoesNothing()
    {
        var e = new EKey();
        InBag(e, false, GuiDo.Cross, 2, ThreeInBag, 1_000);
        Assert.Equal(GuiDo.None, InBag(e, true, GuiDo.Cross, 0, ThreeInBag[..2], 1_010));
    }

    // The torch goes to the hand and the tool comes in where there is room: as many things as before, and still not the player's choice.
    [Fact]
    public void AfterASwapOfToolsItIsTheSame()
    {
        var e = new EKey();
        InBag(e, false, GuiDo.PutOn, 2, ThreeInBag, 1_000);
        BagSlotHere[] swapped = [.. ThreeInBag[..2], new(5, GearThings.TestTool, 1, 0)];
        Assert.Equal(GuiDo.None, InBag(e, true, GuiDo.Cross, 0, swapped, 1_100));
    }

    // Pointed at or wheeled to, the old one still lies where it lay: that is the player's own choice, and so is one made after it went by itself.
    [Fact]
    public void WhatOneHasChosenOneselfIsDoneAtOnce()
    {
        var e = new EKey();
        InBag(e, false, GuiDo.Cross, 2, ThreeInBag, 1_000);
        Assert.Equal(GuiDo.Cross, InBag(e, true, GuiDo.Cross, 1, ThreeInBag, 1_010));

        InBag(e, false, GuiDo.Cross, 0, [ThreeInBag[0], ThreeInBag[2]], 1_100);
        InBag(e, false, GuiDo.Cross, 2, [ThreeInBag[0], ThreeInBag[2]], 1_200);
        Assert.Equal(GuiDo.Cross, InBag(e, true, GuiDo.Cross, 2, [ThreeInBag[0], ThreeInBag[2]], 1_210));
    }

    // Dragged to an empty square it is the same thing that is chosen, though its old slot is empty.
    [Fact]
    public void WhatOneHasDraggedIsStillOnesChoice()
    {
        var e = new EKey();
        InBag(e, false, GuiDo.Cross, 2, ThreeInBag, 1_000);
        BagSlotHere[] dragged = [.. ThreeInBag[..2], ThreeInBag[2] with { Index = 9 }];
        Assert.Equal(GuiDo.Cross, InBag(e, true, GuiDo.Cross, 9, dragged, 1_010));
    }

    // Nor is anything held back that is not about the chosen thing, or in a bag opened anew.
    [Fact]
    public void WhatIsNotAboutTheChosenThingIsNotHeldBack()
    {
        var e = new EKey();
        InBag(e, false, GuiDo.Cross, 2, ThreeInBag, 1_000);
        Assert.Equal(GuiDo.PickUp, InBag(e, true, GuiDo.PickUp, 0, ThreeInBag[..2], 1_010));

        e = new EKey();
        InBag(e, false, GuiDo.Cross, 2, ThreeInBag, 1_000);
        InBag(e, false, GuiDo.Cross, null, [], 1_010);
        Assert.Equal(GuiDo.Cross, InBag(e, true, GuiDo.Cross, 0, ThreeInBag[..2], 1_020));
    }

    private static readonly BagSlotHere[] ThreeInBag =
    [
        new(0, CellThings.Cassette, 1, 7_000),
        new(1, CellThings.Pack, 1, 500),
        new(2, GearThings.CuttingTorch, 1, 0),
    ];

    private static GuiDo InBag(EKey e, bool down, GuiDo does, int? chosen, BagSlotHere[] slots, long nowMs) => e.Look(
        down,
        [new(GuiKind.Bag, GuiPlace.Bag, "E", string.Empty, [], null, null) { Does = does }],
        new() { BagOpen = chosen is not null, Slots = slots, ChosenSlot = chosen },
        nowMs);

    private static readonly GuiItem Counts = new(GuiKind.Countdown, GuiPlace.BottomMiddle, "1", string.Empty, [], null, null);
    private static readonly GuiItem Marked = new(GuiKind.Target, GuiPlace.AtTarget, string.Empty, string.Empty, [], null, null);

    // The key as the client reads it: against a card that says what E does.
    private static GuiDo Look(EKey e, bool down, GuiDo does, bool counts = false, long nowMs = 0) => e.Look(
        down,
        [new(GuiKind.Card, GuiPlace.BottomMiddle, "E", string.Empty, [], null, null) { Does = does }],
        new() { Countdown = counts ? new(DisturbanceKind.LockCountdown, 8) : null },
        nowMs);

    private static NumbersPressed Press(string key, bool oldScreen, bool tool, bool marked, bool counts) => new NumberKeys().Look(
        key == "1", key == "2", key == "3", tool, oldScreen ? null : [.. counts ? [Counts] : Array.Empty<GuiItem>(), .. marked ? [Marked] : Array.Empty<GuiItem>()], 0);
}

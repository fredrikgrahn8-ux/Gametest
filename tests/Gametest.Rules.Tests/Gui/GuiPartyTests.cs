using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// Two at the silo, the lock's repair, a safe run, and what the game says for a moment. What is said of two is asked of the
// rules: one hand to a step, the lock and the ore tank side by side, and only the lift for both.
public class GuiPartyTests
{
    private const int Turns = 10;
    private static readonly GuiLimits Limits = GuiLimitsFile.Read();
    private static readonly Carried ToolInHand = new(GearThings.TestTool, GearPlace.Tool);
    private static readonly Carried ToolInBag = new(GearThings.TestTool, GearPlace.None);

    [Fact]
    public void OneStepIsForOnePersonAndTheCardSaysWhatTheOtherDoes()
    {
        var card = Card(new(0, WorkWay.Safe, Silo.Ore) { Party = new(0, 1, true) });
        Assert.Equal((string.Empty, "Break the casing", false), (card.Key, card.Title, card.Hold));
        Assert.Equal(["your comrade is at it"], card.Facts);
        Assert.Equal("One person does this. Then you do different steps at once: one the lock, one the ore tank.", card.Why);

        // E does nothing here, and a hold ends here: held on, the server would give the comrade's step to it when they let
        // go, and start it over. Begun by the comrade and let go, it takes a press of its own.
        Assert.Equal(GuiDo.Wait, card.Does);
        Assert.Equal(GuiDo.TakeOver, Card(new(0, WorkWay.Safe, Silo.Ore) { BegunByOther = true, Party = new(0, 0, true) }).Does);
        Assert.False(card.HasWays);
        Assert.Equal("One person does this. Then you lift together.", Card(new(2, WorkWay.Safe, Silo.Ore) { Party = new(0b011, 0b100, true) }).Why);
    }

    // The rules: two that hold at once get the lock and the ore tank, one each, and the lift gets both.
    [Fact]
    public void TheRulesGiveTwoPeopleTwoStepsAndTheLiftBoth()
    {
        var job = new SiloJob(Silo.Steps, Silo.Before, twoHands: true);
        Assert.Equal([(1, 0)], job.Assign([1, 2], [1, 2]));
        job.Restore([0]);
        Assert.Equal([(1, 1), (2, 2)], job.Assign([1, 2], [1, 2]));
        var last = new SiloJob(Silo.Steps, Silo.Before, twoHands: true);
        last.Restore([0, 1, 2]);
        Assert.Equal([(1, 3), (2, 3)], last.Assign([1, 2], [1, 2]));
        Assert.Equal([0, 1, 2], Enumerable.Range(0, Silo.Steps.Count).Where(i => Silo.Steps[i].Hands == 1));
    }

    [Fact]
    public void TheStepsSayWhoDoesWhich()
    {
        var steps = Steps(new(2, WorkWay.Safe, Silo.Ore) { Working = true, Party = new(0b001, 0b010, true) });
        Assert.Equal(["The casing: done", "The lock: your comrade", "The ore tank: you", "The lift: needs you both"], Told(steps));
        Assert.Equal("The ore tank can be freed while the lock is opened: one person each.", steps[0].Why);
        Assert.All(steps, s => Assert.Equal((GuiPlace.Left, string.Empty), (s.Place, s.Key)));
        Assert.Equal(
            ["The casing: you", "The lock: later", "The ore tank: later", "The lift: needs you both"],
            Told(Steps(new(0, WorkWay.Safe, Silo.Ore) { Party = new(0, 0, true) })));
        Assert.Equal(
            ["The casing: done", "The lock: you", "The ore tank: your comrade can", "The lift: needs you both"],
            Told(Steps(new(1, WorkWay.Safe, Silo.Ore) { Party = new(0b001, 0, true) })));
        Assert.Equal("The ore tank: free for a comrade", Told(Steps(new(1, WorkWay.Safe, Silo.Ore) { Party = new(0b001, 0, false) }))[2]);
    }

    [Fact]
    public void OnceKnownOnlyTheComradesStepStands()
    {
        SiloHere At(int comrades, bool near = true, int step = 2) => new(step, WorkWay.Safe, Silo.Ore) { Party = new(0b001, comrades, near) };
        string[] Known(SiloHere silo) => Told(GuiNow.Of(new() { Silo = silo }, KnownOf(new() { Silo = silo }), false).Where(i => i.Kind == GuiKind.Steps));
        Assert.Equal(["Your comrade: the lock: "], Known(At(0b010)));
        Assert.Equal(["Your comrade: the ore tank: "], Known(At(0b100, step: 1)));
        Assert.Equal(["Your comrade can do the lock: "], Known(At(0)));
        Assert.Empty(Known(At(0, near: false)));

        // The lift is never free for one, nor in the turn when the last step before it is done.
        Assert.Empty(Known(new(2, WorkWay.Safe, Silo.Ore) { Party = new(0b111, 0, true) }));

        // At the player's own step the card says it, and nothing twice.
        Assert.Empty(Known(At(0b100)));
        Assert.Empty(Known(new(0, WorkWay.Safe, Silo.Ore) { Party = new(0, 0, true) }));
    }

    [Fact]
    public void TheLiftSaysThatItWaitsForBoth()
    {
        var lift = new SiloHere(3, WorkWay.Fast, 900) { NeedsTwo = true, Party = new(0b111, 0, true) };
        Assert.Equal(["20 s", "heard 180 m"], Known(lift).Facts);
        Assert.Equal(("Lift aboard together", "fast"), (Known(lift).Title, Known(lift).Aside));
        Assert.Equal("Lifts the ore tank. You both hold [E]. Mouse wheel: slower and quieter.", Card(lift).Why);

        var alone = Card(lift with { Pause = JobPause.SecondHand });
        Assert.Equal(("E", true, GuiDo.Work), (alone.Key, alone.Hold, alone.Does));
        Assert.Equal(["waits for your comrade"], alone.Facts);
        Assert.Equal("Only the lift takes two: you both hold [E] here at the silo.", alone.Why);

        var there = lift with { Party = new(0b111, 0b1000, true) };
        Assert.Equal(["your comrade waits", "heard 180 m"], Known(there).Facts);
        Assert.Equal("The lift: your comrade waits", Told(WithAlt(there))[3]);
        var both = there with { Working = true, NeedsTwo = false, SecondsDone = 5 };
        Assert.Equal(["15 s", "heard 180 m"], Known(both).Facts);
        Assert.Equal("Both hold [E] to the end. If one lets go, it waits.", Card(both).Why);
        Assert.Equal("The lift: both of you", Told(WithAlt(both))[3]);

        // What can be done at once is over, so the list waits for Alt, and explains nothing then either.
        Assert.Empty(Steps(lift));
        Assert.All(WithAlt(lift), s => Assert.Null(s.Why));
    }

    [Fact]
    public void WhoHoldsTheOreIsSaid()
    {
        var done = new SiloHere(4, WorkWay.Fast, 0) { Party = new(0b1111, 0, true) };
        Assert.Equal(("The silo is open", "you hold 450 ore"), (Card(done with { Holds = 450 }).Title, Card(done with { Holds = 450 }).Facts[0]));
        Assert.Equal(["your comrade holds the ore"], Card(done with { Holds = 0 }).Facts);
        Assert.Empty(Steps(done));
        var taken = Word(new(WordKind.OreTaken, 450));
        Assert.Equal("You hold 450 ore", taken.Title);
        Assert.Empty(taken.Facts);
    }

    [Fact]
    public void AComradesCountdownIsTheirsAndAnyoneCanAnswerIt()
    {
        var state = new GuiState
        {
            Silo = new(2, WorkWay.Safe, Silo.Ore) { Working = true, SecondsDone = 9, Party = new(0b001, 0b010, true) },
            Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true },
            Carried = [ToolInHand],
        };
        var item = Shown(state)[0];
        Assert.Equal((GuiKind.Countdown, "1", "Alarm soon", "Stop the countdown"), (item.Kind, item.Key, item.Title, item.Action));
        Assert.Equal(["your comrade's lock"], item.Facts);
        Assert.Null(item.Progress);
        Assert.Equal("You can do it from here.", item.Why);
        var packed = Shown(state with { Carried = [ToolInBag] })[0];
        Assert.Equal(("1", GuiDo.TakeOut, GuiDo.Work), (packed.Key, packed.KeyDoes, packed.Does));
        var without = Shown(state with { Carried = [] })[0];
        Assert.Equal((string.Empty, string.Empty, "You cannot stop it. Warn your comrade."), (without.Key, without.Action, without.Why));

        // I3: the wheel is for one's own step, and here nothing would show what it did to it.
        Assert.All([item, packed, without], i => Assert.False(i.HasWays));
        Assert.DoesNotContain("safe way", item.Facts);

        // Danger is alone on the screen: whose it is stands in it, and the steps come with Alt.
        Assert.DoesNotContain(Shown(state), i => i.Kind == GuiKind.Steps);
        Assert.Equal("The lock: your comrade", Told(GuiNow.Of(state, Learned.Nothing, true).Where(i => i.Kind == GuiKind.Steps))[1]);
    }

    [Fact]
    public void OneWithoutTheToolIsToldThatAComradeWithItCanAnswer()
    {
        var alone = new GuiState { Silo = new(1, WorkWay.Fast, Silo.Ore) { Working = true, SecondsDone = 17, Party = new(1, 0, false) }, Countdown = new(DisturbanceKind.LockCountdown, 8) };
        Assert.Equal(("Wheel", "Roll down to quiet: it stops", "Quiet work sets off no alarm."), (Shown(alone)[0].Key, Shown(alone)[0].Action, Shown(alone)[0].Why));
        Assert.All([0, 1], i => Assert.Null(Disturbances.ForSilo(i, WorkWay.Quiet)));
        Assert.Equal(
            "A comrade with the tool can stop it.",
            Shown(alone with { Silo = alone.Silo with { Party = new(1, 0, true) } })[0].Why);
        Keeps("no tool", alone with { Silo = alone.Silo with { Party = new(1, 0, true) }, Carried = [new(GearThings.CuttingTorch, GearPlace.Tool), ToolInBag, new(GearThings.TestSuit, GearPlace.None), new(CellThings.Pack, GearPlace.None)] });
    }

    // Asked of the cell: the second player stops the first one's countdown while working on their own step.
    [Fact]
    public void TheRulesLetAComradeAnswer()
    {
        var watch = new DisturbanceWatch();
        var lockStep = Disturbances.ForSilo(1, WorkWay.Fast)!;
        Assert.Equal(DisturbanceChange.Came, watch.See(lockStep, lockStep.StartTurn(30, Turns), 30, Turns));
        Assert.True(watch.Answer(ToolAbilities.InSlot(ThingKind.Tool, 1)));
    }

    // A lock worn to half its alarm is dead: no countdown is promised, and no tool is asked for it.
    [Theory]
    [InlineData(49, true)]
    [InlineData(50, false)]
    [InlineData(80, false)]
    public void ALockWornFarEnoughIsPromisedNoCountdown(int wear, bool comes)
    {
        var numbers = new SiloNumbers(wear, Silo.Numbers.CasingWallMm);
        Assert.Equal(comes, Disturbances.In(1, WorkWay.Fast, numbers) is not null);
        var worn = new SiloHere(1, WorkWay.Fast, Silo.Ore) { Numbers = numbers };
        var bare = Card(worn);
        Assert.Equal(comes, bare.Why!.Contains("alarm", StringComparison.Ordinal));
        Assert.Equal(comes ? "fast way, no breaching tool" : "fast way", bare.Aside);
        Assert.Equal(comes ? "Take out the breaching tool" : "Bypass the lock", Shown(new() { Silo = worn, Carried = [ToolInBag] })[0].Title);
        var last = new SiloHere(2, WorkWay.Fast, 0) { Job = JobKind.Repair, Numbers = numbers };
        Assert.Equal(comes, Card(last).Why!.Contains("alarm", StringComparison.Ordinal));
    }

    [Fact]
    public void TheRepairIsThreeStepsWithTheirOwnPrice()
    {
        for (var i = 0; i < LockRepair.Steps.Count; i++)
        {
            foreach (var way in WorkWays.Shown)
            {
                var silo = new SiloHere(i, way, 0) { Job = JobKind.Repair, Party = new((1 << i) - 1, 0, true), Lock = new(0, 100) };
                var card = Card(silo);
                Assert.Equal(LockRepair.Steps[i].Name, card.Title, ignoreCase: true);
                Assert.Contains($"{LockRepair.Steps[i].In(way).Seconds} s", card.Facts);
                Assert.Equal(way == WorkWay.Fast, card.Aside.EndsWith("lock 10 weaker", StringComparison.Ordinal));
                Assert.Equal(way == WorkWay.Fast, Known(silo).Aside.EndsWith("weaker", StringComparison.Ordinal));
                Assert.Equal(3, Steps(silo).Count);
            }
        }

        Assert.Equal("One person mends it, a step at a time. The other keeps watch.", Steps(new(0, WorkWay.Safe, 0) { Job = JobKind.Repair, Party = new(0, 0, true) })[0].Why);
        Assert.Equal("One person mends at a time. Keep watch meanwhile.", Card(new(0, WorkWay.Safe, 0) { Job = JobKind.Repair, Party = new(0, 1, true) }).Why);
        var mended = Card(new(3, WorkWay.Safe, 0) { Job = JobKind.Repair, Lock = LockRepair.Mended(0) });
        Assert.Equal(("The lock is mended", "70 of at most 80"), (mended.Title, mended.Facts[0]));
    }

    [Fact]
    public void ARunThatGoesByItselfAsksForNoKey()
    {
        var card = Card(new(0, WorkWay.Safe, Silo.Ore) { Phase = DisturbancePhase.Answered, Working = true, ByItself = true, SecondsDone = 20, Party = new(0, 0, false) });
        Assert.Equal((string.Empty, false, false), (card.Key, card.HasWays, card.Hold));
        Assert.Equal(["100 s", "heard 180 m away"], card.Facts);
        Assert.Equal((string.Empty, "by itself"), (card.AsideKey, card.Aside));
        Assert.Equal(0, Shown(new() { Silo = new(0, WorkWay.Safe, Silo.Ore) { Working = true, ByItself = true } }).Count(i => i.Now));

        // K is named with Alt, except where it does nothing: at the lift, at a comrade's step and too far away, where someone
        // would hear it and while something sounds or counts, as the server refuses. A run is always stopped.
        string? K(SiloHere silo, bool alarm = false, Countdown? counts = null) => GuiNow.Of(new() { Silo = silo, AlarmSounds = alarm, Countdown = counts }, Learned.Nothing, true).SingleOrDefault(i => i.Key == "K")?.Title;
        var at = new SiloHere(0, WorkWay.Safe, Silo.Ore) { Party = new(0, 0, true) };
        Assert.Equal("Do it all safely, by itself", K(at));
        Assert.Equal("Stop it", K(at with { ByItself = true, Working = true }));
        Assert.Null(K(at with { SomeoneHears = true }));
        Assert.Equal("Stop it", K(at with { SomeoneHears = true, ByItself = true, Working = true }));
        Assert.Null(K(at, alarm: true));
        Assert.Null(K(at, counts: new(DisturbanceKind.CasingBinds, 8)));
        Assert.Null(K(at with { Working = true }));
        Assert.Null(K(at with { StepsDone = 3 }));
        Assert.Null(K(at with { Party = new(0, 1, true) }));
        Assert.Null(K(at with { Pause = JobPause.OutOfReach }));
        Assert.DoesNotContain(Shown(new() { Silo = at }), i => i.Key == "K");
    }

    [Fact]
    public void WhyARunStoppedIsSaidAndWhatThePlayerDidIsNot()
    {
        string? Said(SafelyReason reason) => GuiNow.Of(new() { Word = new(WordKind.NotByItself, (int)reason, Silo.Steps[0]) }, Learned.Nothing, false).SingleOrDefault()?.Facts[0];
        Assert.Equal("the lift takes two", Said(SafelyReason.NeedsTwo));
        Assert.Equal($"someone can hear, within {Safely.HearingCm(Silo.Steps[0]) / 100} m", Said(SafelyReason.Heard));
        Assert.Equal("an alarm or a countdown runs", Said(SafelyReason.Clock));
        Assert.All([SafelyReason.None, SafelyReason.Pressed, SafelyReason.ByHand, SafelyReason.Done, (SafelyReason)99], r => Assert.Null(Said(r)));
    }

    [Fact]
    public void AWindowThatHoldsForYouSaysSoOnTheCard()
    {
        var silo = new SiloHere(1, WorkWay.Safe, Silo.Ore) { Working = true, SecondsDone = 10, HeldForYou = true, Party = new(1, 0, true) };
        var card = Card(silo);
        Assert.Equal((string.Empty, "Bypass the lock"), (card.Key, card.Title));
        Assert.Equal(["80 s", "goes on for you"], card.Facts);
        Assert.Equal("You go on working here while you play in the other window. Click here to stop.", card.Why);
        Assert.NotNull(card.Progress);
        var keys = Shown(new() { Silo = silo, KeysElsewhere = true }).Single(i => i.Kind == GuiKind.Word);
        Assert.Equal((GuiWords.KeysElsewhere, "Press [F1] in the other window, or click."), (keys.Title, keys.Why));
        Assert.Equal(["waits for your comrade", "goes on for you"], Card(silo with { StepsDone = 3, Working = false, Pause = JobPause.SecondHand }).Facts);
    }

    [Fact]
    public void AWindowWithoutTheKeysHasNothingToPress()
    {
        var state = new GuiState { KeysElsewhere = true, Thing = CellThings.Pack };
        var items = Shown(state);
        Assert.Equal([GuiKind.Card, GuiKind.Word], items.Select(i => i.Kind));

        // Neither window has them while the player reads a page beside the game, so the other is not said to.
        Assert.Equal(("This window has no keys", "Press [F1] in the other window, or click."), (items[1].Title, items[1].Why));
        Assert.Equal("Click here.", Shown(state with { CanHandOver = false })[1].Why);
        Assert.DoesNotContain(items, i => i.Now);

        // Nor has one whom no server hears, or who is down.
        foreach (var kind in Enum.GetValues<WordKind>())
        {
            var orange = Shown(new() { Thing = CellThings.Pack, Word = new(kind, 1) }).Any(i => i.Now);
            Assert.Equal(kind is not (WordKind.Silent or WordKind.Down or WordKind.Fault), orange);
        }

        // It is always there, and the lesson of the steps is for the window with the keys.
        var full = state with { Target = new(2, 50), Silo = new(0, WorkWay.Fast, Silo.Ore) { Party = new(0, 0, true) }, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left), Thing = null };
        Assert.Equal([GuiKind.Card, GuiKind.Word, GuiKind.Target], Shown(full).Select(i => i.Kind));
    }

    // The key that no card names is said with the others while Alt is held, and beside it which of the two one goes at.
    [Theory]
    [InlineData(false, "you jog")]
    [InlineData(true, "you walk")]
    public void TheKeyOfTheWalkIsSaidWhileAltIsHeldWithWhatIsChosen(bool walks, string now)
    {
        var state = GuiMatch.StateOf(new ClientSees { WorldAtMs = null, E = EHeld.No, Pace = new(walks, null) });

        var said = Assert.Single(GuiNow.Of(state, Learned.Nothing, true), i => i.Key == "X");
        Assert.Equal((GuiKind.Self, "Jog or walk", now), (said.Kind, said.Title, Assert.Single(said.Facts)));
        Assert.Empty(Shown(state));
    }

    // A touch of the key says what it did, for two seconds, also under another word, at work, in the bag and by a card.
    [Theory]
    [InlineData(true, "Walk")]
    [InlineData(false, "Jog")]
    public void ATouchOfTheKeySaysWhatItDidForAMoment(bool walks, string word)
    {
        var sees = new ClientSees { WorldAtMs = null, E = EHeld.No, NowMs = 10_000, Pace = new(walks, 8_001) };
        Assert.Equal((GuiKind.Word, GuiPlace.Top, word, null), Assert.Single(Shown(GuiMatch.StateOf(sees)).Select(i => (i.Kind, i.Place, i.Title, i.Why))));
        Assert.Empty(Shown(GuiMatch.StateOf(sees with { NowMs = 10_001 })));

        Assert.Contains(Shown(GuiMatch.StateOf(sees with { Word = new(WordKind.BuoysAhead) })), i => i.Title == word);
        Assert.Contains(Shown(GuiMatch.StateOf(sees with { BagOpen = true })), i => i.Title == word);
        foreach (var working in new[] { false, true })
        {
            var atWork = new GuiState { Silo = new SiloHere(2, WorkWay.Fast, Silo.Ore) { Working = working, Party = new(0b001, 0b010, true) }, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left), PaceChanged = true, Walks = walks };
            Assert.Contains(Shown(atWork), i => i.Title == word);
        }
    }

    // Who aims, and at whom one aims, is worth more than a word that one can feel in the legs.
    [Fact]
    public void ThePaceTakesNoRoomFromWhatIsDangerous()
    {
        var fight = new GuiState { Target = new(2, 72), AimedAt = new(50, null), Suit = new(34, BodyState.Healthy), PaceChanged = true, Walks = true };
        Assert.Equal([GuiKind.Target, GuiKind.Notice, GuiKind.Self], Shown(fight).Select(i => i.Kind).Distinct());
    }

    [Fact]
    public void TheSuitIsTheTraceOfAHitAndAltShowsItWhole()
    {
        var whole = new GuiState { Suit = new(100, BodyState.Healthy), OtherKeys = [("L", "Lamp")] };
        Assert.Empty(Shown(whole));
        Assert.Equal(["Suit 100 %", "Lamp"], GuiNow.Of(whole, Learned.Nothing, true).Select(i => i.Title));
        var hit = Assert.Single(Shown(whole with { Suit = new(74, BodyState.Healthy) }));
        Assert.Equal((GuiKind.Self, GuiPlace.BottomLeft, "Suit 74 %"), (hit.Kind, hit.Place, hit.Title));
        Assert.Equal(0.74, hit.Progress!.Value, 3);
        Assert.Equal(["you are hurt"], Shown(whole with { Suit = new(0, BodyState.Damaged) })[0].Facts);

        // What it says of the hits, asked of the rules.
        var condition = new Condition(74, BodyState.Healthy);
        var after = Enumerable.Range(0, 5).Aggregate(new List<Condition> { condition }, (l, _) => [.. l, l[^1].Hit(AimedShot.MaxDamage)]);
        Assert.Equal([74, 34, 0, 0, 0, 0], after.Select(c => c.Suit));
        Assert.Equal([BodyState.Healthy, BodyState.Healthy, BodyState.Healthy, BodyState.Damaged, BodyState.Downed, BodyState.Downed], after.Select(c => c.Body));

        // Nearly spent it comes before a notice, a target and the steps; else after them.
        var crowd = new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore) { Party = new(0, 0, true) }, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) };
        Assert.DoesNotContain(Shown(crowd with { Suit = new(74, BodyState.Healthy) }), i => i.Kind == GuiKind.Self);
        Assert.Equal([GuiKind.Card, GuiKind.Self, GuiKind.Notice], Shown(crowd with { Suit = new(49, BodyState.Healthy) }).Select(i => i.Kind));
    }

    [Theory]
    [InlineData(LampIs.On, 28, "Lamp on", "28 Wh left")]
    [InlineData(LampIs.Lighting, 0, "Lamp on", "lighting")]
    [InlineData(LampIs.Empty, 0, "Lamp out", "the cells are empty")]
    [InlineData(LampIs.NoCell, 0, "Lamp out", "no cell in your backpack")]
    public void TheLampSaysWhetherItShinesAndWhyNot(LampIs lamp, int left, string title, string fact)
    {
        var item = Assert.Single(Shown(new() { Lamp = new(lamp, left) }));
        Assert.Equal((title, fact), (item.Title, item.Facts[0]));
    }

    [Fact]
    public void WhoAimsIsSaidInOnePlaceAndFromWhichSideWhenTheHelmetKnows()
    {
        var simple = Assert.Single(Shown(new() { AimedAt = new(50, null), Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) }));
        Assert.Equal((GuiPlace.Danger, "Someone aims at you", (GuiSide?)null), (simple.Place, simple.Title, simple.Side));
        Assert.Empty(simple.Facts);
        var sensor = Assert.Single(Shown(new() { AimedAt = new(34, (GuiSide.Left, 60)) }));
        Assert.Equal((GuiPlace.Danger, "on your left, 60 m", (GuiSide?)GuiSide.Left), (sensor.Place, sensor.Facts[0], sensor.Side));
        Assert.True(SensorLock.InMarkRange(AimedShot.RangeCm) && !SensorLock.InMarkRange(AimedShot.RangeCm + 1));
    }

    [Fact]
    public void EveryRefusalHasItsWordsAndNoneIsLeftOut()
    {
        foreach (var refusal in Enum.GetValues<ThingRefusal>().Where(r => r != ThingRefusal.None))
        {
            var isFull = refusal is ThingRefusal.TooHeavy or ThingRefusal.NoSlot;
            var word = Word(new(WordKind.Refused, (int)refusal));
            Assert.InRange(word.Words, 2, isFull ? 9 : 7);
            Assert.Equal(isFull ? ["make room first"] : [], word.Facts);
            Assert.NotEmpty(BackpackText.Refusal((byte)refusal));
        }

        Assert.Equal("No free slot in the backpack", Word(new(WordKind.Refused, (int)ThingRefusal.NoSlot)).Title);
        Assert.Equal("No free slot in the silo", Word(new(WordKind.Refused, (int)ThingRefusal.NoSlotBeside)).Title);

        Assert.Empty(Shown(new() { Word = new(WordKind.Refused, 0) }));
        Assert.Empty(Shown(new() { Word = new(WordKind.Refused, 99) }));
    }

    [Fact]
    public void ASilentServerIsAWaitAndALongOneSaysSo()
    {
        Assert.Equal("Stay: another takes over, most often within 30 s. You keep what you carry.", Word(new(WordKind.Silent, 12)).Why);
        Assert.Equal(["12 s"], Word(new(WordKind.Silent, 12)).Facts);
        Assert.Equal("This is long. It can take ten minutes: wait, or start again.", Word(new(WordKind.Silent, 30)).Why);
    }

    // Everything new keeps the owner's numbers, in every mix of who is where.
    [Fact]
    public void EveryCardForTwoAndForTheRepairKeepsTheWordLimits()
    {
        foreach (var kind in Enum.GetValues<JobKind>())
        {
            var steps = kind == JobKind.Repair ? LockRepair.Steps.Count : Silo.Steps.Count;
            for (var mix = 0; mix < steps * 3 * 5 * 2 * 7; mix++)
            {
                var (step, way, near) = (mix % steps, (WorkWay)(mix / steps % 3), mix / (steps * 15) % 2 == 1);

                // On no step, or on one of them.
                var comrades = (1 << (mix / (steps * 3) % 5)) >> 1;
                var silo = new SiloHere(step, way, 900)
                {
                    Job = kind, BreaksLock = kind == JobKind.Breaching && step == 1 && way == WorkWay.Fast, Party = new((1 << step) - 1, comrades, near), Holds = 0, Lock = new(0, 100),
                };

                // The alarm is the lock's, which has then gone off.
                var alarm = mix % 5 == 0 && (step > 0 || kind == JobKind.Repair);
                silo = alarm && step == 1 ? silo with { Phase = DisturbancePhase.WentOff } : silo;
                var takesTwo = silo.Steps[step].Hands > 1;
                silo = (mix / (steps * 30)) switch
                {
                    0 => silo with { NeedsTwo = takesTwo },
                    1 => silo with { Working = true, SecondsDone = 1 },
                    2 => silo with { BegunByOther = true, SecondsDone = 1, NeedsTwo = takesTwo },
                    3 => silo with { Pause = takesTwo ? JobPause.SecondHand : JobPause.OtherHand },
                    4 => silo with { HeldForYou = true, Working = true },
                    5 => silo with { ByItself = true, Working = true },
                    _ => silo with { Pause = JobPause.OutOfReach },
                };
                foreach (var carried in new Carried[][] { [], [ToolInBag], [ToolInHand], [new(GearThings.CuttingTorch, GearPlace.Tool), ToolInBag] })
                {
                    var state = new GuiState { Silo = silo, Carried = carried, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left), AlarmSounds = alarm };
                    Keeps($"{kind} {mix}", state);
                    Keeps($"{kind} {mix} counts", state with { Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } });
                    Keeps($"{kind} {mix} jams", state with { Countdown = new(DisturbanceKind.CasingBinds, null) { Comrades = true } });
                }
            }
        }
    }

    [Fact]
    public void EveryWordAndEveryStateOfTheirOwnKeepsTheWordLimits()
    {
        foreach (var kind in Enum.GetValues<WordKind>())
        {
            for (var number = 1; number <= 60; number++)
            {
                Keeps($"{kind} {number}", new() { Word = new(kind, number, Silo.Steps[0]) });
            }
        }

        foreach (var body in Enum.GetValues<BodyState>())
        {
            Keeps($"{body}", new() { Suit = new(0, body), Lamp = new(LampIs.NoCell) });
        }

        foreach (var fell in GuiStates.WhereOneFell)
        {
            Keeps(fell.Name, fell.State);
        }

        // A backpack holds 500 ore at most, and no more than two things of one's own go along.
        foreach (var what in Enum.GetValues<EmptiedWhat>())
        {
            foreach (var (stays, things, left) in new[] { (EmptiedStays.None, 2, 0), (EmptiedStays.Room, 2, 2), (EmptiedStays.Along, 1, 1), (EmptiedStays.Room | EmptiedStays.Along, 1, 2) })
            {
                Keeps($"{what} {stays}", new() { Word = new(WordKind.Emptied) { Emptied = new((byte)what, 450, things, left * 100, left, (byte)stays) } });
            }
        }

        Keeps("aimed at", new() { AimedAt = new(99, (GuiSide.Behind, 100)) });
        Keeps("keys", new() { KeysElsewhere = true });
    }

    [Fact]
    public void TheCardsRoomIsTheOwnersNumbers() =>
        Assert.Equal((GuiNow.CardWordsKnownAtMost, GuiNow.CardWordsNewAtMost), (Limits.CardWordsKnownAtMost, Limits.CardWordsFirstTimesAtMost));

    private static void Keeps(string name, GuiState state)
    {
        foreach (var (learned, more, most) in new[]
        {
            (Learned.Nothing, false, Limits.CardWordsFirstTimesAtMost),
            (KnownOf(state), false, Limits.CardWordsKnownAtMost),
            (KnownOf(state), true, Limits.CardWordsFirstTimesAtMost),
        })
        {
            var items = GuiNow.Of(state, learned, more);
            Assert.True(more || GuiNow.Things(items) <= Limits.ThingsAtMost, name);
            foreach (var item in items)
            {
                Assert.True(item.Words <= most, string.Create(CultureInfo.InvariantCulture, $"{name}: {item.Words} words of {most}: {item.Title} | {string.Join(", ", item.Facts)} | {item.Why}"));
            }
        }
    }

    private static string[] Told(IEnumerable<GuiItem> items) => [.. items.Select(i => $"{i.Title}: {string.Join(", ", i.Facts)}")];

    private static IReadOnlyList<GuiItem> Shown(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);

    private static GuiItem Card(SiloHere silo) => Shown(new() { Silo = silo }).Single(i => i.Kind == GuiKind.Card);

    private static GuiItem Known(SiloHere silo) => GuiNow.Of(new() { Silo = silo }, KnownOf(new() { Silo = silo }), false).Single(i => i.Kind == GuiKind.Card);

    private static List<GuiItem> Steps(SiloHere silo) => [.. Shown(new() { Silo = silo }).Where(i => i.Kind == GuiKind.Steps)];

    private static List<GuiItem> WithAlt(SiloHere silo) => [.. GuiNow.Of(new() { Silo = silo }, Learned.Nothing, true).Where(i => i.Kind == GuiKind.Steps)];

    private static GuiItem Word(Word word) => Assert.Single(Shown(new() { Word = word }));

    private static Learned KnownOf(GuiState state) => GuiNow.LearnedOf(state);
}

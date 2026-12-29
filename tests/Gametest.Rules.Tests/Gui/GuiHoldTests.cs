using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// The second review: what the screen says of a hold that is over, of a step that is left, in the window without the keys,
// and from too far away. No key is named that does nothing there.
public class GuiHoldTests
{
    private static readonly GuiLimits Limits = GuiLimitsFile.Read();
    private static readonly Carried ToolInHand = new(GearThings.TestTool, GearPlace.Tool);
    private static readonly Carried ToolInBag = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried TorchInHand = new(GearThings.CuttingTorch, GearPlace.Tool);
    private static readonly SiloHere Lock = new(1, WorkWay.Fast, Silo.Ore);
    private static readonly SiloHere Theirs = Lock with { BegunByOther = true, SecondsDone = 17, Party = new(0b001, 0, true) };
    private static readonly Countdown Counts = new(DisturbanceKind.LockCountdown, 8);
    private static readonly Countdown TheirCounts = new(DisturbanceKind.LockCountdown, null) { Comrades = true };

    // N1
    [Theory]
    [InlineData(EHeld.No, true, "hold")]
    [InlineData(EHeld.Works, true, "hold")]
    [InlineData(EHeld.Waits, true, "let go, then hold")]
    [InlineData(EHeld.Over, true, "let go, then hold")]
    [InlineData(EHeld.Waits, false, "hold")]
    [InlineData(EHeld.Over, false, "let go, then hold")]
    public void AHoldThatIsOverIsToldToLetGoFirst(EHeld held, bool begunByOther, string says)
    {
        foreach (var more in new[] { false, true })
        {
            var state = new GuiState { E = held, Silo = Lock with { BegunByOther = begunByOther, SecondsDone = 9 }, Carried = [ToolInHand] };
            var card = GuiNow.Of(state, Learned.Nothing, more)[0];
            Assert.Equal(("E", says), (card.Key, card.KeySays));
            Assert.Equal(begunByOther ? "starts over" : "fast way", card.Aside);
        }
    }

    [Fact]
    public void WhatIsTappedIsLetGoOfFirstToo()
    {
        Assert.Equal("let go, then", Shown(new() { E = EHeld.Over, Thing = CellThings.Pack })[0].KeySays);
        Assert.Equal("let go, then", Shown(new() { E = EHeld.Waits, Silo = Lock, Carried = [ToolInBag] })[0].KeySays);
        Assert.Equal(string.Empty, Shown(new() { E = EHeld.Works, Silo = Lock, Carried = [ToolInBag] })[0].KeySays);

        // No key, nothing to let go of.
        Assert.Equal(string.Empty, Shown(new() { E = EHeld.Waits, Silo = Lock with { Party = new(1, 0b010, true) } })[0].KeySays);
    }

    // N2: whose step it is decides, and not the pause alone: a comrade at it works, one who is not has left it standing.
    [Fact]
    public void ACountdownThatNobodyIsAtStandsStillAndSaysSo()
    {
        var bare = Shown(new() { Silo = Theirs, Countdown = TheirCounts })[0];
        Assert.Equal(("Alarm paused", "E", "Take over", true, GuiDo.TakeOver), (bare.Title, bare.Key, bare.Action, bare.Hold, bare.Does));
        Assert.Equal(["starts over", "nobody is at it"], bare.Facts);
        Assert.Equal(string.Empty, bare.Reach);
        Assert.Equal("If you take over, the step starts from its beginning.", bare.Why);

        // With the tool the key that loses nothing comes first, and what E does stands under it.
        foreach (var carried in new[] { ToolInHand, ToolInBag })
        {
            var tool = Shown(new() { Silo = Theirs, Countdown = TheirCounts, Carried = [carried] })[0];
            Assert.Equal(("1", "or hold [E]: starts over", GuiDo.TakeOver), (tool.Key, tool.Aside, tool.Does));
            Assert.Equal("or let go, hold [E]: starts over", Shown(new() { E = EHeld.Waits, Silo = Theirs, Countdown = TheirCounts, Carried = [carried] })[0].Aside);
        }

        // N6: at a step of one's own, with nothing that answers the other's, it is the own work that is told, with its time and its
        // steps: the other's stands still for as long as nobody touches it.
        var tank = new SiloHere(2, WorkWay.Safe, Silo.Ore) { Working = true, SecondsDone = 9, Party = new(0b001, 0, true) };
        var elsewhere = Shown(new() { Silo = tank, Countdown = TheirCounts });
        Assert.Equal((GuiKind.Card, "Free the ore tank", "E", GuiDo.Work, true), (elsewhere[0].Kind, elsewhere[0].Title, elsewhere[0].Key, elsewhere[0].Does, elsewhere[0].Now));
        Assert.NotNull(elsewhere[0].Progress);
        Assert.Contains(elsewhere, i => i.Kind == GuiKind.Steps);
        Assert.Equal("let go, then hold", Shown(new() { E = EHeld.Over, Silo = tank with { Working = false }, Countdown = TheirCounts })[0].KeySays);

        // With the tool there is something to press, also when it is only packed, and out of reach it says to step closer.
        Assert.All([ToolInHand, ToolInBag], c => Assert.Equal(("Alarm paused", "1"), (Shown(new() { Silo = tank, Countdown = TheirCounts, Carried = [c] })[0].Title, Shown(new() { Silo = tank, Countdown = TheirCounts, Carried = [c] })[0].Key)));
        Assert.Equal(GuiKind.Countdown, Shown(new() { Silo = tank with { Working = false, Pause = JobPause.OutOfReach }, Countdown = TheirCounts })[0].Kind);

        // The comrade at it, or a server that does not tell who is where: it runs, and E waits.
        foreach (var silo in new[] { Theirs with { Party = new(0b001, 0b010, true) }, Theirs with { Party = null } })
        {
            var runs = Shown(new() { Silo = silo, Countdown = TheirCounts })[0];
            Assert.Equal(("Alarm soon", string.Empty, GuiDo.Wait), (runs.Title, runs.Key, runs.Does));
        }
    }

    // N7: a comrade who stands there and lets go to change tools has not left. It is said as it is, and the key that would throw
    // their work away is not the orange one; what it does and costs is still told, and it still wants a new press.
    [Fact]
    public void AComradeWhoOnlyLetGoIsNotSaidToBeGone()
    {
        var beside = Theirs with { Party = Theirs.Party! with { InReach = true } };
        var countdown = Shown(new() { Silo = beside, Countdown = TheirCounts })[0];
        Assert.Equal(["starts over", "your comrade let go"], countdown.Facts);
        Assert.Equal(("E", "Take over", GuiDo.TakeOver, false), (countdown.Key, countdown.Action, countdown.Does, countdown.Now));
        Assert.Equal("let go, then hold", Shown(new() { E = EHeld.Waits, Silo = beside, Countdown = TheirCounts })[0].KeySays);
        var card = Shown(new() { Silo = beside, Carried = [ToolInHand] })[0];
        Assert.Equal(("E", "starts over", GuiDo.TakeOver, false), (card.Key, card.Aside, card.Does, card.Now));

        // Gone, or with the tool that stops it at no cost, there is something to press now.
        Assert.True(Shown(new() { Silo = Theirs, Countdown = TheirCounts })[0].Now);
        Assert.True(Shown(new() { Silo = beside, Countdown = TheirCounts, Carried = [ToolInHand] })[0].Now);
        ClientSees At(int xCm) => new() { WorldAtMs = null, E = EHeld.No, HasSilo = true, XCm = Silo.XCm, ZCm = Silo.ZCm, Others = [new(2, 2, xCm, Silo.ZCm)], Job = new JobNow(1, 0, false, 0, Step: 1, DoneSteps: 1) };
        Assert.True(GuiMatch.StateOf(At(Silo.XCm - Silo.ReachCm)).Silo!.Party!.InReach);
        Assert.False(GuiMatch.StateOf(At(Silo.XCm - Silo.ReachCm - 1)).Silo!.Party!.InReach);
    }

    // The repair has one step at a time, and its countdown is in that one: a comrade who works there has not left it.
    [Fact]
    public void ACountdownInTheRepairIsLookedForAtTheRepairsStep()
    {
        var last = LockRepair.Steps.Count - 1;
        var repair = new SiloHere(last, WorkWay.Fast, 0) { Job = JobKind.Repair, Lock = new(0, 100), BegunByOther = true, SecondsDone = 9, Party = new((1 << last) - 1, 1 << last, true) };
        Assert.Equal("Alarm soon", Shown(new() { Silo = repair, Countdown = TheirCounts })[0].Title);
        Assert.Equal("Alarm paused", Shown(new() { Silo = repair with { Party = new((1 << last) - 1, 0, true) }, Countdown = TheirCounts })[0].Title);
    }

    // In the open bag E is the bag's, so nothing there says that it takes a step over.
    [Fact]
    public void BesideTheOpenBagNothingIsSaidOfTakingOver()
    {
        var left = new GuiState { Silo = Theirs, Countdown = TheirCounts, Carried = [ToolInHand, new(CellThings.Pack, GearPlace.None)], ChosenSlot = 0 };
        Assert.Equal("or hold [E]: starts over", Shown(left)[0].Aside);
        var open = Shown(left with { BagOpen = true });
        Assert.Equal((GuiKind.Countdown, string.Empty), (open[0].Kind, open[0].Aside));
        Assert.Equal(GuiDo.None, GuiNow.EDoes(open));
    }

    // A key that is spent does nothing in the bag either, so it is not the orange one until it is let go.
    [Fact]
    public void ASpentKeyIsNotOrangeInTheBag()
    {
        var bag = new GuiState { BagOpen = true, Carried = [new(GearThings.CuttingTorch, GearPlace.None)], ChosenSlot = 0 };
        Assert.Contains(Shown(bag), i => i is { Key: "E", Now: true });
        Assert.DoesNotContain(Shown(bag with { E = EHeld.Over }), i => i.Now);
    }

    // K begins a comrade's half step from its beginning too, and says so where Alt names it.
    [Fact]
    public void KSaysThatItStartsOver()
    {
        string[] Of(SiloHere silo) => [.. GuiNow.Of(new() { Silo = silo, Carried = [ToolInHand] }, Learned.Nothing, true).Single(i => i.Key == "K").Facts];
        Assert.Equal(["starts over"], Of(Theirs));
        Assert.Empty(Of(Lock with { Party = Theirs.Party }));
        Assert.Empty(Of(Theirs with { ByItself = true, Working = true }));
    }

    // In a fight who aims matters more than the suit's number.
    [Fact]
    public void WhoAimsIsNotPushedOutByTheOneWhoIsMarked()
    {
        var fight = new GuiState { Silo = Lock, Carried = [ToolInHand], Target = new(2, 72), Suit = new(34, BodyState.Healthy), AimedAt = new(100, (GuiSide.Left, 60)) };
        Assert.Equal([GuiKind.Card, GuiKind.Target, GuiKind.Notice], Shown(fight).Select(i => i.Kind).Where(k => k != GuiKind.Dots));
        Assert.Contains(Shown(fight with { AimedAt = null, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) }), i => i.Kind == GuiKind.Self);
    }

    // Whatever is so, E never takes a step over without the screen saying so and what it costs.
    [Fact]
    public void ThatETakesOverIsAlwaysSaid()
    {
        var seen = 0;
        foreach (var state in States())
        {
            foreach (var learned in new[] { Learned.Nothing, GuiNow.LearnedOf(state) })
            {
                var items = GuiNow.Of(state, learned, false);
                if (GuiNow.EDoes(items) == GuiDo.TakeOver)
                {
                    seen++;
                    Assert.Contains(items, i => (i.Key == "E" || i.Aside.Contains("[E]", StringComparison.Ordinal)) && string.Join(' ', [.. i.Facts, i.Aside]).Contains("starts over", StringComparison.Ordinal));
                }
            }
        }

        Assert.True(seen > 20);
    }

    // N3: the owner plays with two windows. The one that is left says where the keys are, always, and asks for no key.
    [Fact]
    public void TheWindowWithoutTheKeysSaysSoInEveryStateAndAsksForNothing()
    {
        foreach (var state in States().Concat(GuiStates.All.Concat(GuiStates.InTheMatch).Select(s => s.State)))
        {
            var held = state.Silo is { Working: true, ByItself: false } silo ? silo with { HeldForYou = true } : state.Silo;
            foreach (var left in new[] { state with { KeysElsewhere = true, Silo = held }, state with { KeysElsewhere = true, BagOpen = true } })
            {
                var items = Shown(left);
                Assert.Contains(items, i => i.Title == GuiWords.KeysElsewhere);
                Assert.DoesNotContain(items, i => i.Now);
                Assert.DoesNotContain(items, i => i.Why?.Contains("Keep holding", StringComparison.Ordinal) ?? false);
                Assert.True(GuiNow.Things(items) <= Limits.ThingsAtMost);
            }
        }
    }

    [Fact]
    public void ACountdownInTheWindowThatHoldsForYouSaysThatItRuns()
    {
        var state = new GuiState { KeysElsewhere = true, Silo = Lock with { Working = true, SecondsDone = 17, HeldForYou = true, Party = new(1, 0, true) }, Countdown = Counts, Carried = [ToolInHand] };
        var items = Shown(state);
        Assert.Equal(("Alarm in 8 s", "1", false, "It runs: this window works on for you."), (items[0].Title, items[0].Key, items[0].Now, items[0].Why));
        Assert.Equal("This window has no keys", items[1].Title);

        // Beside what the game says it stands too.
        var said = Shown(state with { Countdown = null, Word = new(WordKind.Refused, (int)ThingRefusal.Busy) });
        Assert.Equal([GuiKind.Card, GuiKind.Word, GuiKind.Word], said.Take(3).Select(i => i.Kind));
    }

    // N4: the server answers within the silo's reach, and the countdown is seen from farther away.
    [Fact]
    public void OutOfReachNoKeyIsNamedAndNothingIsOrange()
    {
        var far = Lock with { SecondsDone = 17, Pause = JobPause.OutOfReach, Party = new(1, 0b010, true) };
        foreach (var (silo, counts) in new[] { (far, TheirCounts), (far with { Party = new(1, 0, true) }, Counts), (Theirs with { Pause = JobPause.OutOfReach }, TheirCounts) })
        {
            foreach (var carried in new Carried[][] { [ToolInHand], [ToolInBag], [TorchInHand, ToolInBag], [] })
            {
                foreach (var held in new[] { EHeld.No, EHeld.Waits })
                {
                    var item = Shown(new() { E = held, Silo = silo, Countdown = counts, Carried = carried })[0];
                    Assert.Equal((string.Empty, string.Empty, string.Empty, false, false, GuiDo.None), (item.Key, item.Action, item.Aside, item.Now, item.HasWays, item.Does));
                    Assert.Equal(GuiDo.None, item.KeyDoes);

                    // One who can do nothing about it there either is not sent there.
                    var helpless = carried.Length == 0 && silo.Party!.ComradesSteps != 0;
                    Assert.Equal(!helpless, item.Facts.Contains("step closer"));
                    Assert.Equal(helpless ? "You cannot stop it. Warn your comrade." : "You cannot reach it from here.", item.Why);
                }
            }
        }

        // The cell's own reach is the screen's.
        ClientSees At(int xCm) => new() { WorldAtMs = null, E = EHeld.No, HasSilo = true, XCm = xCm, ZCm = Silo.ZCm };
        Assert.Equal(JobPause.OutOfReach, GuiMatch.StateOf(At(Silo.XCm - Silo.ReachCm - 1)).Silo!.Pause);
        Assert.Equal(JobPause.None, GuiMatch.StateOf(At(Silo.XCm - Silo.ReachCm)).Silo!.Pause);
    }

    // Minor 1: a second to see that the tool is there and to press. Alone, one can let go, and there is time for all of it.
    [Fact]
    public void WhereThereIsNoTimeToPressAgainNothingSaysPressAgain()
    {
        GuiItem Left(int seconds, bool near, params Carried[] carried) => Shown(new()
        {
            Silo = Lock with { Working = true, SecondsDone = 17, Party = new(1, 0, near) }, Countdown = Counts with { SecondsLeft = seconds }, Carried = carried,
        })[0];
        var takes = GearPlaces.HandSeconds;
        Assert.Equal("1", Left(takes + 2, false, ToolInBag).Key);
        var alone = Left(takes + 1, false, ToolInBag);
        Assert.Equal(("Wheel", "Let go of [E] first: then there is time."), (alone.Key, alone.Why));
        Assert.Equal("A comrade with the tool can stop it.", Left(takes + 1, true, ToolInBag).Why);

        // A swap holds the countdown, and needs only the second.
        Assert.Equal("1", Left(2, false, TorchInHand, ToolInBag).Key);
        Assert.Equal("Wheel", Left(1, false, TorchInHand, ToolInBag).Key);
    }

    // Minor 4: once the job is under way the work comes before a thing on the ground, but for the tool that it lacks.
    [Fact]
    public void AThingBesideTheSiloDoesNotHideTheWorkUnderWay()
    {
        string First(SiloHere silo, CrateRecipe thing, params Carried[] carried) => Shown(new() { Silo = silo, Thing = thing, Carried = carried })[0].Title;
        var tank = new SiloHere(2, WorkWay.Safe, Silo.Ore) { Party = new(0b001, 0, true) };
        Assert.Equal("Free the ore tank", First(tank, CellThings.Pack));
        Assert.Equal("Break the casing", First(new(0, WorkWay.Safe, Silo.Ore) { SecondsDone = 9 }, CellThings.Pack, TorchInHand));
        Assert.Equal("Break the casing", First(new(0, WorkWay.Safe, Silo.Ore) { BegunByOther = true, Party = new(0, 0, true) }, CellThings.Pack, TorchInHand));
        Assert.Equal("Pick up the cell pack", First(new(0, WorkWay.Safe, Silo.Ore) { Party = new(0, 0, true) }, CellThings.Pack));

        // Too far off, or with a comrade at the only step there is, there is no work for E.
        Assert.Equal("Pick up the cell pack", First(tank with { Pause = JobPause.OutOfReach }, CellThings.Pack));
        Assert.Equal("Pick up the cell pack", First(tank with { Party = new(0b011, 0b100, true) }, CellThings.Pack));

        // The lock wants its tool, and it lies there.
        Assert.Equal("Pick up the breaching tool", First(Lock with { SecondsDone = 3 }, GearThings.TestTool));
        Assert.Equal("Bypass the lock", First(Lock with { SecondsDone = 3, Way = WorkWay.Quiet }, GearThings.TestTool));
        Assert.Equal("Bypass the lock", First(Lock with { SecondsDone = 3 }, GearThings.TestTool, ToolInHand));
    }

    // Letting go is no advice beside a line that warns of it.
    [Fact]
    public void WithAComradeThereNothingAdvisesToLetGo()
    {
        var state = new GuiState { Silo = Lock with { Way = WorkWay.Quiet, Working = true, Party = new(1, 0, true) }, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Left) };
        Assert.Equal("Your work gives you away, and quiet is the least it can be.", Shown(state)[1].Why);
        Assert.Equal("Your work gives you away. Let go, and it goes silent.", Shown(state with { Silo = state.Silo with { Party = new(1, 0, false) } })[1].Why);
        foreach (var any in States().Where(s => s.Silo is { Party.Near: true } && s.E == EHeld.No))
        {
            Assert.DoesNotContain(Shown(any with { Notice = state.Notice }), i => i.Why?.Contains("Let go", StringComparison.Ordinal) ?? false);
        }
    }

    // With everything said that the key and the window add, no card is longer than the owner's numbers.
    [Fact]
    public void NoStateBreaksTheWordLimits()
    {
        foreach (var one in States())
        {
            foreach (var state in new[] { one, one with { KeysElsewhere = true }, one with { BagOpen = true, Carried = [.. one.Carried, new(CellThings.Pack, GearPlace.None)], ChosenSlot = one.Carried.Count(c => c.Place == GearPlace.None) } })
            {
                var known = GuiNow.LearnedOf(state);
                foreach (var (learned, more, most) in new[] { (Learned.Nothing, false, Limits.CardWordsFirstTimesAtMost), (known, false, Limits.CardWordsKnownAtMost), (known, true, Limits.CardWordsFirstTimesAtMost) })
                {
                    var items = GuiNow.Of(state, learned, more);
                    Assert.True(more || GuiNow.Things(items) <= Limits.ThingsAtMost);
                    Assert.All(items, i => Assert.True(i.Words <= most, $"{i.Words} of {most}: {i.KeySays} {i.Title} | {string.Join(", ", i.Facts)} | {i.Action} | {i.Aside} | {i.Why}"));
                    Assert.True(items.Count(i => i.Key == "E") <= 1);

                    // The chosen thing's own line in the bag is as wide as the bag: a cell's charge, what E does, and the weight.
                    Assert.All(items.Where(i => i.Kind != GuiKind.Dots), i => Assert.True(i.Facts.Count <= (i.Kind == GuiKind.Bag ? 3 : 2)));
                }
            }
        }
    }

    // Every step of both jobs in every way, whoever is at it, with and without what counts, for every hold of E.
    internal static IEnumerable<GuiState> States()
    {
        foreach (var job in Enum.GetValues<JobKind>())
        {
            var steps = job == JobKind.Repair ? LockRepair.Steps.Count : Silo.Steps.Count;
            foreach (var (step, way) in Enumerable.Range(0, steps).SelectMany(s => WorkWays.Shown.Select(w => (s, w))))
            {
                var done = (1 << step) - 1;
                var at = new SiloHere(step, way, Silo.Ore) { Job = job, Lock = new(0, 100), Party = new(done, 0, true) };
                foreach (var silo in new[]
                {
                    at, at with { Party = new(done, 0, false), SecondsDone = 9 }, at with { Working = true, SecondsDone = 9 }, at with { BegunByOther = true, SecondsDone = 9 },
                    at with { Party = new(done, 1 << step, true) }, at with { Pause = JobPause.OutOfReach, SecondsDone = 9 }, at with { Pause = JobPause.OutOfReach, BegunByOther = true, SecondsDone = 9 },
                })
                {
                    foreach (var carried in new Carried[][] { [], [ToolInHand], [TorchInHand, ToolInBag], [new(GearThings.CuttingTorch, GearPlace.None)] })
                    {
                        foreach (var held in Enum.GetValues<EHeld>())
                        {
                            var state = new GuiState { Silo = silo, Carried = carried, E = held };
                            yield return state;
                            if (Counting(silo) is { } counts)
                            {
                                yield return state with { Countdown = counts };
                            }
                        }
                    }
                }
            }
        }
    }

    // What counts in the step as it stands; a comrade's has no time.
    private static Countdown? Counting(SiloHere silo) => silo.CanHappen is not { } comes ? null
        : silo.BegunByOther || silo.ComradeIsHere ? new(comes.Kind, null) { Comrades = true }
        : new(comes.Kind, 8);

    private static IReadOnlyList<GuiItem> Shown(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);
}

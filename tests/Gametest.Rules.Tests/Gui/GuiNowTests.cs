using System.Text.RegularExpressions;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What is on the screen, from the state alone.
public class GuiNowTests
{
    private static readonly GuiLimits Limits = GuiLimitsFile.Read();
    private static readonly Carried Torch = new(GearThings.CuttingTorch, GearPlace.None);
    private static readonly Carried Tool = new(GearThings.TestTool, GearPlace.None);
    private static readonly SiloHere AtTheLock = new(1, WorkWay.Fast, Silo.Ore);
    private static readonly Countdown LockCounts = new(DisturbanceKind.LockCountdown, 8);
    private static readonly Notice BuoyHears = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right);

    private static readonly GuiState ToolInHand = new()
    {
        InHand = GuiWords.AbilitiesOf(ThingKind.Tool),
        Carried = [Tool with { Place = GearPlace.Tool }],
    };

    // Everything at once: a countdown, the silo, a thing, a comrade, a notice, a target and something in hand.
    private static readonly GuiState Everything = ToolInHand with
    {
        Silo = AtTheLock with { Working = true, SecondsDone = 17 },
        Thing = CellThings.Pack,
        Comrade = new(2, ThingKind.Cassette),
        Countdown = LockCounts,
        Notice = BuoyHears,
        Target = new(2, 72),
    };

    [Fact]
    public void EmptyHandsAndNothingNearShowNothing()
    {
        Assert.Empty(Shown(new GuiState()));
        Assert.Empty(Shown(new GuiState(), more: true));
        Assert.Empty(Shown(new GuiState { Notice = BuoyHears with { By = Channels.None } }));
    }

    [Fact]
    public void SomethingInHandShowsTheRestingDotsAndNothingElse()
    {
        var dots = Assert.Single(Shown(ToolInHand));
        Assert.Equal((GuiKind.Dots, GuiPlace.BottomRight, "Alt"), (dots.Kind, dots.Place, dots.Key));
        Assert.Equal(["1", "2"], dots.Facts);
        Assert.Equal("The dots are what you can do: hold [Alt]", dots.Why);
        Assert.Equal(8, dots.Words);
        var known = Assert.Single(OnceKnown(ToolInHand));
        Assert.Equal((null, true, 0), (known.Why, known.HasMore, known.Words));
        Assert.Equal(0, GuiNow.Things([dots]));
        Assert.Equal(8, GuiNow.AbilityPlaces);
    }

    [Fact]
    public void ASiloInReachGivesOneCard()
    {
        var card = Assert.Single(Shown(ToolInHand with { InHand = [], Silo = AtTheLock }));
        Assert.Equal((GuiKind.Card, GuiPlace.BottomMiddle, "E", "Bypass the lock"), (card.Kind, card.Place, card.Key, card.Title));
        Assert.Equal(["30 s", "heard 60 m away", "fast way"], card.Facts);
        Assert.Equal(["30 s", "heard 60 m", "fast"], OnceKnown(ToolInHand with { InHand = [], Silo = AtTheLock })[0].Facts);
        Assert.NotNull(card.Why);
        Assert.Null(card.Progress);
    }

    // The numbers follow the silo's own table in every step and way.
    [Fact]
    public void TimeReachAndPriceAreTheSilosOwn()
    {
        foreach (var (step, way) in StepsAndWays())
        {
            var card = OnceKnown(new GuiState { Silo = new SiloHere(step, way, Silo.Ore) })[0];
            var work = Silo.Steps[step].In(way);
            Assert.Equal(work.Name, card.Title, ignoreCase: true);
            Assert.Contains(WorkWays.Name(way), card.Facts);
            Assert.Contains($"{work.Seconds} s", card.Facts);
            Assert.Contains($"heard {Sensing.ReachCm(work.Sound, 300) / 100} m", card.Facts);
            var ore = Silo.Steps[step].OreLost(way);
            Assert.Equal(ore > 0, card.Facts.Contains($"−{ore} ore"));
        }
    }

    [Fact]
    public void WhileWorkingTheCardCountsDownAndHasALine()
    {
        var card = Shown(new GuiState { Silo = new SiloHere(0, WorkWay.Fast, Silo.Ore) { SecondsDone = 10, Working = true } })[0];
        Assert.Contains("30 s", card.Facts);
        Assert.NotNull(card.Progress);
        Assert.Equal(0.25, card.Progress.Value, 3);
    }

    [Fact]
    public void AStepBegunBySomeoneElseSaysThatItStartsAgain()
    {
        var card = OnceKnown(new GuiState { Silo = new SiloHere(0, WorkWay.Fast, Silo.Ore) { SecondsDone = 10, BegunByOther = true } })[0];
        Assert.Equal(["restarts", "40 s", "heard 450 m", "no torch"], card.Facts);
        Assert.Null(card.Progress);
    }

    [Fact]
    public void NoKeyIsOfferedWhereAKeyDoesNothing()
    {
        SiloHere[] waiting =
        [
            AtTheLock with { Pause = JobPause.OtherHand },
            AtTheLock with { Pause = JobPause.NotStill },
            new SiloHere(Silo.Steps.Count, WorkWay.Safe, 900),
        ];
        string[] says = ["someone else is working", "stand still", "900 ore inside"];
        for (var i = 0; i < waiting.Length; i++)
        {
            var card = Assert.Single(Shown(new GuiState { Silo = waiting[i], Carried = [Tool with { Place = GearPlace.Tool }] }));
            Assert.Equal((GuiKind.Card, string.Empty), (card.Kind, card.Key));
            Assert.Equal([says[i]], card.Facts);
        }
    }

    // Both hold E at the lift, so E is offered to the one who comes first, with all that the choice costs.
    [Fact]
    public void AStepThatWaitsForASecondPersonSaysSoAndStillOffersE()
    {
        var lift = new SiloHere(3, WorkWay.Fast, Silo.Ore) { NeedsTwo = true };
        var card = Shown(new GuiState { Silo = lift })[0];
        Assert.Equal(("E", "Lift aboard"), (card.Key, card.Title));
        Assert.Equal(["20 s", "heard 180 m away", "needs two people", "fast way"], card.Facts);
        Assert.Equal(["20 s", "heard 180 m", "needs two people", "fast"], OnceKnown(new GuiState { Silo = lift })[0].Facts);
        Assert.Contains("comrade", card.Why, StringComparison.Ordinal);
        Assert.Equal(
            ["20 s", "heard 180 m", "fast"],
            OnceKnown(new GuiState { Silo = lift with { Working = true } })[0].Facts);
    }

    [Fact]
    public void AWayThatBreaksTheLockSaysSo()
    {
        var breaks = AtTheLock with { BreaksLock = true };
        var card = OnceKnown(ToolInHand with { Silo = breaks })[0];
        Assert.Equal(["30 s", "heard 60 m", "breaks it", "fast"], card.Facts);

        // The price and the missing tool have no room together on the known card: the tool is among the words of Alt.
        var state = new GuiState { Silo = breaks };
        var noTool = Shown(state)[0];
        Assert.Equal(card.Facts, OnceKnown(state)[0].Facts);
        Assert.StartsWith("Halfway, you start its alarm countdown. No breaching tool packed.", noTool.Why, StringComparison.Ordinal);
        Assert.True(GuiNow.Of(state, Known(state), false)[0].HasMore);
        Assert.StartsWith("No breaching tool.", Shown(new GuiState { Silo = breaks with { Working = true } })[0].Why, StringComparison.Ordinal);
        Assert.StartsWith("No breaching tool.", Shown(new GuiState { Silo = breaks with { BegunByOther = true } })[0].Why, StringComparison.Ordinal);
    }

    [Fact]
    public void AToolInTheBagIsOfferedBeforeTheWorkThatNeedsIt()
    {
        var other = Shown(new GuiState { Silo = AtTheLock, Carried = [Torch with { Place = GearPlace.Tool }, Tool] })[0];
        Assert.Equal(("E", "Take out the breaching tool"), (other.Key, other.Title));
        Assert.Equal([$"takes {GearPlaces.SwapSeconds} s"], other.Facts);
        var empty = Shown(new GuiState { Silo = AtTheLock, Carried = [Tool] })[0];
        Assert.Equal([$"takes {GearPlaces.HandSeconds} s"], empty.Facts);
        var busy = Shown(new GuiState { Silo = AtTheLock with { Working = true }, Carried = [Tool] })[0];
        Assert.Equal("Bypass the lock", busy.Title);
    }

    [Fact]
    public void AToolThatIsNotPackedIsSaidOnTheWork()
    {
        var card = Shown(new GuiState { Silo = AtTheLock })[0];
        Assert.Equal(("E", "Bypass the lock"), (card.Key, card.Title));
        Assert.Contains("no breaching tool", card.Facts);
    }

    [Fact]
    public void ATakenOutToolCountsDownOnTheCard()
    {
        var card = Shown(new GuiState { Silo = AtTheLock, Carried = [Tool], Coming = new(ThingKind.Tool, 3) })[0];
        Assert.Equal((string.Empty, "Taking out the breaching tool"), (card.Key, card.Title));
        Assert.Equal(["3 s"], card.Facts);
    }

    [Theory]
    [InlineData(DisturbanceKind.LockCountdown, "Freeze the Counter")]
    [InlineData(DisturbanceKind.CasingBinds, "Cool the Cut")]
    public void ACountdownTakesTheCardsPlaceAndNamesTheKey(DisturbanceKind kind, string answer)
    {
        var tool = ToolAbilities.ToolOf(DisturbanceText.Answer(kind, Silo.Numbers));
        var step = kind == DisturbanceKind.LockCountdown ? 1 : 0;
        var state = new GuiState
        {
            Silo = new SiloHere(step, WorkWay.Fast, Silo.Ore) { Working = true, SecondsDone = 15 },
            Countdown = new(kind, 8),
            Carried = [new(RecipeOf(tool), GearPlace.Tool)],
        };
        var item = Assert.Single(Shown(state));
        Assert.StartsWith("Press [1] to", item.Why, StringComparison.Ordinal);
        Assert.Equal((GuiKind.Countdown, GuiPlace.BottomMiddle, "1", answer), (item.Kind, item.Place, item.Key, item.Title));
        Assert.Equal(["8 s"], item.Facts);

        // The line is the time that is left, and so it empties.
        Assert.NotNull(item.Progress);
        Assert.Equal(0.8, item.Progress.Value, 3);
        Assert.Equal(0.2, Shown(state with { Countdown = new(kind, 2) })[0].Progress!.Value, 3);
    }

    [Fact]
    public void ACountdownWhoseToolIsNotInHandSaysWhereItIs()
    {
        var packed = Shown(new GuiState { Countdown = LockCounts, Carried = [Torch with { Place = GearPlace.Tool }, Tool] })[0];
        Assert.Equal(("E", "Take out the breaching tool"), (packed.Key, packed.Title));
        Assert.Equal(["8 s", $"takes {GearPlaces.SwapSeconds} s"], packed.Facts);
        var missing = Shown(new GuiState { Countdown = LockCounts })[0];
        Assert.Equal((string.Empty, "The breaching tool is not packed"), (missing.Key, missing.Title));
        Assert.Equal(["8 s"], missing.Facts);
        var coming = Shown(new GuiState { Countdown = LockCounts, Carried = [Tool], Coming = new(ThingKind.Tool, 2) })[0];
        Assert.Equal((string.Empty, "Taking out the breaching tool"), (coming.Key, coming.Title));
        var another = Shown(new GuiState { Countdown = LockCounts, Carried = [Torch, Tool], Coming = new(ThingKind.Torch, 2) })[0];
        Assert.Equal((string.Empty, "Taking out the cutting torch"), (another.Key, another.Title));
        var leaving = Shown(new GuiState { Countdown = LockCounts, Carried = [Torch, Tool with { Place = GearPlace.Tool }], Coming = new(ThingKind.Torch, 2) })[0];
        Assert.Equal(("1", "Freeze the Counter"), (leaving.Key, leaving.Title));
        Assert.All([packed, missing, coming, another, leaving], i => Assert.Equal(GuiKind.Countdown, i.Kind));
    }

    [Fact]
    public void NeverMoreThanThreeThingsAndTheLeastImportantWaits()
    {
        var all = Shown(Everything);
        Assert.Equal([GuiKind.Countdown, GuiKind.Notice, GuiKind.Target, GuiKind.Dots], all.Select(i => i.Kind));
        Assert.Equal(
            [GuiKind.Card, GuiKind.Notice, GuiKind.Target, GuiKind.Dots],
            Shown(Everything with { Countdown = null }).Select(i => i.Kind));
        Assert.Equal(
            [GuiKind.Card, GuiKind.Target, GuiKind.Ability, GuiKind.Ability],
            Shown(Everything with { Countdown = null, Notice = null }).Select(i => i.Kind));
    }

    // The limit of three is the quiet screen's; Alt has its own, in the share of the screen, and the bench measures it.
    [Fact]
    public void AltUnfoldsTheRowWhateverElseIsShown()
    {
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Notice, GuiKind.Target, GuiKind.Ability],
            Shown(Everything, more: true).Select(i => i.Kind).Distinct());
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Bag, GuiKind.Notice, GuiKind.Ability],
            Shown(Everything with { BagOpen = true }, more: true).Select(i => i.Kind).Distinct());
    }

    // Every mix of what can be true, first times, known and with Alt.
    [Fact]
    public void WhateverIsTrueAtOnceTheScreenKeepsItsRules()
    {
        Carried[] full = [Torch with { Chosen = true }, new(GearThings.TestSuit, GearPlace.None)];
        for (var mix = 0; mix < 4096; mix++)
        {
            bool Has(int bit) => (mix & (1 << bit)) != 0;
            var state = new GuiState
            {
                Silo = Has(0) ? Everything.Silo! with { Working = !Has(9) } : null,
                Thing = Has(1) ? Everything.Thing : null,
                Comrade = Has(2) ? Everything.Comrade : null,
                Countdown = Has(3) ? LockCounts : null,
                Notice = Has(4) ? BuoyHears : null,
                Target = Has(5) ? Everything.Target : null,
                InHand = Has(6) ? ToolInHand.InHand : [],
                Carried = [.. Has(6) ? ToolInHand.Carried : [], .. Has(10) ? full : []],
                Coming = Has(11) ? new(ThingKind.Torch, 3) { Swaps = Has(6) } : null,
                InHandChanged = Has(7),
                BagOpen = Has(8),
            };
            foreach (var (learned, more) in new[] { (Learned.Nothing, false), (Known(state), false), (Known(state), true) })
            {
                var items = GuiNow.Of(state, learned, more);
                Assert.True(more || GuiNow.Things(items) <= Limits.ThingsAtMost, $"mix {mix}");
                Assert.True(items.Count(i => i.Key == "E") <= 1, $"mix {mix}");
                Assert.True(items.Count(i => i.Kind is GuiKind.Card or GuiKind.Countdown) <= 1, $"mix {mix}");
                var places = items.Select(i => (i.Kind, i.Place)).Distinct().Select(p => p.Place).ToList();
                Assert.Equal(places.Distinct().Count(), places.Count);
                Assert.Equal(state.InHand.Count > 0 && (more || !state.BagOpen), items.Any(i => i.Kind is GuiKind.Dots or GuiKind.Ability));
                Assert.False(more && items.Any(i => i.Kind == GuiKind.Dots), $"mix {mix}");
                Assert.True(items.Count(i => i.Now) <= 1, $"mix {mix}");
                Assert.DoesNotContain(items, i => i.Now && i.Key.Length == 0);
                Assert.False(!more && Has(3) && items.Any(i => i.Kind != GuiKind.Countdown && (i.Why is not null || i.Kind == GuiKind.Ability)), $"mix {mix}");
            }
        }
    }

    [Fact]
    public void TheOpenBagIsAloneSaveForACountdownAndANotice()
    {
        Assert.Equal([GuiKind.Bag, GuiKind.Notice], Shown(Everything with { BagOpen = true, Countdown = null }).Select(i => i.Kind).Distinct());
        Assert.Equal([GuiKind.Countdown, GuiKind.Bag, GuiKind.Notice], Shown(Everything with { BagOpen = true }).Select(i => i.Kind).Distinct());
    }

    // A countdown asks for E while the bag is open: E may not mean two things.
    [Fact]
    public void WhileACountdownAsksForETheBagDoesNot()
    {
        var state = new GuiState { BagOpen = true, Countdown = LockCounts, Carried = [Tool, Torch with { Chosen = true }] };
        Assert.Equal(["E", "B", "", ""], Shown(state).Select(i => i.Key));
        Assert.Empty(Shown(state).Single(i => i.Title == "Cutting torch").Facts);
        var inHand = Shown(state with { Carried = [Tool with { Place = GearPlace.Tool }, Torch with { Chosen = true }] });
        Assert.Equal(["1", "B", "E"], inHand.Select(i => i.Key));
    }

    [Fact]
    public void TheBagListsWhatIsInItAndWhatECanDo()
    {
        var bag = Shown(new GuiState
        {
            BagOpen = true,
            Carried =
            [
                Tool with { Place = GearPlace.Tool },
                Torch with { Chosen = true },
                new(CellThings.Cassette, GearPlace.None, 7250),
                new(CellThings.Pack, GearPlace.None, 500),
            ],
        });
        Assert.Equal(["Backpack", "Cutting torch", "Cassette", "Cell pack"], bag.Select(i => i.Title));
        Assert.Equal(["B", "E", "", ""], bag.Select(i => i.Key));
        Assert.Equal([$"take in hand, {GearPlaces.SwapSeconds} s"], bag[1].Facts);
        Assert.Equal(["7.25 of 10 kWh"], bag[2].Facts);
        Assert.Matches(new Regex("^[0-9.]+ of 30 kg, [0-9]+ of 65 l$"), Assert.Single(bag[0].Facts));
    }

    [Fact]
    public void TheChosenThingSaysWhatEDoesWithIt()
    {
        string Fact(CrateRecipe recipe) => Shown(new GuiState { BagOpen = true, Carried = [new(recipe, GearPlace.None, 0, true)] })[1].Facts[0];
        Assert.Equal($"take in hand, {GearPlaces.HandSeconds} s", Fact(GearThings.CuttingTorch));
        Assert.Equal($"put on, {GearPlaces.WornSeconds} s", Fact(GearThings.TestSuit));
        Assert.Equal("put down", Fact(CrateRecipe.First));
    }

    [Fact]
    public void AnEmptyBagSaysSo() =>
        Assert.Equal(["empty"], Assert.Single(Shown(new GuiState { BagOpen = true })).Facts);

    [Fact]
    public void ThingsAndComradesAreOnE()
    {
        var thing = Assert.Single(Shown(new GuiState { Thing = CellThings.Pack }));
        Assert.Equal(("E", "Pick up the cell pack"), (thing.Key, thing.Title));
        Assert.Equal(["1.0 kg"], thing.Facts);
        var comrade = Assert.Single(Shown(new GuiState { Comrade = new(2, ThingKind.Cassette) }));
        Assert.Equal(("E", "Give the cassette to Player 2"), (comrade.Key, comrade.Title));
    }

    [Fact]
    public void AThingComesBeforeTheSiloButNotBeforeTheWork()
    {
        var both = new GuiState { Thing = CellThings.Pack, Silo = new SiloHere(0, WorkWay.Safe, Silo.Ore), Comrade = new(2, ThingKind.Pack) };
        Assert.Equal("Pick up the cell pack", Shown(both)[0].Title);
        Assert.Equal("Break the casing", Shown(both with { Thing = null })[0].Title);
        Assert.Equal("Break the casing", Shown(both with { Silo = both.Silo with { Working = true } })[0].Title);
    }

    [Theory]
    [InlineData(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right, "The valley buoy hears you", GuiPlace.RightEdge, "on your right")]
    [InlineData(NoticedBy.Buoy, 2, Channels.Vibration, GuiSide.Left, "The ridge buoy feels you", GuiPlace.LeftEdge, "on your left")]
    [InlineData(NoticedBy.Player, 2, Channels.Light, GuiSide.Ahead, "Player 2 sees you", GuiPlace.TopEdge, "ahead of you")]
    [InlineData(NoticedBy.Player, 2, Channels.Sound, GuiSide.Behind, "Player 2 hears you", GuiPlace.BottomEdge, "behind you")]
    public void ANoticeStandsAtTheEdgeItComesFrom(NoticedBy who, byte id, Channels by, GuiSide side, string line, GuiPlace place, string where)
    {
        var notice = Assert.Single(Shown(new GuiState { Notice = new(who, id, by, side) }));
        Assert.Equal((GuiKind.Notice, place, line), (notice.Kind, notice.Place, notice.Title));
        Assert.Equal([where], notice.Facts);
    }

    // Slowing down is no help to one who stands and works: it is the work that is heard.
    [Fact]
    public void WhatHelpsAgainstBeingHeardFollowsWhatIsHeard()
    {
        var walking = Shown(new GuiState { Notice = BuoyHears })[0].Why;
        var fast = Shown(new GuiState { Notice = BuoyHears, Silo = AtTheLock with { Working = true } })[1].Why;
        var quiet = Shown(new GuiState { Notice = BuoyHears, Silo = AtTheLock with { Working = true, Way = WorkWay.Quiet } })[1].Why;
        Assert.Contains("Creep", walking, StringComparison.Ordinal);
        Assert.Contains("slower and quieter", fast, StringComparison.Ordinal);
        Assert.Contains("Let go", quiet, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTargetShowsItsLock()
    {
        var target = Shown(new GuiState { Target = new(2, 72) })[0];
        Assert.Equal((GuiKind.Target, GuiPlace.AtTarget, "72 %"), (target.Kind, target.Place, target.Title));
        Assert.NotNull(target.Progress);
        Assert.Equal(0.72, target.Progress.Value, 3);
    }

    [Fact]
    public void TheDotsBecomeTheRowWhileThereIsATargetOrAChange()
    {
        bool Row(GuiState s, bool more = false) => Shown(s, more).Any(i => i.Kind == GuiKind.Ability);
        Assert.False(Row(ToolInHand));
        Assert.True(Row(ToolInHand with { Target = new(2, 10) }));
        Assert.True(Row(ToolInHand with { InHandChanged = true }));
        Assert.True(Row(ToolInHand, more: true));
        Assert.DoesNotContain(Shown(ToolInHand, more: true), i => i.Kind == GuiKind.Dots);
    }

    // The countdown names its key itself: the row would say the same words again, or those of the wrong tool.
    [Fact]
    public void ACountdownKeepsTheDotsAndAltStillUnfoldsTheRow()
    {
        var counts = ToolInHand with { Countdown = LockCounts };
        Assert.Equal([GuiKind.Countdown, GuiKind.Dots], Shown(counts).Select(i => i.Kind));
        Assert.Equal([GuiKind.Countdown, GuiKind.Dots], Shown(counts with { InHandChanged = true }).Select(i => i.Kind));
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Target, GuiKind.Dots],
            Shown(counts with { Target = new(2, 72) }).Select(i => i.Kind));
        Assert.Equal([GuiKind.Countdown, GuiKind.Ability], Shown(counts, more: true).Select(i => i.Kind).Distinct());
    }

    [Fact]
    public void WhileACountdownIsShownOnlyItSaysWhy()
    {
        foreach (var state in new[] { Everything, Everything with { BagOpen = true } })
        {
            var all = Shown(state);
            Assert.Equal([GuiKind.Countdown], all.Where(i => i.Why is not null).Select(i => i.Kind));

            // What was not said is not learned, and Alt brings it out.
            var others = all.Where(i => i.Kind is GuiKind.Notice or GuiKind.Target || i.Key == "B").ToList();
            Assert.Equal(2, others.Count);
            Assert.All(others, i => Assert.Equal((string.Empty, true), (i.Learns, i.HasMore)));
            Assert.All(Shown(state, more: true).Where(i => i.Kind is GuiKind.Notice or GuiKind.Target || i.Key == "B"), i => Assert.NotNull(i.Why));
        }
    }

    [Fact]
    public void AnEmptyPlaceIsOneShortLine()
    {
        var empty = Shown(ToolInHand, more: true).Where(i => i.Key is "3" or "5").ToList();
        Assert.Equal(["3 and 4: suit modules, none yet", "5 to 8: skill chips, none yet"], empty.Select(i => i.Title));
        Assert.All(empty, i => Assert.True(i is { Why: null, Facts.Count: 0, HasMore: false, Ready: false }));
    }

    [Fact]
    public void OneKeyAtMostIsToBePressedNow()
    {
        string Now(GuiState state) => string.Join(' ', Shown(state).Where(i => i.Now).Select(i => $"{i.Kind} {i.Key}"));
        var carbine = new GuiState { InHand = GuiWords.Carbine(0, 0) };
        var bag = new GuiState { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, Torch with { Chosen = true }] };
        Assert.Equal("Countdown 1", Now(Everything));
        Assert.Equal("Card E", Now(Everything with { Countdown = null }));
        Assert.Equal("Bag E", Now(bag));
        Assert.Equal("Countdown 1", Now(bag with { Countdown = LockCounts }));
        Assert.Equal("Bag E", Now(bag with { Countdown = LockCounts, Carried = [Torch with { Chosen = true }] }));
        Assert.Equal("Ability 1", Now(carbine with { Target = new(2, 72) }));
        Assert.Equal("Ability 2", Now(new GuiState { InHand = GuiWords.Carbine(6, 0), Target = new(2, 72) }));
        Assert.Empty(Now(new GuiState { InHand = GuiWords.Carbine(6, 6), Target = new(2, 72) }));
        Assert.Empty(Now(carbine with { InHandChanged = true }));
        Assert.Empty(Now(carbine with { Notice = BuoyHears }));
        Assert.Equal("Ability 1", Now(carbine with { Target = new(2, 72), Silo = AtTheLock with { Pause = JobPause.OtherHand } }));
    }

    [Fact]
    public void AnAbilitySaysWhetherItIsReady()
    {
        var state = new GuiState { InHand = GuiWords.Carbine(0, 6), Target = new(2, 72) };
        Assert.Equal([true, false], Shown(state).Where(i => i.Kind == GuiKind.Ability).Select(i => i.Ready));
        Assert.Equal([true, false, false, false], Shown(state, more: true).Where(i => i.Kind == GuiKind.Ability).Select(i => i.Ready));
    }

    [Fact]
    public void TheRowSaysWhatIsNotReadyInWordsAndAltSaysTheRest()
    {
        var state = new GuiState { InHand = GuiWords.Carbine(0, 6), Target = new(2, 72) };
        var row = Shown(state).Where(i => i.Kind == GuiKind.Ability).ToList();
        Assert.Equal(["1", "2"], row.Select(i => i.Key));
        Assert.Equal(["Controlled Burst", "Covering Fire"], row.Select(i => i.Title));
        Assert.Empty(row[0].Facts);
        Assert.Equal(["ready in 6 s"], row[1].Facts);
        Assert.All(row, i => Assert.Null(i.Why));

        var known = GuiNow.Of(state, Known(state), false).Where(i => i.Kind == GuiKind.Ability).ToList();
        Assert.All(known, i => Assert.Equal(string.Empty, i.Title));
        Assert.Equal(["ready in 6 s"], known[1].Facts);

        var open = GuiNow.Of(state, Known(state), true).Where(i => i.Kind == GuiKind.Ability).ToList();
        Assert.Equal(["1", "2", "3", "5"], open.Select(i => i.Key));
        Assert.Equal(["ready"], open[0].Facts);
        Assert.All(open.Take(2), i => Assert.False(string.IsNullOrEmpty(i.Why)));
    }

    [Fact]
    public void TheFourthTimeThereIsNoWhyAndAltBringsItBack()
    {
        var state = new GuiState { Silo = new SiloHere(0, WorkWay.Fast, Silo.Ore) };
        var (showings, learned) = (Showings.None, Learned.Nothing);
        for (var time = 0; time < Limits.FirstTimes; time++)
        {
            var shown = GuiNow.Of(state, learned, false);
            Assert.NotNull(shown[0].Why);
            Assert.False(shown[0].HasMore);
            (showings, learned) = showings.Next(shown, time * 10_000, learned);
            (showings, learned) = showings.Next([], (time * 10_000) + 5000, learned);
        }

        var fourth = GuiNow.Of(state, learned, false)[0];
        Assert.Null(fourth.Why);
        Assert.True(fourth.HasMore);
        var more = GuiNow.Of(state, learned, true)[0];
        Assert.NotNull(more.Why);
        Assert.False(more.HasMore);
        Assert.NotNull(GuiNow.Of(new GuiState { Silo = new SiloHere(1, WorkWay.Fast, Silo.Ore) }, learned, false)[0].Why);
    }

    [Fact]
    public void TheListHasTheTwelveStates() =>
        Assert.Equal(
            [
                "empty hands", "carbine at rest", "heard by the buoy", "a thing to pick up", "the wrong tool in hand",
                "the silo's lock", "working", "the lock counts", "the lift needs a second hand", "combat", "the bag",
                "Alt held in combat",
            ],
            GuiStates.All.Select(s => s.Name));

    [Fact]
    public void EveryStateInTheListKeepsTheLimits()
    {
        foreach (var scene in GuiStates.All)
        {
            Keeps(scene.Name, scene.State);
            Assert.True(GuiNow.Things(GuiNow.Of(scene.State, Learned.Nothing, false)) <= Limits.ThingsAtMost);
        }
    }

    // Every step, way, place of the tool and hold-up at the silo, and every countdown.
    [Fact]
    public void EveryCardTheGameCanShowKeepsTheWordLimits()
    {
        foreach (var (step, way) in StepsAndWays())
        {
            var disturbance = Disturbances.ForSilo(step, way);
            ThingKind? tool = disturbance is null ? null : ToolAbilities.ToolOf(disturbance.Answer);
            var silo = new SiloHere(step, way, Silo.Ore);
            SiloHere[] silos =
            [
                silo, silo with { Working = true, SecondsDone = 1 }, silo with { SecondsDone = 1 }, silo with { BegunByOther = true, SecondsDone = 1 },
                silo with { Pause = JobPause.OtherHand }, silo with { Pause = JobPause.NotStill }, silo with { NeedsTwo = step == 3 },
                silo with { Phase = DisturbancePhase.Answered }, silo with { Phase = DisturbancePhase.WentOff, Working = true },
                silo with { Pause = JobPause.OutOfReach }, silo with { Pause = JobPause.HandsBusy },
                silo with { NeedsTwo = step == 3, BegunByOther = true, SecondsDone = 1 },
                silo with { StepsDone = Silo.Steps.Count },
            ];

            // What the lock's fast way costs with #120.
            foreach (var here in step == 1 && way == WorkWay.Fast ? silos.Concat(silos.Select(s => s with { BreaksLock = true })) : silos)
            {
                foreach (var state in ToolPlaces(tool ?? ThingKind.Torch))
                {
                    Keeps($"step {step + 1}, {way}", state with { Silo = here, Notice = BuoyHears });
                    if (disturbance is not null)
                    {
                        Keeps($"countdown {disturbance.Kind}", state with { Silo = here, Countdown = new(disturbance.Kind, 10) });
                    }
                }
            }
        }

        foreach (var kind in Enum.GetValues<ThingKind>())
        {
            Keeps($"thing {kind}", new GuiState { Thing = RecipeOf(kind) });
            Keeps($"full bag, thing {kind}", new GuiState { Thing = RecipeOf(kind), Carried = [new(GearThings.TestSuit, GearPlace.None), new(SmallCrate, GearPlace.None), new(SmallCrate, GearPlace.None), new(SmallCrate, GearPlace.None)] });
            Keeps($"give {kind}", new GuiState { Comrade = new(12, kind) });
        }

        foreach (var by in new[] { Channels.Heat, Channels.Sound, Channels.Vibration })
        {
            Keeps($"notice {by}", new GuiState { Notice = new(NoticedBy.Buoy, 1, by, GuiSide.Left), Target = new(12, 100) });
            Keeps($"player's notice {by}", new GuiState { Notice = new(NoticedBy.Player, 12, by, GuiSide.Left) });
        }
    }

    // The text stands on one line in the picture's typeface; signs it may lack, and today's key names, stay out.
    [Fact]
    public void NoWordsNameAnOldKey()
    {
        foreach (var scene in GuiStates.All)
        {
            foreach (var item in GuiNow.Of(scene.State, Learned.Nothing, true))
            {
                Assert.DoesNotMatch(new Regex(@"\b[FQHKGRULC]\b"), string.Join(' ', [item.Title, .. item.Facts, item.Why ?? string.Empty]));
                Assert.DoesNotContain('·', string.Join(' ', item.Facts));
            }
        }
    }

    private static void Keeps(string name, GuiState state)
    {
        foreach (var (learned, more, most) in new[]
        {
            (Learned.Nothing, false, Limits.CardWordsFirstTimesAtMost),
            (Known(state), false, Limits.CardWordsKnownAtMost),
            (Known(state), true, Limits.CardWordsFirstTimesAtMost),
        })
        {
            foreach (var item in GuiNow.Of(state, learned, more))
            {
                Assert.True(
                    item.Words <= most,
                    $"{name}: {item.Words} words of {most}: {item.Title} | {string.Join(", ", item.Facts)} | {item.Why}");
            }
        }
    }

    private static IReadOnlyList<GuiItem> OnceKnown(GuiState state) => GuiNow.Of(state, Known(state), false);

    private static IReadOnlyList<GuiItem> Shown(GuiState state, bool more = false) => GuiNow.Of(state, Learned.Nothing, more);

    private static Learned Known(GuiState state)
    {
        var learned = Learned.Nothing;
        for (var time = 0; time < Limits.FirstTimes; time++)
        {
            learned = GuiNow.Of(state, learned, true).Concat(GuiNow.Of(state, learned, false)).DistinctBy(i => i.Learns).Select(i => i.Learns).Where(k => k.Length > 0).Aggregate(learned, (l, k) => l.With(k));
        }

        return learned;
    }

    private static IEnumerable<(int Step, WorkWay Way)> StepsAndWays() =>
        Enumerable.Range(0, Silo.Steps.Count).SelectMany(step => WorkWays.Shown.Select(way => (step, way)));

    private static GuiState[] ToolPlaces(ThingKind tool)
    {
        var recipe = RecipeOf(tool);
        var other = new Carried(tool == ThingKind.Torch ? GearThings.TestTool : GearThings.CuttingTorch, GearPlace.Tool);
        return
        [
            new GuiState(),
            new GuiState { Carried = [new(recipe, GearPlace.Tool)], InHand = GuiWords.AbilitiesOf(tool) },
            new GuiState { Carried = [other, new(recipe, GearPlace.None)] },
            new GuiState { Carried = [other, new(recipe, GearPlace.None)], Coming = new(tool, 4) { Swaps = true } },
            new GuiState { Carried = [new(recipe, GearPlace.None)], Coming = new(tool, 3) },
            new GuiState { Carried = [new(recipe, GearPlace.None)], Coming = new(ThingKind.Suit, 10) { To = GearPlace.ChestPlate } },
            new GuiState { Carried = [other, new(recipe, GearPlace.None), new(GearThings.TestSuit, GearPlace.None), new(SmallCrate, GearPlace.None)] },
        ];
    }

    // Six litres, to fill a bag with. The cell pack was once so large.
    private static readonly CrateRecipe SmallCrate = new(200, 200, 150, 30, 900, 3);

    private static CrateRecipe RecipeOf(ThingKind kind) => kind switch
    {
        ThingKind.Pack => CellThings.Pack,
        ThingKind.Cassette => CellThings.Cassette,
        ThingKind.Tool => GearThings.TestTool,
        ThingKind.Suit => GearThings.TestSuit,
        ThingKind.Torch => GearThings.CuttingTorch,
        _ => CrateRecipe.First,
    };
}

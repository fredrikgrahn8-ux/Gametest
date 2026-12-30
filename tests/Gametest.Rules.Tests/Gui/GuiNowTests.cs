using System.Text.RegularExpressions;
using Gametest.Logic;
using Gametest.Logic.Outposts;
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

    private static readonly GuiState BesideBothTools = new() { BagOpen = true, Carried = [Tool, Torch], Ore = 475, ChosenSlot = 1 };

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
        Assert.Equal(["1"], dots.Facts);
        Assert.Equal("The dots are what you can do: hold [Alt]", dots.Why);
        Assert.Equal(8, dots.Words);
        var known = Assert.Single(OnceKnown(ToolInHand));
        Assert.Equal((null, true, 0), (known.Why, known.HasMore, known.Words));
        Assert.Equal(0, GuiNow.Things([dots]));

        // One lesson at a time: beside a card that explains itself they rest without a word.
        var beside = Shown(ToolInHand with { Silo = AtTheLock });
        Assert.Equal([(GuiKind.Card, true), (GuiKind.Dots, false)], beside.Select(i => (i.Kind, i.Why is not null)));
    }

    // A press meant for the bag never begins to work, whatever counts beside it.
    [Fact]
    public void InTheBagETakesOnlyWhatIsNamed()
    {
        var worn = new Carried(GearThings.TestSuit, GearPlace.ChestPlate);
        var counting = ToolInHand with
        {
            Silo = AtTheLock with { Working = true, SecondsDone = 17 },
            Countdown = new(DisturbanceKind.LockCountdown, 8),
            BagOpen = true,
            Carried = [worn, worn with { Place = GearPlace.None }],
            ChosenSlot = 0,
        };
        Assert.Equal(GuiDo.None, GuiNow.EDoes(Shown(counting)));
        Assert.Equal(GuiDo.PutOn, GuiNow.EDoes(Shown(counting with { Carried = [counting.Carried[1]] })));
        Assert.Equal(GuiDo.Work, GuiNow.EDoes(Shown(counting with { BagOpen = false })));
    }

    [Fact]
    public void ASiloInReachGivesOneCard()
    {
        var card = Assert.Single(Shown(ToolInHand with { InHand = [], Silo = AtTheLock }));
        Assert.Equal((GuiKind.Card, GuiPlace.BottomMiddle, "E", "Bypass the lock"), (card.Kind, card.Place, card.Key, card.Title));
        Assert.Equal(["30 s", "heard 60 m away"], card.Facts);
        Assert.Equal(("Wheel", "fast way"), (card.AsideKey, card.Aside));
        var known = OnceKnown(ToolInHand with { InHand = [], Silo = AtTheLock })[0];
        Assert.Equal(["30 s", "heard 60 m"], known.Facts);
        Assert.Equal("fast, alarm halfway", known.Aside);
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
            Assert.Contains($"{work.Seconds} s", card.Facts);
            Assert.Contains($"heard {Sensing.ReachCm(work.Sound, 300) / 100} m", card.Facts);
            var ore = Silo.Steps[step].OreLost(way);
            Assert.Equal(ore > 0, card.Aside.EndsWith($"−{ore} ore", StringComparison.Ordinal));

            // The anchor points have no use yet, so nothing is said of them.
            Assert.DoesNotContain("anchor", card.Aside, StringComparison.Ordinal);

            // The longest title leaves no room for the way beside its price.
            Assert.True(ore > 0 || card.Aside.StartsWith(WorkWays.Name(way), StringComparison.Ordinal));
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
        Assert.Equal(["40 s", "heard 450 m"], card.Facts);
        Assert.Equal((string.Empty, "starts over", GuiDo.TakeOver), (card.AsideKey, card.Aside, card.Does));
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
        string[] says = ["your comrade is at it", "stand still", "900 ore inside"];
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
        Assert.Equal(("E", "Lift aboard together", "fast way"), (card.Key, card.Title, card.Aside));
        Assert.Equal(["20 s", "heard 180 m away"], card.Facts);
        Assert.Equal("fast", OnceKnown(new GuiState { Silo = lift })[0].Aside);
        Assert.Contains("You both hold [E].", card.Why, StringComparison.Ordinal);
        Assert.Equal(
            ["20 s", "heard 180 m"],
            OnceKnown(new GuiState { Silo = lift with { Working = true } })[0].Facts);
    }

    [Fact]
    public void AWayThatBreaksTheLockSaysSo()
    {
        var breaks = AtTheLock with { BreaksLock = true };
        var card = OnceKnown(ToolInHand with { Silo = breaks })[0];
        Assert.Equal("alarm, breaks it", card.Aside);

        // The price and the missing tool have no room together on the known card: the tool is among the words of Alt.
        var state = new GuiState { Silo = breaks };
        var noTool = Shown(state)[0];
        Assert.Equal((card.Aside, "fast way, breaks the lock"), (OnceKnown(state)[0].Aside, noTool.Aside));
        Assert.StartsWith("Halfway, you start its alarm countdown. No breaching tool packed.", noTool.Why, StringComparison.Ordinal);
        Assert.True(GuiNow.Of(state, Known(state), false)[0].HasMore);
        Assert.StartsWith("No breaching tool.", Shown(new GuiState { Silo = breaks with { Working = true } })[0].Why, StringComparison.Ordinal);
        Assert.EndsWith("No breaching tool.", Shown(new GuiState { Silo = breaks with { BegunByOther = true } })[0].Why, StringComparison.Ordinal);
    }

    // One who has read that the alarm or the jam comes is still told that it does, wherever there is work to choose the way for.
    [Fact]
    public void WhatCanHappenIsStillSaidToOneWhoKnows()
    {
        static string Aside(int step, WorkWay way, params Carried[] carried) => OnceKnown(new GuiState { Silo = new SiloHere(step, way, Silo.Ore), Carried = carried })[0].Aside;
        foreach (var way in new[] { WorkWay.Safe, WorkWay.Fast })
        {
            Assert.Equal(WorkWays.Name(way) + ", can jam", Aside(0, way, Torch with { Place = GearPlace.Tool }));
            Assert.Equal(WorkWays.Name(way) + ", can jam", Aside(0, way, Torch));
            Assert.Equal(WorkWays.Name(way) + ", alarm halfway", Aside(1, way, Tool with { Place = GearPlace.Tool }));
            Assert.Equal(WorkWays.Name(way) + ", alarm halfway", Aside(1, way, Tool));

            // Without the tool the way is still told from the other, and the tool that is not there stands under Alt.
            Assert.Equal(WorkWays.Name(way) + ", can jam", Aside(0, way));
            Assert.Equal(WorkWays.Name(way) + ", alarm halfway", Aside(1, way));
        }

        Assert.Equal("quiet", Aside(1, WorkWay.Quiet));

        // The repair's last step has the longest name of those that something can happen in.
        Assert.Equal("safe, alarm", OnceKnown(new GuiState { Silo = new SiloHere(2, WorkWay.Safe, 0) { Job = JobKind.Repair } })[0].Aside);
        Assert.Equal("alarm, weaker", OnceKnown(new GuiState { Silo = new SiloHere(2, WorkWay.Fast, 0) { Job = JobKind.Repair } })[0].Aside);

        // Settled, it is not told of.
        foreach (var phase in new[] { DisturbancePhase.Answered, DisturbancePhase.WentOff })
        {
            Assert.Equal("fast", OnceKnown(ToolInHand with { Silo = AtTheLock with { Phase = phase } })[0].Aside);
        }
    }

    // Turning the wheel changes the words beside it, whatever is in the hands, in the bag and in the ground.
    [Fact]
    public void TheWaysAreToldApartByOneWhoKnows()
    {
        bool[] either = [false, true];
        JobKind[] jobs = [JobKind.Breaching, JobKind.Repair];
        Carried[][] all = [[], [Tool], [Torch], [Tool with { Place = GearPlace.Tool }], [Torch with { Place = GearPlace.Tool }]];
        foreach (var (job, step, carried, worn) in from j in jobs from s in Enumerable.Range(0, 3) from c in all from w in either select (j, s, c, w))
        {
            var silo = new SiloHere(step, WorkWay.Safe, job == JobKind.Repair ? 0 : Silo.Ore) { Job = job };
            var asides = WorkWays.Shown.Select(w => OnceKnown(new GuiState { Silo = silo with { Way = w, BreaksLock = worn && w == WorkWay.Fast && job == JobKind.Breaching && step == 1 }, Carried = carried })[0]).ToList();
            Assert.Equal(asides.Count, asides.Select(c => c.Aside).Distinct().Count());
            Assert.All(asides, c => Assert.InRange(c.Words, 1, GuiNow.CardWordsKnownAtMost));
        }
    }

    [Fact]
    public void ASpentSuitSaysHowManyHitsAreLeft()
    {
        static GuiItem Suit(GuiState state, Learned learned) => GuiNow.Of(state, learned, false).Single(i => i.Kind == GuiKind.Self);
        var spent = new GuiState { Suit = new(0, BodyState.Healthy) };
        Assert.Equal("It is spent. Two more hits take you down.", Suit(spent, Learned.Nothing).Why);
        Assert.Equal(["two more hits down you"], Suit(spent, Known(spent)).Facts);
        var last = new GuiState { Suit = new(1, BodyState.Healthy) };
        Assert.Empty(Suit(last, Known(last)).Facts);

        // Asked of the rule itself.
        var hit = new Condition(0, BodyState.Healthy).Hit(20);
        Assert.Equal((BodyState.Damaged, BodyState.Downed), (hit.Body, hit.Hit(20).Body));
    }

    [Fact]
    public void AToolInTheBagIsOfferedBeforeTheWorkThatNeedsIt()
    {
        var other = Shown(new GuiState { Silo = AtTheLock, Carried = [Torch with { Place = GearPlace.Tool }, Tool] })[0];
        Assert.Equal(("E", "Take out the breaching tool"), (other.Key, other.Title));
        Assert.Equal([$"takes {GearPlaces.SwapSeconds} s"], other.Facts);
        Assert.Equal(("Wheel", "fast way"), (other.AsideKey, other.Aside));
        Assert.True(other.HasWays);
        var empty = Shown(new GuiState { Silo = AtTheLock, Carried = [Tool] })[0];
        Assert.Equal($"takes {GearPlaces.HandSeconds} s", empty.Facts[0]);
        var busy = Shown(new GuiState { Silo = AtTheLock with { Working = true }, Carried = [Tool] })[0];
        Assert.Equal("Bypass the lock", busy.Title);
    }

    [Fact]
    public void AToolThatIsNotPackedIsSaidOnTheWork()
    {
        var card = Shown(new GuiState { Silo = AtTheLock })[0];
        Assert.Equal(("E", "Bypass the lock"), (card.Key, card.Title));
        Assert.Equal("fast way, no breaching tool", card.Aside);
    }

    [Fact]
    public void ATakenOutToolCountsDownOnTheCard()
    {
        var card = Shown(new GuiState { Silo = AtTheLock, Carried = [Tool], Coming = new(ThingKind.Tool, 3) })[0];
        Assert.Equal((string.Empty, "Taking out the breaching tool"), (card.Key, card.Title));
        Assert.Equal(["3 s"], card.Facts);
    }

    [Theory]
    [InlineData(DisturbanceKind.LockCountdown, "Alarm in 8 s", "heard 1000 m away", "Stop the countdown")]
    [InlineData(DisturbanceKind.CasingBinds, "Cut lost in 8 s", "", "Free the cut")]
    public void ACountdownTakesTheCardsPlaceWithTheDangerFirstAndNamesTheKey(DisturbanceKind kind, string danger, string reach, string answer)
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
        Assert.EndsWith("It runs while you hold [E]. Let go, and it waits.", item.Why, StringComparison.Ordinal);
        Assert.Equal((GuiKind.Countdown, GuiPlace.BottomMiddle, "1", true), (item.Kind, item.Place, item.Key, item.Now));
        Assert.Equal((danger, reach, answer, GuiDo.None), (item.Title, item.Reach, item.Action, item.KeyDoes));

        // The way ends it too, so it is shown while the wheel can change it.
        Assert.Equal(["fast way"], item.Facts);
        Assert.True(item.HasWays);

        // The line is the time that is left, and so it empties.
        Assert.NotNull(item.Progress);
        Assert.Equal(0.8, item.Progress.Value, 3);
        Assert.Equal(0.2, Shown(state with { Countdown = new(kind, 2) })[0].Progress!.Value, 3);
    }

    // The danger is the headline wherever the tool is, the cause stands under it, and the key is what to press now.
    [Fact]
    public void ACountdownWhoseToolIsNotInHandSaysWhereItIsAndWhatToPress()
    {
        GuiItem Counts(Carried[] carried, Coming? coming = null, int left = 8) => Shown(new GuiState
        {
            Countdown = LockCounts with { SecondsLeft = left }, Carried = carried, Coming = coming, Silo = AtTheLock with { Working = true, SecondsDone = 17 },
        })[0];
        var toolInHand = Tool with { Place = GearPlace.Tool };
        var packed = Counts([Torch with { Place = GearPlace.Tool }, Tool]);
        Assert.Equal(("1", $"Take out the breaching tool, takes {GearPlaces.SwapSeconds} s", GuiDo.TakeOut), (packed.Key, packed.Action, packed.KeyDoes));
        Assert.Equal(["fast way"], packed.Facts);
        var missing = Counts([]);
        Assert.Equal(("Wheel", "Roll down to quiet: it stops", GuiDo.None), (missing.Key, missing.Action, missing.KeyDoes));
        Assert.Equal(["the breaching tool is not packed", "fast way"], missing.Facts);
        var coming = Counts([Tool], new(ThingKind.Tool, 2));
        Assert.Equal((string.Empty, string.Empty, "taking out the breaching tool, 2 s"), (coming.Key, coming.Action, coming.Facts[0]));
        var another = Counts([Torch, Tool], new(ThingKind.Torch, 2));
        Assert.Equal((string.Empty, "taking out the cutting torch, 2 s"), (another.Key, another.Facts[0]));
        var leaving = Counts([Torch, toolInHand], new(ThingKind.Torch, 2));
        Assert.Equal(("1", "Stop the countdown"), (leaving.Key, leaving.Action));

        // No key is named that would come too late: an empty hand takes the tool in the work's own time, but a swap stops it.
        var late = Counts([Tool], left: GearPlaces.HandSeconds + 1);
        Assert.Equal(("Wheel", "no time for the breaching tool"), (late.Key, late.Facts[0]));
        Assert.Equal("Wheel", Counts([Tool], new(ThingKind.Tool, 2), left: 2).Key);
        Assert.Equal("1", Counts([Torch with { Place = GearPlace.Tool }, Tool], left: 2).Key);
        Assert.All([packed, missing, coming, another, leaving, late], i => Assert.Equal((GuiKind.Countdown, i == late ? "Alarm in 4 s" : "Alarm in 8 s"), (i.Kind, i.Title)));
    }

    // The lift is done, 475 are held beside both tools, and 25 are left in the open silo.
    private static readonly GuiState AtTheRest = new()
    {
        Silo = new SiloHere(4, WorkWay.Fast, 25) { Holds = 475, Party = new(0b1111, 0, true) },
        Ore = 475,
        Carried = [Tool, Torch],
    };

    private static readonly Goal Home = new(GoalIs.Deliver, GuiSide.Behind, 1_480);

    // There is room for the ore: the silo is opened before a thing that lies there, and before the way home. Nothing is taken by it.
    [Fact]
    public void TheRestIsOpenedAndNotTaken()
    {
        var room = AtTheRest with { Carried = [Tool], Thing = GearThings.CuttingTorch };
        foreach (var state in new[] { room, room with { Goal = Home }, room with { Thing = null, Comrade = new(2, ThingKind.Tool) } })
        {
            var card = Shown(state)[0];
            Assert.Equal((GuiKind.Card, "E", "Open the silo", GuiDo.OpenBeside, true), (card.Kind, card.Key, card.Title, card.Does, card.Now));
            Assert.Equal(["25 ore"], card.Facts);
            Assert.Null(card.Why);
            Assert.Equal(GuiDo.OpenBeside, GuiNow.EDoes(Shown(state)));
        }
    }

    [Fact]
    public void WhereAPartFitsTheCardIsTheSame()
    {
        var card = Shown(AtTheRest with { Ore = 465 })[0];
        Assert.Equal(("Open the silo", null, GuiDo.OpenBeside), (card.Title, card.Why, card.Does));
        Assert.Equal(["25 ore"], card.Facts);
    }

    [Fact]
    public void ItOpensAlsoWhenNothingFits()
    {
        var heavy = Shown(AtTheRest)[0];
        Assert.Equal(("E", "Open the silo", null, GuiDo.OpenBeside), (heavy.Key, heavy.Title, heavy.Why, heavy.Does));
        Assert.Equal(["25 ore", "too heavy"], heavy.Facts);
        Assert.Equal(["25 ore", "too heavy"], OnceKnown(AtTheRest)[0].Facts);

        var full = AtTheRest with { Ore = 450, Carried = [.. Enumerable.Repeat(new Carried(Small, GearPlace.None), 7)] };
        Assert.Equal(["25 ore", "no free slot"], Shown(full)[0].Facts);
        Assert.Equal(GuiDo.OpenBeside, Shown(full)[0].Does);
        var ore = Shown(AtTheRest with { Ore = 750, Carried = [Tool with { Place = GearPlace.Tool }] })[0];
        Assert.Equal(["25 ore", "too heavy"], ore.Facts);
        Assert.Null(ore.Why);

        // Also where the lock is mended: that it is so has been said, and this can still be done.
        var mended = AtTheRest with { Silo = new SiloHere(3, WorkWay.Fast, 25) { Job = JobKind.Repair, Lock = LockRepair.Mended(0), Party = new(0b111, 0, true), Holds = 475 } };
        Assert.Equal(("Open the silo", GuiDo.OpenBeside), (Shown(mended)[0].Title, Shown(mended)[0].Does));
        Assert.Equal("The lock is mended", Shown(mended with { Silo = mended.Silo! with { Ore = 0 } })[0].Title);
    }

    // The way home hides that some is left; it stands under Alt.
    [Fact]
    public void WithNoRoomForMoreTheWayHomeComesFirstAndAltSaysWhatIsLeft()
    {
        foreach (var silo in new[] { AtTheRest.Silo!, new SiloHere(0, WorkWay.Fast, 25) { Job = JobKind.Repair, Lock = new(0, 100), Party = new(0, 0, true), Holds = 475 } })
        {
            var state = AtTheRest with { Silo = silo, Goal = Home };
            var (some, none) = (state, state with { Silo = silo with { Ore = 0 } });
            Assert.StartsWith("Deliver your ore", Shown(some)[0].Title, StringComparison.Ordinal);
            Assert.Equal(Says(Shown(none)), Says(Shown(some)));
            Assert.Equal(Says(OnceKnown(none)), Says(OnceKnown(some)));
            Assert.Equal(["behind you, 1480 m", "25 ore inside"], Shown(some, more: true)[0].Facts);
            Assert.Equal(["behind you, 1480 m"], Shown(none, more: true)[0].Facts);
        }
    }

    // What is left can be had now, and the lock can wait; with no room for it there is only the lock.
    [Fact]
    public void WhatIsLeftComesBeforeTheLockThatCanBeMended()
    {
        var mend = AtTheRest with { Silo = new SiloHere(0, WorkWay.Fast, 25) { Job = JobKind.Repair, Lock = new(0, 100), Party = new(0, 0, true), Holds = 475 } };
        var room = mend with { Carried = [Tool] };
        Assert.Equal(("Open the silo", GuiDo.OpenBeside), (Shown(room)[0].Title, Shown(room)[0].Does));

        // And nothing beside it lists the lock's steps as if they were next.
        Assert.DoesNotContain(Shown(room), i => i.Kind == GuiKind.Steps);
        Assert.Equal(Says(Shown(mend with { Silo = mend.Silo! with { Ore = 0 } })), Says(Shown(mend)));
        Assert.Equal(GuiDo.Work, Shown(mend)[0].Does);

        // The server carries a hold on from the lift into the repair: it ends here, so that it does not mend unasked. A run that
        // goes by itself holds no key, and is let be.
        var carried = room with { E = EHeld.Works, Silo = room.Silo! with { Working = true } };
        Assert.Equal(("Open the silo", GuiDo.OpenBeside), (Shown(carried)[0].Title, Shown(carried)[0].Does));
        Assert.StartsWith("Open the cover", Shown(carried with { E = EHeld.No })[0].Title, StringComparison.Ordinal);
        Assert.StartsWith("Open the cover", Shown(carried with { Silo = carried.Silo! with { ByItself = true } })[0].Title, StringComparison.Ordinal);
    }

    // Nothing left, a server that does not say what one holds, or a silo that is still shut: every line is as it was.
    [Fact]
    public void WithNothingLeftEverythingIsAsItWas()
    {
        var room = AtTheRest with { Carried = [Tool], Thing = GearThings.CuttingTorch };
        Assert.Equal("Pick up the cutting torch", Shown(room with { Silo = room.Silo! with { Ore = 0 } })[0].Title);
        Assert.Equal("Pick up the cutting torch", Shown(room with { Silo = room.Silo! with { Holds = null } })[0].Title);
        Assert.Equal(["you hold 475 ore"], Shown(AtTheRest with { Silo = AtTheRest.Silo! with { Ore = 0 } })[0].Facts);
        Assert.Equal(["25 ore inside"], Shown(AtTheRest with { Silo = AtTheRest.Silo! with { Holds = null } })[0].Facts);
        Assert.NotEqual(GuiDo.OpenBeside, Shown(room with { Silo = new SiloHere(3, WorkWay.Fast, 900) { Holds = 0 } })[0].Does);
    }

    // The silo is seen from farther away than it is reached.
    [Fact]
    public void FromTooFarAwayWhatIsLeftIsToldAndNotOffered()
    {
        var card = Shown(AtTheRest with { Carried = [Tool], Silo = AtTheRest.Silo! with { Pause = JobPause.OutOfReach } })[0];
        Assert.Equal((string.Empty, "The silo is open", GuiDo.None, "You cannot reach it from here."), (card.Key, card.Title, card.Does, card.Why));
        Assert.Equal(["25 ore inside", "step closer"], card.Facts);
    }

    [Fact]
    public void TheWordAtTheLiftSaysWhatWasTakenWhatIsLeftAndWhy()
    {
        var word = AtTheRest with { Silo = null, Word = new(WordKind.OreTaken, 475) { Left = 25 } };
        Assert.Equal(("You took 475 ore", "Make room and take it, or come back."), (Shown(word)[0].Title, Shown(word)[0].Why));
        Assert.Equal(["25 are left: too heavy"], Shown(word)[0].Facts);
        Assert.Equal(["25 are left: too heavy"], OnceKnown(word)[0].Facts);
        Assert.Equal(["25 are left: no slot"], Shown(word with { Ore = 450, Carried = [.. Enumerable.Repeat(new Carried(Small, GearPlace.None), 7)] })[0].Facts);
        Assert.Null(Shown(word with { Ore = 750, Carried = [] })[0].Why);

        var room = Shown(word with { Ore = 500, Carried = [Tool], Word = new(WordKind.OreTaken, 500) { Left = 25 } })[0];
        Assert.Equal(("You took 500 ore", null), (room.Title, room.Why));
        Assert.Equal(["25 are left"], room.Facts);
        Assert.Equal(["1 is left"], Shown(word with { Ore = 0, Word = new(WordKind.OreTaken, 500) { Left = 1 } })[0].Facts);

        var all = Shown(word with { Word = new(WordKind.OreTaken, 500) })[0];
        Assert.Equal(("You hold 500 ore", "Those who lift share the ore."), (all.Title, all.Why));
        Assert.Empty(all.Facts);
    }

    private static IEnumerable<string> Says(IEnumerable<GuiItem> items) => items.Select(i => string.Join('|', (string?[])[i.Key, i.Title, .. i.Facts, i.Aside, i.Why, i.Does.ToString()]));

    // Two facts under a title, and no more: four were too many to read.
    [Fact]
    public void NoItemHasMoreThanTwoFacts()
    {
        foreach (var scene in GuiStates.All.Concat(GuiStates.InTheMatch))
        {
            foreach (var more in new[] { false, true })
            {
                Assert.All(GuiNow.Of(scene.State, Learned.Nothing, more).Where(i => i.Kind != GuiKind.Dots), i => Assert.True(i.Facts.Count <= 2, $"{scene.Name}: {i.Title}"));
            }
        }
    }

    [Fact]
    public void NeverMoreThanThreeThingsAndTheLeastImportantWaits()
    {
        var all = Shown(Everything);
        Assert.Equal([GuiKind.Countdown, GuiKind.Target, GuiKind.Notice, GuiKind.Dots], all.Select(i => i.Kind));
        Assert.Equal(
            [GuiKind.Card, GuiKind.Target, GuiKind.Notice, GuiKind.Dots],
            Shown(Everything with { Countdown = null }).Select(i => i.Kind));
        Assert.Equal(
            [GuiKind.Card, GuiKind.Target, GuiKind.Ability],
            Shown(Everything with { Countdown = null, Notice = null }).Select(i => i.Kind));
    }

    // The limit of three is the quiet screen's; Alt has its own, in the share of the screen, and the bench measures it.
    [Fact]
    public void AltUnfoldsTheRowWhateverElseIsShown()
    {
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Target, GuiKind.Notice, GuiKind.Ability],
            Shown(Everything, more: true).Select(i => i.Kind).Distinct());
        Assert.Equal(
            [GuiKind.Countdown, GuiKind.Bag, GuiKind.Notice, GuiKind.Ability, GuiKind.Marked],
            Shown(Everything with { BagOpen = true }, more: true).Select(i => i.Kind).Distinct());
    }

    // Every mix of what can be true, first times, known and with Alt.
    [Fact]
    public void WhateverIsTrueAtOnceTheScreenKeepsItsRules()
    {
        Carried[] full = [Torch, new(GearThings.TestSuit, GearPlace.None)];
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
                ChosenSlot = 0,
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
        // Whoever is marked has the corners beside it, and neither words nor the percentage.
        Assert.Equal([GuiKind.Bag, GuiKind.Notice, GuiKind.Marked], Shown(Everything with { BagOpen = true, Countdown = null }).Select(i => i.Kind).Distinct());
        Assert.Equal([GuiKind.Countdown, GuiKind.Bag, GuiKind.Notice, GuiKind.Marked], Shown(Everything with { BagOpen = true }).Select(i => i.Kind).Distinct());
        Assert.Equal([GuiKind.Bag, GuiKind.Notice], Shown(Everything with { BagOpen = true, Countdown = null, Target = null }).Select(i => i.Kind).Distinct());
    }

    // A countdown names 1 or the wheel and never E, so that E means one thing: the bag's.
    [Fact]
    public void WhileSomethingCountsEIsStillTheBags()
    {
        var state = new GuiState { BagOpen = true, Countdown = LockCounts, Carried = [Tool, Torch], ChosenSlot = 1 };
        Assert.Equal(["1", "B", "", "", "E"], Shown(state).Select(i => i.Key));
        Assert.Equal(GuiDo.PutOn, GuiNow.EDoes(Shown(state)));
        var inHand = Shown(state with { Carried = [Tool with { Place = GearPlace.Tool }, Torch], ChosenSlot = 0 });
        Assert.Equal(["1", "B", "", "E"], inHand.Select(i => i.Key));
    }

    // Beside both tools 475 fit: the heading with its line, a square for each slot that is filled, and the chosen one's own line.
    [Fact]
    public void TheOpenBagSaysWhatLiesWhereAndWhatItWeighsWithoutTheChosen()
    {
        var bag = Shown(BesideBothTools);
        Assert.Equal((GuiKind.Bag, GuiPlace.Bag, "B", "Backpack"), (bag[0].Kind, bag[0].Place, bag[0].Key, bag[0].Title));
        Assert.Equal(["30.0 of 30 kg, 12 of 16 slots"], bag[0].Facts);
        Assert.Equal("Mouse: point, or drag to move. You can only use what you carry.", bag[0].Why);
        Assert.Equal((1f, 0.8f), (bag[0].Progress!.Value, MathF.Round(bag[0].Rest!.Value, 3)));

        var squares = bag.Skip(1).SkipLast(1).ToList();
        Assert.Equal(Enumerable.Range(0, 12).Select(i => (int?)i), squares.Select(s => s.Slot));
        Assert.Equal(["Breaching tool", "Cutting torch", .. Enumerable.Repeat("Ore", 10)], squares.Select(s => s.Title));
        Assert.Equal(["", "", .. Enumerable.Repeat("50", 9), "25"], squares.Select(s => string.Join(' ', s.Facts)));
        Assert.All(squares, s => Assert.Equal((string.Empty, GuiDo.None, (float?)null), (s.Key, s.Does, s.Progress)));

        Assert.Equal((GuiKind.Bag, "E", "Cutting torch", GuiDo.PutOn, (int?)null), (bag[^1].Kind, bag[^1].Key, bag[^1].Title, bag[^1].Does, bag[^1].Slot));
        Assert.Equal([$"take in hand, {GearPlaces.HandSeconds} s", "without this 24.0 kg"], bag[^1].Facts);
    }

    // The square has the corners round it, and no key and no more words: those are the line's.
    [Fact]
    public void OneSquareIsTheChosenOne()
    {
        Assert.Equal([1], Shown(BesideBothTools).Where(i => i.Chosen).Select(i => i.Slot!.Value));
        Assert.Equal([11], Shown(BesideBothTools with { ChosenSlot = 11 }).Where(i => i.Chosen).Select(i => i.Slot!.Value));
        Assert.DoesNotContain(Shown(BesideBothTools with { ChosenSlot = null }), i => i.Chosen);
        Assert.DoesNotContain(Shown(BesideBothTools with { ChosenSlot = 13 }), i => i.Chosen);
    }

    // It goes nowhere in the bag alone, so nothing is said of the bag without it; the line has all the ore there is, which the squares have not.
    [Fact]
    public void ChosenOreHasItsWeightAndNoKey()
    {
        var bag = Shown(BesideBothTools with { ChosenSlot = 11 });
        Assert.Equal((string.Empty, "475 ore", GuiDo.None), (bag[^1].Key, bag[^1].Title, bag[^1].Does));
        Assert.Equal(["19.0 kg"], bag[^1].Facts);
        Assert.Null(bag[0].Rest);
        Assert.Equal(1f, bag[0].Progress);
    }

    // It is the first one's charge that is told, and the weight without that one.
    [Fact]
    public void APileOfPacksHasItsNumberAndTheLineIsOfTheFirst()
    {
        var bag = Shown(new GuiState { BagOpen = true, Carried = [new(CellThings.Pack, GearPlace.None, 250), .. Enumerable.Repeat(new Carried(CellThings.Pack, GearPlace.None, 500), 5)], ChosenSlot = 0 });
        Assert.Equal([("Cell pack", "5"), ("Cell pack", "")], bag.Skip(1).SkipLast(1).Select(s => (s.Title, string.Join(' ', s.Facts))));
        Assert.Equal(["0.25 of 1 kWh", "without this 5.0 kg"], bag[^1].Facts);
        Assert.Equal((string.Empty, 2 + 4 + 4), (bag[^1].Key, bag[^1].Words));
    }

    // Where they were put, by hand, and not in the order that the server tells them in.
    [Fact]
    public void ThingsStandInTheSlotsTheyWerePutIn()
    {
        var bag = Shown(BesideBothTools with { Ore = 0, Slots = [new(3, GearThings.CuttingTorch, 1, 0), new(15, GearThings.TestTool, 1, 0)], ChosenSlot = 15 });
        Assert.Equal([(3, "Cutting torch"), (15, "Breaching tool")], bag.Skip(1).SkipLast(1).Select(s => (s.Slot!.Value, s.Title)));
        Assert.Equal("Breaching tool", bag[^1].Title);
        Assert.Equal((0.367, 0.2), (Math.Round(bag[0].Progress!.Value, 3), Math.Round(bag[0].Rest!.Value, 3)));
    }

    // From before the tools were heavier: the line is full, and what lies past the last slot is there too.
    [Fact]
    public void AnOverfullBagShowsAllAndItsLineEndsAtTheEnd()
    {
        var bag = Shown(new GuiState { BagOpen = true, Carried = [Torch, Tool, .. Enumerable.Repeat(new Carried(GearThings.TestSuit, GearPlace.None), 15)], ChosenSlot = 16 });
        Assert.Equal(17, bag.Count(i => i.Slot is not null));
        Assert.Equal((1f, 1f), (bag[0].Progress, bag[0].Rest));
        Assert.Equal(("E", "Test suit"), (bag[^1].Key, bag[^1].Title));
    }

    [Fact]
    public void WithNothingChosenThereIsNoLine()
    {
        var bag = Shown(BesideBothTools with { ChosenSlot = null });
        Assert.All(bag.Skip(1), i => Assert.NotNull(i.Slot));
        Assert.Null(bag[0].Rest);
        Assert.Equal(GuiDo.None, GuiNow.EDoes(bag));
    }

    [Fact]
    public void TheChosenThingSaysWhatEDoesWithIt()
    {
        string Fact(CrateRecipe recipe) => Shown(new GuiState { BagOpen = true, Carried = [new(recipe, GearPlace.None)], ChosenSlot = 0 })[^1].Facts[0];
        Assert.Equal($"take in hand, {GearPlaces.HandSeconds} s", Fact(GearThings.CuttingTorch));
        Assert.Equal($"put on, {GearPlaces.WornSeconds} s", Fact(GearThings.TestSuit));
        Assert.StartsWith("without this", Fact(CrateRecipe.First), StringComparison.Ordinal);
        var hand = Shown(new GuiState { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, Torch], ChosenSlot = 0 });
        Assert.Equal($"take in hand, {GearPlaces.SwapSeconds} s", hand[^1].Facts[0]);
    }

    // What is in the hand comes into the bag then: the weight without the chosen one alone would never be there.
    [Fact]
    public void WhenESwapsTheLineSaysWhatTheBagWeighsAfterIt()
    {
        var torchOut = Shown(new GuiState { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, Torch], Ore = 450, ChosenSlot = 0 });
        Assert.Equal([$"take in hand, {GearPlaces.SwapSeconds} s", "after the swap 23.0 kg"], torchOut[^1].Facts);
        Assert.Equal((0.8, 0.767), (Math.Round(torchOut[0].Progress!.Value, 3), Math.Round(torchOut[0].Rest!.Value, 3)));
        Assert.Equal(12, torchOut[^1].Words);

        // The heavier one comes in, so the line goes on past where it stands.
        var toolOut = Shown(new GuiState { BagOpen = true, Carried = [Tool, Torch with { Place = GearPlace.Tool }], ChosenSlot = 0 });
        Assert.Equal("after the swap 6.0 kg", toolOut[^1].Facts[^1]);
        Assert.True(toolOut[0].Rest > toolOut[0].Progress);

        // The same while it is under way, and when nothing is swapped the old words.
        var underWay = Shown(new GuiState { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, Torch], Coming = new(ThingKind.Torch, 2) { Swaps = true }, ChosenSlot = 0 });
        Assert.Equal((string.Empty, "done in 2 s", "after the swap 5.0 kg"), (underWay[^1].Key, underWay[^1].Facts[0], underWay[^1].Facts[1]));
        var tooFull = Shown(new GuiState { BagOpen = true, Carried = [Torch with { Place = GearPlace.Tool }, Tool], Ore = 625, ChosenSlot = 0 });
        Assert.Equal(["cannot swap tools", "without this 25.0 kg"], tooFull[^1].Facts);
        var pack = Shown(new GuiState { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, new(CellThings.Pack, GearPlace.None)], ChosenSlot = 0 });
        Assert.Equal("without this 0.0 kg", pack[^1].Facts[^1]);
    }

    [Fact]
    public void AnEmptyBagSaysSo()
    {
        var bag = Assert.Single(Shown(new GuiState { BagOpen = true, ChosenSlot = 0 }));
        Assert.Equal(["empty"], bag.Facts);
        Assert.Equal((null, null), (bag.Progress, bag.Rest));
    }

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
    [InlineData(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right, "The valley buoy hears you", "on your right")]
    [InlineData(NoticedBy.Buoy, 2, Channels.Vibration, GuiSide.Left, "The ridge buoy feels you", "on your left")]
    [InlineData(NoticedBy.Player, 2, Channels.Light, GuiSide.Ahead, "Player 2 sees you", "ahead of you")]
    [InlineData(NoticedBy.Player, 2, Channels.Sound, GuiSide.Behind, "Player 2 hears you", "behind you")]
    public void ANoticeStandsInOnePlaceAndSaysTheSideItComesFrom(NoticedBy who, byte id, Channels by, GuiSide side, string line, string where)
    {
        var notice = Assert.Single(Shown(new GuiState { Notice = new(who, id, by, side) }));
        Assert.Equal((GuiKind.Notice, GuiPlace.Danger, line, (GuiSide?)side), (notice.Kind, notice.Place, notice.Title, notice.Side));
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
    public void APlaceThatNothingFillsIsNotShown() =>
        Assert.Equal(["1"], Shown(ToolInHand, more: true).Where(i => i.Kind == GuiKind.Ability).Select(i => i.Key));

    [Fact]
    public void OneKeyAtMostIsToBePressedNow()
    {
        string Now(GuiState state) => string.Join(' ', Shown(state).Where(i => i.Now).Select(i => $"{i.Kind} {i.Key}"));
        var carbine = new GuiState { InHand = GuiWords.Carbine(0, 0) };
        var bag = new GuiState { BagOpen = true, Carried = [Tool with { Place = GearPlace.Tool }, Torch], ChosenSlot = 0 };
        Assert.Equal("Countdown 1", Now(Everything));
        Assert.Equal("Card E", Now(Everything with { Countdown = null }));
        Assert.Equal("Bag E", Now(bag));
        Assert.Equal("Countdown 1", Now(bag with { Countdown = LockCounts }));
        Assert.Equal("Bag E", Now(bag with { Countdown = LockCounts, Carried = [Torch] }));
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
        Assert.Equal([true, false], Shown(state, more: true).Where(i => i.Kind == GuiKind.Ability).Select(i => i.Ready));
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
        Assert.Equal(["1", "2"], open.Select(i => i.Key));
        Assert.Equal(["ready"], open[0].Facts);
        Assert.All(open, i => Assert.False(string.IsNullOrEmpty(i.Why)));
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
            Keeps($"full bag, thing {kind}", new GuiState { Thing = RecipeOf(kind), Carried = [.. Enumerable.Repeat(new Carried(CrateRecipe.First, GearPlace.None), 5)] });
            Keeps($"no slot left, thing {kind}", new GuiState { Thing = RecipeOf(kind), Carried = [.. Enumerable.Repeat(new Carried(Small, GearPlace.None), 16)] });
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

    private static readonly Pointed AThing = new(PointedKind.Thing, 4);
    private static readonly Pointed TheSilo = new(PointedKind.Silo);

    private static GuiItem CardOf(GuiState state) => Assert.Single(Shown(state), i => i.Kind == GuiKind.Card);

    [Fact]
    public void AMarkedThingComesBeforeTheSilo()
    {
        // Work that has begun has the key else, and what lies in a backpack.
        var state = new GuiState { Silo = AtTheLock with { SecondsDone = 9 }, Thing = CellThings.Pack, Backpack = new(Backpacks.IdOf(2, 1), 450, 0) { Fits = true }, Comrade = new(2, ThingKind.Cassette) };
        Assert.Equal(GuiDo.Empty, CardOf(state).Does);
        Assert.Equal(GuiDo.Work, CardOf(state with { Backpack = null, Comrade = null }).Does);
        Assert.Equal(GuiDo.PickUp, CardOf(state with { Marked = AThing, MarkedIsInReach = true }).Does);

        // What cannot be carried is not offered for the mark's sake either: then it is as without it.
        var full = state with { Ore = Backpack.RoomForOre([], 0), Backpack = null };
        Assert.Equal(Says(Shown(full)), Says(Shown(full with { Marked = AThing, MarkedIsInReach = true }).Where(i => i.Kind != GuiKind.Marked)));
    }

    [Fact]
    public void AMarkedSiloComesBeforeAThing()
    {
        var state = new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore), Thing = CellThings.Pack, Comrade = new(2, ThingKind.Cassette) };
        Assert.Equal(GuiDo.PickUp, CardOf(state).Does);
        Assert.Equal(GuiDo.Work, CardOf(state with { Marked = TheSilo, MarkedIsInReach = true }).Does);
        var lies = new BackpackHere(Backpacks.IdOf(2, 1), 450, 0) { Fits = true };
        Assert.Equal(GuiDo.Work, CardOf(state with { Backpack = lies, Marked = TheSilo, MarkedIsInReach = true }).Does);
        Assert.Equal(Says(Shown(state with { Thing = null, Comrade = null })), Says(Shown(state with { Marked = TheSilo, MarkedIsInReach = true }).Where(i => i.Kind != GuiKind.Marked)));

        // Where a comrade is at the step there is nothing to do there but to give what they want, and with the job done nothing at all.
        var theirs = new GuiState { Silo = AtTheLock with { Party = new(1, 0b010, true), Pause = JobPause.OtherHand }, Comrade = new(2, ThingKind.Tool), Marked = TheSilo, MarkedIsInReach = true };
        Assert.Equal(GuiDo.Give, CardOf(theirs).Does);
        Assert.Equal(GuiDo.PickUp, CardOf(state with { Silo = new(Silo.Steps.Count, WorkWay.Fast, 0), Marked = TheSilo, MarkedIsInReach = true }).Does);
    }

    [Fact]
    public void AThingOutOfReachHasItsCornersAndNotE()
    {
        foreach (var what in new[] { AThing, TheSilo, new(PointedKind.Place, 1), new(PointedKind.Buoy, 1) })
        {
            var alone = Assert.Single(Shown(new GuiState { Marked = what }));
            Assert.Equal((GuiKind.Marked, GuiPlace.AtTarget, what, "", "", null, null, 0), (alone.Kind, alone.Place, alone.Marks, alone.Key, alone.Title, alone.Why, alone.Progress, alone.Words));
            Assert.Equal(GuiDo.None, alone.Does);

            var state = new GuiState { Silo = AtTheLock, Thing = CellThings.Pack };
            Assert.Equal(Says(Shown(state)), Says(Shown(state with { Marked = what }).Where(i => i.Kind != GuiKind.Marked)));
        }
    }

    [Fact]
    public void WhoIsMarkedWithTheBagOpenHasCorners()
    {
        var state = BesideBothTools with { Target = new(2, 72) };
        var item = Assert.Single(Shown(state), i => i.Kind is GuiKind.Marked or GuiKind.Target);
        Assert.Equal((GuiKind.Marked, PointedKind.Player, null, 0), (item.Kind, item.Marks.Kind, item.Progress, item.Words));
        Assert.Empty(item.Facts);

        // With it shut there is the target with its percentage, and one pair of corners is enough. The thing has its own beside it, in both.
        Assert.DoesNotContain(Shown(state with { BagOpen = false }), i => i.Kind == GuiKind.Marked);
        Assert.Equal([PointedKind.Player, PointedKind.Thing], Shown(state with { Marked = AThing }).Where(i => i.Kind == GuiKind.Marked).Select(i => i.Marks.Kind));
        Assert.Equal([PointedKind.Thing], Shown(state with { BagOpen = false, Marked = AThing }).Where(i => i.Kind == GuiKind.Marked).Select(i => i.Marks.Kind));
        Assert.DoesNotContain(Shown(BesideBothTools), i => i.Kind == GuiKind.Marked);
    }

    // Three things already, with Alt and without: the corners are there all the same, take the place of none, and are no fourth.
    [Fact]
    public void TheCornersAreNotCountedAmongTheThree()
    {
        foreach (var state in new[] { Everything, BesideBothTools with { Notice = BuoyHears, Target = new(2, 72), Word = new(WordKind.Hit, 26) } })
        {
            foreach (var more in new[] { false, true })
            {
                var (without, with) = (Shown(state with { Target = null }, more), Shown(state with { Target = null, Marked = AThing }, more));
                Assert.Equal(Says(without), Says(with.Where(i => i.Kind != GuiKind.Marked)));
                Assert.Equal(GuiNow.Things(without), GuiNow.Things(with));
                Assert.Single(with, i => i.Kind == GuiKind.Marked);
            }
        }

        Assert.Equal(0, GuiNow.Things(Shown(new GuiState { Marked = AThing })));
    }

    // Nor does it take the key from what is on its way to the hand, from a countdown, or from one who lies there.
    [Fact]
    public void AMarkBreaksOffNoWork()
    {
        var state = new GuiState { Silo = AtTheLock, Thing = CellThings.Pack, Backpack = new(Backpacks.IdOf(2, 1), 450, 0) { Fits = true }, Carried = [Tool, Torch with { Place = GearPlace.Tool }] };
        foreach (var busy in new[]
        {
            state with { Silo = AtTheLock with { Working = true, SecondsDone = 9 }, E = EHeld.Works },
            state with { Silo = AtTheLock with { Working = true, SecondsDone = 9, ByItself = true } },
            state with { Coming = new(ThingKind.Tool, 3) { Swaps = true } },
            state with { Coming = new(ThingKind.Tool, 3) },
            state with { Silo = AtTheLock with { Working = true, SecondsDone = 17 }, Countdown = LockCounts },
            state with { Distress = new(40), Word = new(WordKind.Down) },
            state with { Trial = new(20, TrialHit.Unknown, 0), Word = new(WordKind.Down) },
        })
        {
            foreach (var what in new[] { AThing, TheSilo, new(PointedKind.Thing, Backpacks.IdOf(2, 1)) })
            {
                Assert.Equal(Says(Shown(busy)), Says(Shown(busy with { Marked = what, MarkedIsInReach = true }).Where(i => i.Kind != GuiKind.Marked)));
            }
        }
    }

    // A mark that is out of reach, a place or a buoy changes no card in any of the moments; what they say with no mark at all is in shown.txt, word for word.
    [Fact]
    public void WithNoMarkEveryCardIsWhatItWas()
    {
        foreach (var (name, state) in GuiTableTests.Cases())
        {
            var said = Says(GuiNow.Of(state with { Marked = default, MarkedIsInReach = false }, Learned.Nothing, false).Where(i => i.Kind != GuiKind.Marked)).ToList();
            foreach (var (what, near) in new[] { (AThing, false), (TheSilo, false), (new(PointedKind.Place, 1), true), (new(PointedKind.Buoy, 1), false) })
            {
                var with = Says(GuiNow.Of(state with { Marked = what, MarkedIsInReach = near }, Learned.Nothing, false).Where(i => i.Kind != GuiKind.Marked)).ToList();
                Assert.True(said.SequenceEqual(with), $"{name}, {what}: {string.Join(" / ", with)}");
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

    private static Learned Known(GuiState state) => GuiNow.LearnedOf(state);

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
            new GuiState { Carried = [other, new(recipe, GearPlace.None), new(GearThings.TestSuit, GearPlace.None)], Ore = Backpack.RoomForOre([Packed.Of(recipe), Packed.Of(GearThings.TestSuit)], 0) },
        ];
    }

    // 96 g: it takes a slot and hardly weighs.
    private static readonly CrateRecipe Small = new(100, 100, 100, 6, 300, 1);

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

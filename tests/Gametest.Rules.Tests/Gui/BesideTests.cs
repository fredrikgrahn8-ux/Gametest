using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What the open silo says beside the bag, when its card is there, and what the key E does with it.
public class BesideTests
{
    private const int InBox = Spots.BoxFirst - 1;
    private static readonly Carried Tool = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried ToolInHand = Tool with { Place = GearPlace.Tool };
    private static readonly Carried Torch = new(GearThings.CuttingTorch, GearPlace.None);
    private static readonly Carried Pack = new(CellThings.Pack, GearPlace.None, 500);
    private static readonly Goal Home = new(GoalIs.Deliver, GuiSide.Behind, 1_480);

    // The lift is done. One hand holds the ore of it, and somebody has left a thing.
    private static readonly SiloHere Lifted = new(4, WorkWay.Fast, 0) { Holds = 475, Inside = 1, Party = new(0b1111, 0, true) };
    private static readonly GuiState Bag = new() { BagOpen = true, Silo = Lifted, Carried = [Tool, Torch], ChosenSlot = 0 };

    private static readonly ClientSees Sees = new()
    {
        WorldAtMs = null,
        E = EHeld.No,
        NowMs = 10_000,
        HasSilo = true,
        XCm = Silo.XCm - 200,
        ZCm = Silo.ZCm,
        Job = new(4, 0, false, 0, Ore: 25, Carried: 0, Inside: 2),
        BagOpen = true,
        Carried = [new(7, GearThings.TestTool, GearPlace.None)],
        Beside = BagDropTests.Told(25, (21, GearThings.CuttingTorch, 0), (22, CellThings.Cassette, 7_000)),
        BesideAtMs = 10_000,
    };

    [Theory]
    [InlineData(0, 1, "1 thing")]
    [InlineData(0, 3, "3 things")]
    [InlineData(25, 1, "25 ore, 1 thing")]
    [InlineData(25, 0, "25 ore")]
    public void ThingsAloneAreSaidToo(int ore, int inside, string says)
    {
        var card = Shown(new() { Silo = Lifted with { Ore = ore, Inside = inside } })[0];
        Assert.Equal(("E", "Open the silo", GuiDo.OpenBeside), (card.Key, card.Title, card.Does));
        Assert.Equal([says], card.Facts);

        // As the server tells of it.
        var told = Shown(GuiMatch.StateOf(Sees with { BagOpen = false, Beside = null, Job = Sees.Job! with { Ore = ore, Inside = (byte)inside } }))[0];
        Assert.Equal([says], told.Facts);
    }

    // The card at an open silo within reach.
    [Theory]
    [InlineData(1000, 0, "E", "Open the silo", "1000 ore")]
    [InlineData(0, 0, "", GuiWords.SiloOpen, "it is empty")]
    [InlineData(0, 500, "", GuiWords.SiloOpen, "it is empty|you hold 500 ore")]
    [InlineData(250, 750, "E", "Open the silo", "250 ore|too heavy")]
    public void AnOpenSiloSaysWhatIsInIt(int inside, int holds, string key, string title, string says)
    {
        var card = Shown(new() { Silo = Lifted with { Ore = inside, Holds = holds, Inside = 0 }, Ore = holds })[0];
        Assert.Equal((key, title), (card.Key, card.Title));
        Assert.Equal(says.Split('|'), card.Facts);
    }

    // Two of one's own go along, and of what lies there the third is one's own too: its line says that, as the heading does, and neither E nor a click
    // sends it. A thing of somebody else's goes, and so does one's own when one of the two has been put down.
    [Fact]
    public void WhereTwoOfOnesOwnGoAlongTheLineOfAThirdSaysSo()
    {
        const int Me = 1;
        var mine = Locker.StockOf(Me);
        ThingCarried[] two = [.. mine.Take(2).Select(t => new ThingCarried(t.Id, t.Recipe, GearPlace.None))];
        var third = mine[2];
        var sees = Sees with { PlayerId = Me, Carried = two, Beside = BagDropTests.Told(0, (third.Id, third.Recipe, 0)), ChosenSlot = InBox };
        var (line, does) = Of(sees);
        Assert.Equal(("only two things go with you", GuiDo.None), (line, does));
        Assert.Equal(StackDo.Nothing, StackPress.Of(sees, InBox, StackKeys.Shift));
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(sees, InBox, 5).Does);

        Assert.Equal(("to the bag", GuiDo.Cross), Of(sees with { Carried = two[..1] }));
        Assert.Equal(("to the bag", GuiDo.Cross), Of(sees with { PlayerId = 2 }));

        static (string, GuiDo) Of(ClientSees sees)
        {
            var line = Assert.Single(Shown(GuiMatch.StateOf(sees)), i => i is { Kind: GuiKind.Bag, Slot: null, IsBeside: false, Key: not "B" });
            return (line.Facts[0], line.Does);
        }
    }

    // Only ore that there is room for comes before these: one would never get to them otherwise, since what is left can stay for long.
    [Fact]
    public void AThingLeftThereDoesNotHideTheRepairThePickUpOrTheWayHome()
    {
        var mend = new SiloHere(0, WorkWay.Fast, 0) { Job = JobKind.Repair, Lock = new(0, 100), Party = new(0, 0, true), Holds = 475, Inside = 1 };
        var full = new GuiState { Ore = 625, Carried = [Tool] };
        foreach (var (ore, bag) in new[] { (0, new GuiState()), (25, full) })
        {
            Assert.Equal(GuiDo.Work, GuiNow.EDoes(Shown(bag with { Silo = mend with { Ore = ore } })));
            var silo = Lifted with { Ore = ore };
            Assert.StartsWith("Deliver your ore", Shown(bag with { Silo = silo, Goal = Home })[0].Title, StringComparison.Ordinal);
            Assert.Equal(GuiDo.Give, GuiNow.EDoes(Shown(bag with { Silo = silo, Comrade = new(2, ThingKind.Tool) })));
            Assert.Equal(GuiDo.PickUp, GuiNow.EDoes(Shown(new GuiState { Silo = Lifted, Thing = CellThings.Pack })));

            // With nothing of that to do it is opened.
            Assert.Equal(GuiDo.OpenBeside, GuiNow.EDoes(Shown(bag with { Silo = silo })));
        }
    }

    [Fact]
    public void AnEmptySiloDoesNotHideTheWayHome()
    {
        var empty = Lifted with { Inside = 0 };
        Assert.StartsWith("Deliver your ore", Shown(new() { Silo = empty, Goal = Home })[0].Title, StringComparison.Ordinal);
        var card = Shown(new() { Silo = empty })[0];
        Assert.Equal((string.Empty, "The silo is open", GuiDo.None), (card.Key, card.Title, card.Does));

        // B opens it all the same, to put something there.
        Assert.Equal(BesideKind.Silo, GuiMatch.StandsBeside(Sees with { BagOpen = false, Beside = null, Job = Sees.Job! with { Ore = 0, Inside = 0 } }));
    }

    [Fact]
    public void BOpensItWhereItIsOpenAndWithinReach()
    {
        Assert.Equal(BesideKind.Silo, GuiMatch.StandsBeside(Sees));
        Assert.Equal(BesideKind.None, GuiMatch.StandsBeside(Sees with { XCm = Silo.XCm - Silo.ReachCm - 1 }));
        Assert.Equal(BesideKind.None, GuiMatch.StandsBeside(Sees with { HasSilo = false }));
        Assert.Equal(BesideKind.None, GuiMatch.StandsBeside(Sees with { Job = null }));
        Assert.Equal(BesideKind.None, GuiMatch.StandsBeside(Sees with { Job = Sees.Job! with { StepsDone = 3 } }));
        Assert.Equal(BesideKind.None, GuiMatch.StandsBeside(Sees with { Job = Sees.Job! with { Carried = null } }));
    }

    // The key is still down when the lift is done, and the card is another at once: the hold ends there, and only a new press opens.
    [Fact]
    public void TheHoldForTheLiftEndsAndOpensNothing()
    {
        var e = new EKey();
        var lift = new GuiState { Silo = new SiloHere(3, WorkWay.Fast, 500) { Holds = 0, Party = new(0b0111, 0, true) }, Carried = [Tool] };
        Assert.Equal(GuiDo.None, Press(e, true, lift, 0));
        Assert.True(e.Works);
        foreach (var done in new[] { lift with { Silo = Lifted with { Ore = 25 } }, lift with { Silo = Lifted } })
        {
            for (var ms = 1_000; ms < 3_000; ms += 100)
            {
                Assert.Equal(GuiDo.None, Press(e, true, done, ms));
                Assert.False(e.Works);
            }

            Assert.Equal(EHeld.Over, e.Held);
        }

        // What comes after it is not worked at by the old hold either.
        Press(e, true, lift, 3_000);
        Assert.False(e.Works);
        Press(e, false, lift with { Silo = Lifted }, 3_100);
        Assert.Equal(GuiDo.OpenBeside, Press(e, true, lift with { Silo = Lifted }, 3_200));
    }

    // The first went over, and the choice stands on the next by itself: also in the box, and from the box to the bag.
    [Fact]
    public void ASecondEDoesNotSendTheNextThing()
    {
        var both = Bag with { Beside = Box(new(InBox, GearThings.CuttingTorch, 1, 0), new(InBox - 1, CellThings.Pack, 1, 500)), Slots = [new(0, GearThings.TestTool, 1, 0), new(1, GearThings.CuttingTorch, 1, 0)] };
        (GuiState Before, GuiState After)[] all =
        [
            (both, both with { Carried = [Torch], Slots = both.Slots.Skip(1).ToList(), ChosenSlot = 1 }),
            (both with { ChosenSlot = InBox }, both with { Beside = Box(both.Beside!.Slots[1]), ChosenSlot = InBox - 1 }),
            (both with { Beside = Box(both.Beside.Slots[0]), ChosenSlot = InBox }, both with { Beside = Box(), ChosenSlot = 0 }),
        ];
        foreach (var (before, after) in all)
        {
            var e = new EKey();
            Press(e, false, before, 0);
            Assert.Equal(GuiDo.Cross, Press(e, true, before, 1_000));
            Press(e, false, before, 1_050);
            Press(e, false, after, 1_100);
            Assert.Equal(GuiDo.None, Press(e, true, after, 1_100 + EKey.AfterChoiceMs - 1));
            Press(e, false, after, 1_100 + EKey.AfterChoiceMs);
            Assert.Equal(GuiDo.Cross, Press(e, true, after, 1_100 + EKey.AfterChoiceMs));
        }
    }

    // E means another thing once the box is there, and once it is gone: a press in the hurry is not for it.
    [Fact]
    public void AnEJustAsTheBoxOpensOrShutsDoesNothing()
    {
        var open = Bag with { Beside = Box() };
        foreach (var (before, after, does) in new[] { (Bag, open, GuiDo.Cross), (open, Bag, GuiDo.PutOn) })
        {
            var e = new EKey();
            Press(e, false, before, 0);
            Press(e, false, after, 1_000);
            Assert.Equal(GuiDo.None, Press(e, true, after, 1_000 + EKey.AfterChoiceMs - 1));
            Press(e, false, after, 1_000 + EKey.AfterChoiceMs);
            Assert.Equal(does, Press(e, true, after, 1_000 + EKey.AfterChoiceMs));
        }
    }

    [Fact]
    public void EPutsAToolInTheSiloAndNotInTheHand()
    {
        var open = Shown(Bag with { Beside = Box() })[^1];
        Assert.Equal(("E", "Breaching tool", GuiDo.Cross), (open.Key, open.Title, open.Does));
        Assert.Equal(["put in the silo", "without this 6.0 kg"], open.Facts);

        var shut = Shown(Bag)[^1];
        Assert.Equal(("E", "Breaching tool", GuiDo.PutOn), (shut.Key, shut.Title, shut.Does));
        Assert.Equal(["take in hand, 3 s", "without this 6.0 kg"], shut.Facts);
    }

    // The heading and its squares after the bag's, and the line of the chosen one last, whichever side it is on.
    [Fact]
    public void TheBoxStandsAfterTheBag()
    {
        var state = GuiMatch.StateOf(Sees with { ChosenSlot = InBox });
        var shown = Shown(state).Where(i => i.Kind == GuiKind.Bag).ToList();
        Assert.Equal(["Backpack", "Breaching tool", "The silo", "Take all", "Ore", "Cutting torch", "Cassette", "Cutting torch"], shown.Select(i => i.Title));
        Assert.Equal([null, 0, null, Spots.TakeAll, Spots.BoxFirst, InBox, InBox - 1, null], shown.Select(i => i.Slot));
        Assert.Equal([false, false, true, true, true, true, true, false], shown.Select(i => i.IsBeside));
        Assert.Equal([InBox], shown.Where(i => i.Chosen).Select(i => i.Slot));
        Assert.Equal(1, GuiNow.Things(shown));

        // An empty bag has its line of weight too: something can come into it.
        Assert.NotNull(Shown(new() { BagOpen = true, Beside = Box() })[0].Progress);
        Assert.Null(Shown(new() { BagOpen = true })[0].Progress);
    }

    // The line that Alt brings tells of Shift and Ctrl only where there is another side.
    [Fact]
    public void WhatTheMouseDoesIsSaidWithTheSiloOpen()
    {
        Assert.Equal("Drag to move. Shift + click: straight over. Ctrl + click: a part. You can only use what you carry.", Shown(Bag with { Beside = Box() })[0].Why);
        Assert.Equal("Mouse: point, or drag to move. You can only use what you carry.", Shown(Bag)[0].Why);
    }

    // An empty bag, 1000 ore, and 375 typed.
    [Fact]
    public void TheWindowSaysHowManyAndWhatTheBagWillWeigh()
    {
        var state = new GuiState { BagOpen = true, Silo = Lifted with { Ore = 1_000, Holds = 0 }, Beside = new(BesideKind.Silo, [new(Spots.BoxFirst, null, 1_000, 0)]), ChosenSlot = Spots.BoxFirst, Asks = new(Spots.BoxFirst, 750, "375") };
        var shown = Shown(state);
        Assert.Equal(["of 1000 ore", "with this 15.0 kg"], Assert.Single(shown, i => i.Title == "How many?").Facts);
        Assert.Equal(["OK", "Cancel"], shown.Where(i => i.Slot is Spots.Ok or Spots.Cancel).Select(i => i.Title));
        Assert.DoesNotContain(shown, i => i.Key == "E");

        // The number and the slider are one, and the bag's own line goes as far as the number says.
        var slider = Assert.Single(shown, i => i.Slot == Spots.Slider);
        Assert.Equal(("375", 374f / 749f), (slider.Title, slider.Progress));
        Assert.Equal(0.5f, shown[0].Rest);
        Assert.Equal([false, false], shown.Where(i => i.Slot is Spots.Ok or Spots.Cancel).Select(i => i.Dim));

        // With nothing typed it still says of what, but no weight, and OK is dim.
        var empty = Shown(state with { Asks = new(Spots.BoxFirst, 750, string.Empty) });
        Assert.Equal(["of 1000 ore"], Assert.Single(empty, i => i.Title == "How many?").Facts);
        Assert.Equal([true, false], empty.Where(i => i.Slot is Spots.Ok or Spots.Cancel).Select(i => i.Dim));
        Assert.Equal((string.Empty, 0f), Assert.Single(empty, i => i.Slot == Spots.Slider) is var none ? (none.Title, none.Progress) : default);
        Assert.Null(empty[0].Rest);
        Assert.True(Assert.Single(Shown(state with { Asks = new(Spots.BoxFirst, 750, "0") }), i => i.Slot == Spots.Ok).Dim);

        // All of it, and out of the bag: what it weighs without them.
        Assert.Equal(1f, Assert.Single(Shown(state with { Asks = new(Spots.BoxFirst, 750, "750") }), i => i.Slot == Spots.Slider).Progress);
        var back = Shown(state with { Ore = 250, ChosenSlot = 0, Asks = new(0, 250, "125") });
        Assert.Equal(["of 250 ore", "without this 5.0 kg"], Assert.Single(back, i => i.Title == "How many?").Facts);

        // Of a pile it is all of them that lie there, also when fewer may go.
        var packs = Shown(state with { Beside = new(BesideKind.Silo, [new(Spots.BoxFirst, CellThings.Pack, 5, 500)]), Asks = new(Spots.BoxFirst, 3, "2") });
        Assert.Equal("of 5 cell packs", Assert.Single(packs, i => i.Title == "How many?").Facts[0]);
    }

    // When there is room for one alone, one is all that may go: the slider is full with it, and empty with nothing.
    [Theory]
    [InlineData("1", 1f)]
    [InlineData("0", 0f)]
    [InlineData("", 0f)]
    public void WhereOneMayGoTheSliderIsFullWithIt(string typed, float progress)
    {
        var state = new GuiState { BagOpen = true, Silo = Lifted with { Ore = 1_000, Holds = 0 }, Beside = new(BesideKind.Silo, [new(Spots.BoxFirst, null, 1_000, 0)]), ChosenSlot = Spots.BoxFirst, Asks = new(Spots.BoxFirst, 1, typed) };
        Assert.Equal(progress, Assert.Single(Shown(state), i => i.Slot == Spots.Slider).Progress);
    }

    // The line of what is chosen says of the square it is out of how much hangs and where it is to be laid, and names no key; the pointer has the same words.
    [Theory]
    [InlineData(Spots.BoxFirst, 25, "25 ore", "lay it in the bag", "with this 7.0 kg")]
    [InlineData(0, 50, "50 ore", "lay it in the silo", "without this 4.0 kg")]
    public void WhatHangsIsSaidOnTheChosenLineAndAtThePointer(int spot, int count, string says, string where, string weighs)
    {
        var state = new GuiState { BagOpen = true, Silo = Lifted, Ore = 150, Beside = Box(new BagSlotHere(Spots.BoxFirst, null, 1_000, 0)), ChosenSlot = spot, Hangs = (spot, count) };
        var line = Line(state);
        Assert.Equal((string.Empty, says, GuiDo.Hangs), (line.Key, line.Title, line.Does));
        Assert.Equal([where, weighs], line.Facts);
        Assert.Equal(says, GuiNow.AtThePointer(state));
        Assert.Null(GuiNow.AtThePointer(state with { Hangs = null }));
    }

    [Theory]
    [InlineData(1, "1 cell pack")]
    [InlineData(3, "3 cell packs")]
    public void OfAPileItSaysHowMany(int count, string says) => Assert.Equal(says, GuiWords.AtThePointer(new(Spots.BoxFirst - 1, CellThings.Pack, 5, 500), count));

    // As the match makes it: the window and what hangs are of a square that is there, whatever the pointer is on; Take all is away and no reason is said for it, and
    // one who falls has neither.
    [Fact]
    public void WhatIsAskedAndWhatHangsAreOfASquareThatIsThere()
    {
        StackAsk ask = new(Spots.BoxFirst, 25, "13");
        foreach (var sees in new[] { Sees with { ChosenSlot = 0, Asks = ask }, Sees with { ChosenSlot = 0, Hangs = (Spots.BoxFirst, 13) } })
        {
            var state = GuiMatch.StateOf(sees);
            Assert.Equal((sees.Asks, sees.Hangs, Spots.BoxFirst), (state.Asks, state.Hangs, state.ChosenSlot));
            Assert.Equal((false, RestStays.None), (state.Beside!.TakesAll, state.Beside.Stays));
            Assert.True(GuiMatch.StateOf(sees with { Asks = null, Hangs = null }).Beside!.TakesAll);

            foreach (var gone in new[] { sees with { Beside = BagDropTests.Told(0) }, sees with { BagOpen = false }, sees with { Beside = null }, sees with { Suit = new(0, BodyState.Downed) } })
            {
                Assert.Equal((null, null), (GuiMatch.StateOf(gone).Asks, GuiMatch.StateOf(gone).Hangs));
            }
        }
    }

    [Theory]
    [InlineData(RestStays.None, "")]
    [InlineData(RestStays.TooHeavy, "too heavy")]
    [InlineData(RestStays.NoSlot, "no free slot")]
    [InlineData(RestStays.Along, "only two things go with you")]
    [InlineData(RestStays.NoSlot | RestStays.Along, "no free slot|only two things go with you")]
    [InlineData(RestStays.TooHeavy | RestStays.NoSlot | RestStays.Along, "too heavy|no free slot")]
    public void WhyTheRestStaysIsAtMostTwoFacts(RestStays stays, string says) => Assert.Equal(says.Split('|', StringSplitOptions.RemoveEmptyEntries), GuiWords.WhyTheRestStays(stays));

    [Theory]
    [InlineData(0, true, "take 25 ore", "with this 6.0 kg")]
    [InlineData(614, true, "take 10 ore", "with this 30.0 kg")]
    [InlineData(625, false, "too heavy", null)]
    public void OreIsTakenAsMuchAsFits(int ore, bool goes, string says, string? weighs)
    {
        var line = Line(Bag with { Carried = [Tool], Ore = ore, Beside = Box(new BagSlotHere(Spots.BoxFirst, null, 25, 0)), ChosenSlot = Spots.BoxFirst });
        Assert.Equal((goes ? "E" : string.Empty, "25 ore", goes ? GuiDo.Cross : GuiDo.None), (line.Key, line.Title, line.Does));
        Assert.Equal(new[] { says, weighs }.OfType<string>(), line.Facts);
    }

    // It says which of the two is wanting, in the words of the one it was going into.
    [Fact]
    public void WhatDoesNotGoOverSaysWhy()
    {
        var torch = Box(new BagSlotHere(InBox, GearThings.CuttingTorch, 1, 0));
        Assert.Equal(["too heavy"], Line(Bag with { Carried = [Tool], Ore = 600, Beside = torch, ChosenSlot = InBox }).Facts);
        var small = new Carried(new(100, 100, 100, 6, 300, 1), GearPlace.None);
        Assert.Equal(["no free slot"], Line(Bag with { Carried = [.. Enumerable.Repeat(small, Backpack.Slots)], Beside = torch, ChosenSlot = InBox }).Facts);

        // The silo weighs nothing: its squares are what can be full, fifteen for things and one for ore.
        BesideHere Of(int things) => Box([.. Enumerable.Range(1, things).Select(i => new BagSlotHere(Spots.BoxFirst - i, GearThings.TestSuit, 1, 0))]);
        Assert.Equal(GuiDo.Cross, Line(Bag with { Beside = Of(Silo.Squares - 2) }).Does);
        var full = Line(Bag with { Beside = Of(Silo.Squares - 1) });
        Assert.Equal((string.Empty, GuiDo.None), (full.Key, full.Does));
        Assert.Equal(["no free slot"], full.Facts);
        var ore = Bag with { Carried = [], Ore = 50 };
        Assert.Equal(GuiDo.Cross, Line(ore with { Beside = Of(Silo.Squares - 1) }).Does);
        Assert.Equal(["no free slot"], Line(ore with { Beside = Box(new BagSlotHere(Spots.BoxFirst, null, Silo.Ore, 0)) }).Facts);
        Assert.Equal(["put in the silo", "without this 0.8 kg"], Line(ore with { Beside = Box(new BagSlotHere(Spots.BoxFirst, null, Silo.Ore - 30, 0)) }).Facts);
    }

    // A pile goes whole, and what there is no room for stays: the weight is of what goes.
    [Fact]
    public void APileGoesWholeOrAsManyAsFit()
    {
        var packs = Box(new BagSlotHere(InBox, CellThings.Pack, 3, 500) { AllWh = 1_250 });
        var all = Line(Bag with { Carried = [Tool], Beside = packs, ChosenSlot = InBox });
        Assert.Equal(("Cell packs, 1.25 kWh", GuiDo.Cross), (all.Title, all.Does));
        Assert.Equal(["to the bag", "with this 8.0 kg"], all.Facts);
        Assert.Equal("with this 30.0 kg", Line(Bag with { Carried = [Tool], Ore = 574, Beside = packs, ChosenSlot = InBox }).Facts[^1]);
        var own = Line(Bag with { Carried = [Pack, Pack, Tool], Slots = [new(0, CellThings.Pack, 2, 500) { AllWh = 1_000 }, new(1, GearThings.TestTool, 1, 0)], Beside = Box() });
        Assert.Equal("Cell packs, 1.00 kWh", own.Title);
        Assert.Equal(["put in the silo", "without this 5.0 kg"], own.Facts);
        Assert.InRange(own.Words, 1, GuiNow.CardWordsKnownAtMost);
    }

    // The pointer goes over both, and the wheel from the bag's last to the box's first; what is emptied gives the choice to its own side.
    [Fact]
    public void TheChoiceGoesOverBothSides()
    {
        Assert.Equal((0, InBox, 0), (GuiMatch.Choose(Sees, 0), GuiMatch.Choose(Sees, InBox), GuiMatch.Choose(Sees, Spots.BoxLast)));
        Assert.Equal((Spots.BoxFirst, 0), (GuiMatch.ChooseNext(Sees, false), GuiMatch.ChooseNext(Sees with { ChosenSlot = Spots.BoxFirst }, true)));
        Assert.Equal(InBox - 1, GuiMatch.ChooseNext(Sees with { ChosenSlot = InBox - 1 }, false));

        var inBox = Sees with { ChosenSlot = InBox, Beside = BagDropTests.Told(0, (22, CellThings.Cassette, 7_000)), BesideSlots = [new(1, ThingKind.Cassette, [22], 0)] };
        Assert.Equal(InBox - 1, GuiMatch.Choose(inBox, null));
        Assert.Equal(0, GuiMatch.Choose(inBox with { Beside = BagDropTests.Told(0), BesideSlots = [] }, null));
        Assert.Equal(Spots.BoxFirst, GuiMatch.Choose(Sees with { Carried = [] }, null));
        Assert.Null(GuiMatch.ChosenIn(inBox));
    }

    [Fact]
    public void ThePointerBeginsAtTheFirstThatLiesThere()
    {
        Assert.Equal(Spots.BoxFirst, GuiMatch.FirstBeside(Sees));
        Assert.Equal(InBox, GuiMatch.FirstBeside(Sees with { Beside = Sees.Beside! with { Ore = 0 } }));
        Assert.Null(GuiMatch.FirstBeside(Sees with { Beside = BagDropTests.Told(0) }));
        Assert.Null(GuiMatch.FirstBeside(Sees with { Beside = null }));
    }

    // A thing keeps its square in the box though another before it is taken.
    [Fact]
    public void AThingKeepsItsSquare()
    {
        var squares = new BagSlots();
        IReadOnlyList<BagSlot> At(BesideNow told) => squares.Look(GuiMatch.ThingsBeside(told), 0);
        At(Sees.Beside!);
        var told = BagDropTests.Told(25, (22, CellThings.Cassette, 7_000));
        var box = GuiMatch.StateOf(Sees with { Beside = told, BesideSlots = At(told) }).Beside!;
        Assert.Equal([Spots.BoxFirst, InBox - 1], box.Slots.Select(s => s.Index));
        Assert.Equal(7_000, box.Slots[1].ChargeWh);
    }

    // The server tells once a second while it is open. A server that fell says nothing, and one that shuts it says so.
    [Fact]
    public void ItIsShutByTheServerByItsSilenceAndWithTheBag()
    {
        static bool IsOpen(ClientSees sees) => GuiMatch.StateOf(sees).Beside is not null;
        Assert.True(IsOpen(Sees with { NowMs = Sees.BesideAtMs + GuiMatch.BesideSilentMs - 1 }));
        Assert.False(IsOpen(Sees with { NowMs = Sees.BesideAtMs + GuiMatch.BesideSilentMs }));
        Assert.Equal(5_000, GuiMatch.BesideSilentMs);
        Assert.False(IsOpen(Sees with { Beside = new(0, 0, [], 0, []) }));
        Assert.False(IsOpen(Sees with { BagOpen = false }));
        Assert.Empty(GuiMatch.ToCross(Sees with { NowMs = Sees.BesideAtMs + GuiMatch.BesideSilentMs }, 0));

        // One who falls has nothing open, before the server says so.
        var lies = GuiMatch.StateOf(Sees with { HeldSpot = 0, AskedSpot = 0, Suit = new(0, BodyState.Downed), Word = new(WordKind.Down) });
        Assert.Equal((null, null, null), (lies.Beside, lies.HeldSlot, lies.ThrowsAway));
    }

    // A yes that cannot be taken back is a button's and no key's: the box names none, and neither does anything that E would do.
    [Fact]
    public void TheQuestionIsAnsweredByTwoButtonsAndNoKey()
    {
        foreach (var state in GuiTableTests.Cases().Select(c => c.State).Where(s => s.ThrowsAway is not null))
        {
            foreach (var more in new[] { false, true })
            {
                var bag = GuiNow.Of(state, Learned.Nothing, more).Where(i => i.Kind == GuiKind.Bag).ToList();
                var asks = bag.FindIndex(i => i.Does == GuiDo.ThrowAway);
                Assert.Equal(("Throw it away for good?", 1), (bag[asks].Title, bag[asks].Facts.Count));
                Assert.Equal([("Confirm", (int?)Spots.Confirm), ("Decline", Spots.Decline)], bag.Skip(asks + 1).Select(i => (i.Title, i.Slot)));
                Assert.All(bag.Skip(1), i => Assert.Equal((string.Empty, string.Empty, false), (i.Key, i.Action, i.Now)));
                Assert.Equal(GuiDo.None, GuiNow.EDoes(GuiNow.Of(state, Learned.Nothing, more)));
            }
        }
    }

    // The scenes that the older test goes through are five of these.
    [Fact]
    public void NoLineBesideTheBagHasMoreThanTwoFacts()
    {
        var states = GuiTableTests.Cases().Select(c => c.State).Where(s => s.Beside is not null || s.ThrowsAway is not null).ToList();
        Assert.NotEmpty(states);
        Assert.All(states.SelectMany(Shown), i => Assert.InRange(i.Facts.Count, 0, 2));
    }

    [Fact]
    public void NoWordNamesGOrPuttingDown()
    {
        var states = GuiTableTests.Cases().Select(c => c.State).Concat(GuiStates.All.Concat(GuiStates.InTheMatch).Select(s => s.State));
        var said = states.SelectMany(s => GuiNow.Of(s, Learned.Nothing, false).Concat(GuiNow.Of(s, Learned.Nothing, true)))
            .SelectMany(i => (string?[])[i.Key, i.Title, i.Why, i.Action, i.Aside, i.AsideKey, .. i.Facts]).OfType<string>()
            .Concat(GuiMatch.OtherKeys.SelectMany(k => new[] { k.Key, k.Does })).ToHashSet();
        Assert.NotEmpty(said);
        Assert.All(said, s =>
        {
            Assert.NotEqual("G", s);
            Assert.DoesNotContain("[G]", s, StringComparison.Ordinal);
            Assert.DoesNotMatch("(?i)\\bput(ting)?\\b.*\\bdown\\b", s);
        });
    }

    // With nothing open beside it the bag has its own lines and no more, whatever the server told before. That those are the old
    // ones, word for word, shown.txt says: only what named putting down is gone from it.
    [Fact]
    public void ClosedTheBagIsWhatItWas()
    {
        var shut = Sees with { Beside = null };
        foreach (var sees in new[] { Sees with { Beside = new(0, 0, [], 0, []) }, Sees with { NowMs = 60_000 } })
        {
            Assert.Equal(Told(Shown(GuiMatch.StateOf(shut))), Told(Shown(GuiMatch.StateOf(sees))));
        }

        foreach (var state in GuiTableTests.Cases().Select(c => c.State).Where(s => s is { BagOpen: true, Beside: null, HeldSlot: null, ThrowsAway: null }))
        {
            Assert.All(Shown(state), i => Assert.True(i is { IsBeside: false, Slot: null or >= 0, Does: not (GuiDo.Cross or GuiDo.ThrowAway or GuiDo.OpenBeside) }, i.Title));
        }
    }

    private static IEnumerable<string> Told(IEnumerable<GuiItem> items) => items.Select(i => string.Join('|', (string?[])[i.Key, i.Title, .. i.Facts, i.Why, i.Does.ToString(), i.Slot?.ToString(System.Globalization.CultureInfo.InvariantCulture), i.Progress?.ToString(System.Globalization.CultureInfo.InvariantCulture)]));

    private static BesideHere Box(params BagSlotHere[] slots) => new(BesideKind.Silo, slots);

    private static GuiItem Line(GuiState state) => Shown(state).Last(i => i.Kind == GuiKind.Bag);

    private static IReadOnlyList<GuiItem> Shown(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);

    private static GuiDo Press(EKey e, bool down, GuiState state, long nowMs) => e.Look(down, Shown(state), state, nowMs);
}

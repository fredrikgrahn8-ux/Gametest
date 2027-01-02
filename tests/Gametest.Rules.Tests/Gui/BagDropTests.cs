using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Camera;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// What it does to let go of something: in the bag, over to the box and back, and on the line that throws away. Nothing is lost by a slip.
public class BagDropTests
{
    private const int Tool = 7, Cassette = 9, PackA = 11, PackB = 12, Lying = 21, LyingPackA = 31, LyingPackB = 32;
    private const int InBox = Spots.BoxFirst - 1, PacksInBox = Spots.BoxFirst - 2;

    // The tool in 0, the cassette in 1, a pile of two packs in 2 and 60 ore in 3. In the silo 25 ore, a torch and a pile of two packs.
    private static readonly ClientSees Open = new()
    {
        WorldAtMs = null,
        E = EHeld.No,
        PlayerId = 1,
        NowMs = 10_000,
        HasSilo = true,
        XCm = Silo.XCm - 200,
        ZCm = Silo.ZCm,
        Job = new(4, 0, false, 0, Ore: 25, Carried: 60, Inside: 3),
        BagOpen = true,
        Carried = [new(Tool, GearThings.TestTool, GearPlace.None), new(Cassette, CellThings.Cassette, GearPlace.None, 7_000), new(PackA, CellThings.Pack, GearPlace.None, 500), new(PackB, CellThings.Pack, GearPlace.None, 250)],
        Ore = 60,
        Beside = Told(25, (Lying, GearThings.CuttingTorch, 0), (LyingPackA, CellThings.Pack, 500), (LyingPackB, CellThings.Pack, 1_000)),
        BesideAtMs = 10_000,
    };

    internal static ClientSees AtTheSilo => Open;

    private static readonly ClientSees Shut = Open with { Beside = null };

    [Fact]
    public void TheSquaresAreInOneCount()
    {
        Assert.Equal((-201, -224, -300), (Spots.BoxFirst, Spots.BoxLast, Spots.Throw));
        Assert.Equal([0, 1, 2, 3], GuiMatch.StateOf(Open).Slots.Select(s => s.Index));
        Assert.Equal([Spots.BoxFirst, InBox, PacksInBox], GuiMatch.StateOf(Open).Beside!.Slots.Select(s => s.Index));

        // With no ore there the things stay where they were.
        Assert.Equal([InBox, PacksInBox], GuiMatch.StateOf(Open with { Beside = Open.Beside! with { Ore = 0 } }).Beside!.Slots.Select(s => s.Index));
    }

    [Theory]
    [InlineData(0, 9, DropDoes.MovesInBag)]
    [InlineData(0, 1, DropDoes.MovesInBag)]
    [InlineData(3, 9, DropDoes.MovesInBag)]
    [InlineData(0, 0, DropDoes.Nothing)]
    [InlineData(8, 9, DropDoes.Nothing)]
    [InlineData(0, Backpack.Slots, DropDoes.Nothing)]
    [InlineData(0, Spots.BoxFirst, DropDoes.Crosses)]
    [InlineData(1, Spots.BoxLast, DropDoes.Crosses)]
    [InlineData(3, InBox, DropDoes.Crosses)]
    [InlineData(0, Spots.BoxLast - 1, DropDoes.Nothing)]
    [InlineData(Spots.BoxFirst, 9, DropDoes.Crosses)]
    [InlineData(InBox, 0, DropDoes.Crosses)]
    [InlineData(InBox, Spots.BoxFirst, DropDoes.Nothing)]
    [InlineData(Spots.BoxLast, 9, DropDoes.Nothing)]
    [InlineData(InBox, Spots.Throw, DropDoes.Nothing)]
    [InlineData(8, Spots.Throw, DropDoes.Nothing)]
    public void WhatADropDoes(int from, int to, DropDoes does) => Assert.Equal(new(does, from, to), BagDrop.Of(Open, from, to));

    [Fact]
    public void WithTheBoxShutNothingCrosses()
    {
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(Shut, 0, Spots.BoxFirst).Does);
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(Shut, Spots.BoxFirst, 0).Does);
        Assert.Equal(DropDoes.MovesInBag, BagDrop.Of(Shut, 0, 9).Does);
        Assert.Equal(DropDoes.AsksToThrow, BagDrop.Of(Shut, 0, Spots.Throw).Does);
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(Shut with { BagOpen = false }, 0, Spots.Throw).Does);
    }

    // What E does not carry over a drag does not either: there is no room, or it is on its way to the hand.
    [Fact]
    public void WhatHasNoRoomStaysWhereItLay()
    {
        var full = Open with { Ore = 600 };
        Assert.All([Spots.BoxFirst, InBox, PacksInBox], s => Assert.Equal(DropDoes.Nothing, BagDrop.Of(full, s, 0).Does));
        Assert.Equal(DropDoes.Crosses, BagDrop.Of(full, 0, InBox).Does);

        var moving = Open with { MovingId = Tool, MovingTo = GearPlace.Tool, MovingTurnsLeft = 20 };
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(moving, 0, InBox).Does);
        Assert.Equal(DropDoes.Nothing, BagDrop.Of(moving, 0, Spots.Throw).Does);
        Assert.Equal(DropDoes.Crosses, BagDrop.Of(moving, 1, InBox).Does);
    }

    // Let go there it is asked about, and nothing is sent: no drop is a yes.
    [Theory]
    [InlineData(0, "breaching tool")]
    [InlineData(1, "cassette, 7.00 kWh")]
    [InlineData(2, "2 cell packs, 0.75 kWh")]
    [InlineData(3, "60 ore")]
    public void ADropOnTheTargetAsks(int from, string lost)
    {
        foreach (var sees in new[] { Open, Shut })
        {
            var window = new Window(sees);
            window.Drag(from, Spots.Throw);
            Assert.Equal(new(DropDoes.AsksToThrow, from, Spots.Throw), window.Dropped);
            var asks = window.Question;
            Assert.Equal((string.Empty, "Throw it away for good?", string.Empty), (asks.Key, asks.Title, asks.Action));
            Assert.Equal([lost], asks.Facts);
            Assert.Null(asks.Slot);
            Assert.Equal([("Confirm", Spots.Confirm), ("Decline", Spots.Decline)], window.Shown.Where(i => i.Slot is Spots.Confirm or Spots.Decline).Select(i => (i.Title, i.Slot!.Value)));
            Assert.Empty(window.Did);
        }
    }

    // 310 ore and the tool alone, so that the ore lies in squares 1 and 2.
    [Theory]
    [InlineData(1, "250 ore")]
    [InlineData(2, "60 ore")]
    public void EachSquareOfOreIsAskedAboutByItself(int from, string lost)
    {
        var window = new Window(TwoSquaresOfOre);
        window.Drag(from, Spots.Throw);
        Assert.Equal([lost], window.Question.Facts);
    }

    // One thing is one press, whichever way it goes, and it is sent when the button comes up over the other side and not before.
    [Theory]
    [InlineData(0, Spots.BoxFirst - 9, BesideDo.In, Tool)]
    [InlineData(1, InBox, BesideDo.In, Cassette)]
    [InlineData(InBox, 9, BesideDo.Out, Lying)]
    public void ADragAcrossSendsOnePress(int from, int to, BesideDo way, int thing)
    {
        var window = new Window(Open);
        window.Press(from);
        window.Wait(1_000);
        window.Point(to);
        Assert.Empty(window.Sent);
        window.Up(to);
        window.Up(to);
        Assert.Equal([new((byte)way, (byte)BesideKind.Silo, 0, thing)], window.Sent);
        Assert.Empty(window.Did);
        Assert.Empty(window.Threw);
    }

    // The keys went to the other window, or B shut the bag, with the button down: what it comes up over then is nothing's.
    [Fact]
    public void ADragLetGoByF1SendsNothing()
    {
        foreach (var lets in new Action<Window>[] { w => w.F1(), w => w.B() })
        {
            foreach (var to in new[] { InBox, Spots.Throw, 9 })
            {
                var window = new Window(Open);
                window.Press(1);
                window.Point(to);
                lets(window);
                window.Up(to);
                Assert.Equal(default, window.Dropped);
                Assert.Empty(window.Sent);
                Assert.Null(window.Hand.Asked);
            }
        }
    }

    // Of a pile that goes over in part each that stays is refused by itself, and they are told of one after the other: it is said once.
    [Fact]
    public void APileThatGoesInPartIsRefusedOnce()
    {
        var says = new GameSays();
        for (var i = 0; i < 4; i++)
        {
            says.Say(new Word(WordKind.Refused, (int)ThingRefusal.NoSlotBeside), 1_000 + (i * 30));
            Assert.Single(GuiNow.Of(GuiMatch.StateOf(Open with { NowMs = 1_000 + (i * 30), Word = says.Now(1_000 + (i * 30)) }), Learned.Nothing, false), item => item.Kind == GuiKind.Word);
        }

        Assert.NotNull(says.Now(1_090 + WordNow.StandsForMs(WordKind.Refused) - 1));
        Assert.Null(says.Now(1_090 + WordNow.StandsForMs(WordKind.Refused)));
    }

    // The line stands under the bag for as long as something is held that can go there.
    [Fact]
    public void WhereToThrowIsShownWhileSomethingIsHeld()
    {
        static bool IsThere(ClientSees sees) => GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, false).Any(i => i is { Slot: Spots.Throw, Title: "throw away" });
        Assert.False(IsThere(Open));
        Assert.True(IsThere(Open with { HeldSpot = 0 }));
        Assert.True(IsThere(Shut with { HeldSpot = 0 }));
        Assert.False(IsThere(Open with { HeldSpot = 8 }));
        Assert.False(IsThere(Open with { HeldSpot = InBox }));
        Assert.False(IsThere(Open with { HeldSpot = 0, MovingId = Tool, MovingTo = GearPlace.Tool, MovingTurnsLeft = 20 }));
    }

    // A yes that cannot be taken back is a click on its button and never a key: not E, tapped, held or pressed twice, nor X on a gamepad, which is
    // the same action (InputMapTests has their pairs); nor a number. The thing is asked about all the while.
    [Fact]
    public void NoKeySaysConfirm()
    {
        var window = new Window(Open);
        window.Drag(1, Spots.Throw);
        void IsStillAsked()
        {
            Assert.Equal(1, GuiMatch.StateOf(window.Sees).ThrowsAway?.Index);
            Assert.Empty(window.Did);
            Assert.Empty(window.Threw);
            Assert.Empty(window.Sent);
        }

        window.Tap();
        window.Tap();
        IsStillAsked();
        window.Wait(EKey.AfterChoiceMs * 2);
        window.Tap();
        window.Tap();
        IsStillAsked();

        window.Key(true);
        for (var i = 0; i < 50; i++)
        {
            window.Wait(100);
        }

        IsStillAsked();
        window.Key(false);
        for (var number = 1; number <= 8; number++)
        {
            window.Number(number);
            IsStillAsked();
        }

        // Nor is a key spent that a card would name meanwhile.
        var state = GuiMatch.StateOf(window.Sees);
        var card = new GuiItem(GuiKind.Card, GuiPlace.BottomMiddle, "E", "Work", [], null, null) { Does = GuiDo.Work };
        foreach (var does in new[] { GuiDo.PickUp, GuiDo.Work, GuiDo.Cross, GuiDo.ThrowAway })
        {
            var key = new EKey();
            Assert.Equal(GuiDo.None, key.Look(true, [card with { Does = does }, .. window.Shown], state, 60_000));
            Assert.False(key.Works);
        }

        window.Click(Spots.Confirm);
        Assert.Equal([new ThrowAway(Cassette)], window.Threw);
    }

    // E went down before the question and is held: it does nothing there, and nothing after it before it is pressed again.
    [Fact]
    public void AnEHeldFromBeforeDoesNothing()
    {
        var window = new Window(Open);
        window.Key(true);
        window.Did.Clear();
        window.Sent.Clear();
        window.Drag(1, Spots.Throw);
        window.Wait(5_000);
        window.Click(Spots.Decline);
        window.Wait(5_000);
        Assert.Empty(window.Did);
        Assert.Empty(window.Threw);
        window.Key(false);
        window.Tap();
        Assert.Equal([GuiDo.Cross], window.Did);
    }

    // The yes is said once, and for just that thing. E in the hurry after an answer, whichever, carries nothing over.
    [Theory]
    [InlineData(Spots.Confirm)]
    [InlineData(Spots.Decline)]
    public void AnAnswerIsSaidOnceAndTheNextEWaits(int button)
    {
        var window = new Window(Open);
        window.Drag(1, Spots.Throw);
        window.Click(button);
        Assert.Equal(1, window.Hand.Asked);
        window.Wait(EKey.AfterChoiceMs);
        window.Click(button);
        Assert.Equal(button == Spots.Confirm ? [new ThrowAway(Cassette)] : [], window.Threw);
        Assert.Null(GuiMatch.StateOf(window.Sees).ThrowsAway);
        window.Click(button);
        Assert.Equal(button == Spots.Confirm ? 1 : 0, window.Threw.Count);
        window.Tap();
        Assert.Empty(window.Did);
        window.Wait(EKey.AfterChoiceMs);
        window.Tap();
        Assert.Equal([GuiDo.Cross], window.Did);
    }

    // The pointer is free, and one looks round with it: the wheel, a press on a square, on the line, between them, and a turn of the
    // view, which lets go of the mouse and of nothing that is asked, are no answer.
    [Fact]
    public void TheQuestionStandsUntilItIsAnswered()
    {
        Action<Window>[] ways = [w => w.Wheel(), w => w.Click(0), w => w.Click(1), w => w.Click(InBox), w => w.Click(Spots.Throw), w => w.Click(null), w => w.Drag(0, 9), w => w.Drag(1, InBox), w => w.Point(0), w => w.Point(null), w => w.Turn(), w => w.Wait(600_000)];
        foreach (var no in ways)
        {
            var window = Asked(Open);
            window.Wait(1_000);
            no(window);
            Assert.Equal((1, 1), (GuiMatch.StateOf(window.Sees).ThrowsAway?.Index, window.Sees.ChosenSlot));
            Assert.Null(window.Hand.Held);
            Assert.Empty(window.Sent);
            Assert.Empty(window.Threw);
            window.Click(Spots.Confirm);
            Assert.Equal([new ThrowAway(Cassette)], window.Threw);
        }
    }

    // Esc leaves the bag open and B shuts it. After the 500 ms E does then what it did before.
    [Fact]
    public void BEscAndTheFocusGoneAreDecline()
    {
        Action<Window>[] ways = [w => w.B(), w => w.Esc(), w => w.F1()];
        foreach (var no in ways)
        {
            var window = Asked(Open);
            window.Wait(1_000);
            no(window);
            Assert.Null(GuiMatch.StateOf(window.Sees).ThrowsAway);
            Assert.Contains(window.Sees.Carried, c => c.Id == Cassette);
            window.Tap();
            GuiDo[] atOnce = window.Sees.BagOpen ? [] : [GuiDo.OpenBeside];
            Assert.Equal(atOnce, window.Did);
            window.Wait(EKey.AfterChoiceMs);
            window.Did.Clear();
            window.Tap();
            Assert.Equal([window.Sees.BagOpen ? GuiDo.Cross : GuiDo.OpenBeside], window.Did);
            Assert.Empty(window.Threw);
        }
    }

    // One walks away and the silo shuts: the thing lies in the bag, and the question is still of it.
    [Fact]
    public void WalkingFromTheSiloKeepsTheQuestion()
    {
        var window = Asked(Open);
        window.Wait(1_000);
        window.News(Shut with { XCm = Silo.XCm - 5_000 });
        Assert.Null(GuiMatch.StateOf(window.Sees).Beside);
        Assert.Equal(1, GuiMatch.StateOf(window.Sees).ThrowsAway?.Index);
        window.Tap();
        Assert.Empty(window.Did);
        window.Click(Spots.Confirm);
        Assert.Equal([new ThrowAway(Cassette)], window.Threw);
    }

    // With the question up the wheel does nothing at all, and does as before after it.
    [Fact]
    public void TheWheelLeavesTheQuestionAndChoosesNothing()
    {
        Assert.Equal(WheelDo.Keep, GuiKeys.Wheel(GuiNow.Of(GuiMatch.StateOf(Open with { AskedSpot = 1 }), Learned.Nothing, false)));
        Assert.Equal(WheelDo.Choose, GuiKeys.Wheel(GuiNow.Of(GuiMatch.StateOf(Open), Learned.Nothing, false)));
    }

    // The server's news take away what is held or asked about: another thing that comes to lie there is not what was meant.
    [Fact]
    public void WhatIsGoneIsLetGo()
    {
        ClientSees Without(int id) => Open with { Carried = [.. Open.Carried.Where(c => c.Id != id)] };
        var held = new Window(Open);
        held.Press(1);
        Assert.Equal(1, held.Hand.Held);
        held.News(Without(Tool) with { Slots = [new(1, ThingKind.Cassette, [Cassette], 0)] });
        Assert.Equal(1, held.Hand.Held);
        held.News(Without(Cassette));
        Assert.Null(held.Hand.Held);

        // A pile that is held may shrink, and one asked about may not: the yes was for all of it.
        var pile = new Window(Open);
        pile.Press(2);
        pile.News(Without(PackA));
        Assert.Equal(2, pile.Hand.Held);
        foreach (var news in new[] { Without(PackA), Without(PackB), Without(PackA) with { Carried = [Open.Carried[0], Open.Carried[1]] } })
        {
            var asked = new Window(Open);
            asked.Drag(2, Spots.Throw);
            asked.News(news);
            Assert.Null(asked.Hand.Asked);
            asked.Wait(1_000);
            asked.Click(Spots.Confirm);
            Assert.Empty(asked.Threw);
        }

        var ore = new Window(Open);
        ore.Drag(3, Spots.Throw);
        ore.News(Open);
        Assert.Equal(3, ore.Hand.Asked);
        ore.News(Open with { Ore = 55 });
        Assert.Null(ore.Hand.Asked);

        // What is held in the box is let go when it shuts or another takes it.
        foreach (var news in new[] { Shut, Open with { Beside = Told(25) } })
        {
            var box = new Window(Open);
            box.Press(InBox);
            Assert.Equal(InBox, box.Hand.Held);
            box.News(news);
            Assert.Null(box.Hand.Held);
        }
    }

    // A thing by its id; a pile whole, each by its own; ore out of the bag by its square, and out of the silo as much as fits.
    [Fact]
    public void WhatIsSentWhenItCrosses()
    {
        Assert.Equal([In(Tool)], GuiMatch.ToCross(Open, 0));
        Assert.Equal([In(PackA), In(PackB)], GuiMatch.ToCross(Open, 2));
        Assert.Equal([In(ore: 60)], GuiMatch.ToCross(Open, 3));
        Assert.Equal([In(ore: 250)], GuiMatch.ToCross(TwoSquaresOfOre, 1));
        Assert.Equal([In(ore: 60)], GuiMatch.ToCross(TwoSquaresOfOre, 2));
        Assert.Equal([Out()], GuiMatch.ToCross(Open, Spots.BoxFirst));
        Assert.Equal([Out(Lying)], GuiMatch.ToCross(Open, InBox));
        Assert.Equal([Out(LyingPackA), Out(LyingPackB)], GuiMatch.ToCross(Open, PacksInBox));
        Assert.Empty(GuiMatch.ToCross(Open, 8));
        Assert.Empty(GuiMatch.ToCross(Shut, 0));

        // A part goes with its number, or as the first of the pile; never more than lies there.
        Assert.Equal([Out(ore: 13)], GuiMatch.ToCross(Open, Spots.BoxFirst, 13));
        Assert.Equal([In(ore: 20)], GuiMatch.ToCross(Open, 3, 20));
        Assert.Equal([Out(LyingPackA)], GuiMatch.ToCross(Open, PacksInBox, 1));
        Assert.Equal([In(PackA)], GuiMatch.ToCross(Open, 2, 1));
        Assert.Equal([Out(ore: 25)], GuiMatch.ToCross(Open, Spots.BoxFirst, 300));
        Assert.Equal([In(ore: 60)], GuiMatch.ToCross(Open, 3, 300));
        Assert.Equal([In(PackA), In(PackB)], GuiMatch.ToCross(Open, 2, 5));
        Assert.Empty(GuiMatch.ToCross(Open, 8, 1));
        Assert.Empty(GuiMatch.ToCross(Shut, 3, 20));

        // 13 hang, and somebody else takes the last of it: no number is ever turned into 0, which asks for all.
        foreach (var gone in new[] { 0, -1 })
        {
            Assert.Empty(GuiMatch.ToCross(Open with { Beside = Open.Beside! with { Ore = gone } }, Spots.BoxFirst, 13));
        }

        Assert.Empty(GuiMatch.ToCross(Open with { Slots = [new(3, null, [], 0)], Carried = [], Ore = 0 }, 3, 13));
    }

    // Shift and a click sends what a drag to the other side sends, both ways and for each kind of stack; a click alone sends nothing.
    [Theory]
    [InlineData(Spots.BoxFirst, 9)]
    [InlineData(InBox, 9)]
    [InlineData(PacksInBox, 9)]
    [InlineData(0, InBox)]
    [InlineData(2, InBox)]
    [InlineData(3, InBox)]
    public void ShiftAndAClickSendsWhatADragSends(int from, int to)
    {
        var (dragged, clicked, plain) = (new Window(Open), new Window(Open), new Window(Open));
        dragged.Drag(from, to);
        clicked.Click(from, StackKeys.Shift);
        plain.Click(from);
        plain.Click(from, StackKeys.Ctrl);
        Assert.NotEmpty(clicked.Sent);
        Assert.Equal(dragged.Sent, clicked.Sent);
        Assert.Null(clicked.Hand.Held);
        Assert.Empty(plain.Sent);

        // Down with Shift and up on another square of its own side is a drag in the bag and no click.
        var within = new Window(Open);
        within.Press(0, StackKeys.Shift);
        within.Up(9);
        Assert.Equal(DropDoes.MovesInBag, within.Dropped.Does);
        Assert.Empty(within.Sent);
    }

    // With a question up Shift is nothing: where Confirm is it answers what a click there does and no more, and nothing behind it goes over.
    [Fact]
    public void ShiftSaysNothingToAQuestion()
    {
        var window = Asked(Open);
        window.Click(Spots.Confirm, StackKeys.Shift);
        Assert.Equal((1, 0, 0), (window.Hand.Asked, window.Threw.Count, window.Sent.Count));
        window.Wait(1_000);
        window.Click(0, StackKeys.Shift);
        window.Click(Spots.TakeAll, StackKeys.Shift);
        Assert.Equal((1, 0, 0), (window.Hand.Asked, window.Threw.Count, window.Sent.Count));
        window.Click(Spots.Decline, StackKeys.Shift);
        Assert.Equal((null, 0, 0), (window.Hand.Asked, window.Threw.Count, window.Sent.Count));
    }

    // By weight: 600 fit beside the torch, 624 beside the breaching tool, 475 beside both. In the fourth row the torch has no room; in the last it
    // just fits, and then no ore does.
    [Theory]
    [InlineData(false, 0, true, 600, true)]
    [InlineData(true, 0, true, 475, true)]
    [InlineData(true, 0, false, 624, false)]
    [InlineData(true, 600, true, 24, false)]
    [InlineData(false, 600, true, 0, true)]
    public void TakeAllTakesTheThingsAndThenOreToTheBrim(bool hasTool, int ore, bool torchThere, int takes, bool takesTorch)
    {
        var sees = Open with
        {
            PlayerId = 1,
            Carried = hasTool ? [new(Tool, GearThings.TestTool, GearPlace.None)] : [],
            Ore = ore,
            Beside = torchThere ? Told(1_000, (Lying, GearThings.CuttingTorch, 0)) : Told(1_000),
        };

        // The ore is first on the way: with a thing before it, it would be refused. And a press for 0 would mean all of it.
        List<BesidePress> sends = [];
        if (takes > 0)
        {
            sends.Add(Out(ore: takes));
        }

        if (takesTorch)
        {
            sends.Add(Out(Lying));
        }

        Assert.Equal(sends, GuiMatch.ToTakeAll(sees));
        Assert.True(GuiMatch.StateOf(sees).Beside!.TakesAll);
        Assert.Equal(RestStays.None, GuiMatch.StateOf(sees).Beside!.Stays);
        var window = new Window(sees);
        Assert.Equal((Spots.TakeAll, "Take all", string.Empty, string.Empty, GuiDo.None), Assert.Single(window.Shown, i => i.Slot == Spots.TakeAll) is var b ? (b.Slot, b.Title, b.Key, b.Action, b.Does) : default);
        window.Click(Spots.TakeAll);
        Assert.Equal(sends, window.Sent);
    }

    // Things alone, by id whatever order they are told in; and a pile of which only some go.
    [Fact]
    public void WithNoOreThereOnlyThingsAreSent()
    {
        var things = Open with { Ore = 0, Beside = Told(0, (LyingPackB, CellThings.Pack, 1_000), (Lying, GearThings.CuttingTorch, 0), (LyingPackA, CellThings.Pack, 500)) };
        Assert.Equal([Out(Lying), Out(LyingPackA), Out(LyingPackB)], GuiMatch.ToTakeAll(things));
        Assert.Equal([Out(LyingPackA)], GuiMatch.ToTakeAll(things with { Carried = [], Ore = 725 }));
    }

    // Two of one's own go along and no third, by the reckoning for a backpack: the first two by id, or one where one is carried.
    [Fact]
    public void TakeAllTakesOnlyTwoOfOnesOwnFromTheLocker()
    {
        var own = Locker.StockOf(1);
        var sees = Open with { PlayerId = 1, Carried = [], Ore = 0, Beside = Told(0, [.. own.Take(3).Select(t => (t.Id, t.Recipe, 0))]) };
        Assert.Equal([Out(own[0].Id), Out(own[1].Id)], GuiMatch.ToTakeAll(sees));
        var one = sees with { Carried = [new(own[0].Id, own[0].Recipe, GearPlace.Tool)], Beside = Told(0, [.. own.Skip(1).Take(2).Select(t => (t.Id, t.Recipe, 0))]) };
        Assert.Equal([Out(own[1].Id)], GuiMatch.ToTakeAll(one));
    }

    [Theory]
    [InlineData(475, 25, false, RestStays.TooHeavy, "too heavy")]
    [InlineData(0, 0, true, RestStays.Along, "only two things go with you")]
    [InlineData(475, 25, true, RestStays.TooHeavy | RestStays.Along, "too heavy|only two things go with you")]
    public void WhereTakeAllStoodItSaysWhyTheRestStays(int ore, int inside, bool packThere, RestStays stays, string says)
    {
        var own = Locker.StockOf(1);
        var sees = Open with
        {
            PlayerId = 1,
            Carried = [.. own.Take(2).Select(t => new ThingCarried(t.Id, t.Recipe, GearPlace.None))],
            Ore = ore,
            Beside = packThere ? Told(inside, (own[2].Id, own[2].Recipe, 0)) : Told(inside),
        };

        var state = GuiMatch.StateOf(sees);
        Assert.Empty(GuiMatch.ToTakeAll(sees));
        Assert.Equal((false, stays), (state.Beside!.TakesAll, state.Beside.Stays));
        Assert.Equal(says.Split('|'), Assert.Single(GuiNow.Of(state, Learned.Nothing, false), i => i.Title == GuiWords.TheSilo).Facts);
        Assert.DoesNotContain(GuiNow.Of(state, Learned.Nothing, false), i => i.Slot == Spots.TakeAll);
    }

    [Fact]
    public void WhereNothingWouldMoveThereIsNoTakeAll()
    {
        static (RestStays? Stays, IReadOnlyList<string>? Facts) At(ClientSees sees)
        {
            var state = GuiMatch.StateOf(sees);
            var shown = GuiNow.Of(state, Learned.Nothing, false);
            Assert.Empty(GuiMatch.ToTakeAll(sees));
            Assert.DoesNotContain(shown, i => i.Slot == Spots.TakeAll);
            return (state.Beside?.Stays, shown.SingleOrDefault(i => i.Title == GuiWords.TheSilo)?.Facts);
        }

        var full = At(Open with { Carried = [], Ore = 750 });
        Assert.Equal((RestStays.TooHeavy, "too heavy"), (full.Stays, Assert.Single(full.Facts!)));
        var empty = At(Open with { Beside = Told(0) });
        Assert.Equal(RestStays.None, empty.Stays);
        Assert.Empty(empty.Facts!);
        Assert.Equal((null, null), At(Shut));

        var small = new CrateRecipe(100, 100, 100, 6, 300, 1);
        var noSlot = At(Open with { Carried = [.. Enumerable.Range(40, 14).Select(id => new ThingCarried(id, small, GearPlace.None))], Ore = 500 });
        Assert.Equal((RestStays.NoSlot, "no free slot"), (noSlot.Stays, Assert.Single(noSlot.Facts!)));
    }

    // While something of one's own is on its way the button is away, so that a double click takes once, and why the rest stays is not said yet: the
    // bag that is known has not what comes, and the reason could be another when it has landed.
    [Fact]
    public void WhileSomethingIsOnItsWayThereIsNeitherButtonNorReason()
    {
        foreach (var sees in new[] { Open, Open with { Carried = [], Ore = 750 } })
        {
            var state = GuiMatch.StateOf(sees with { IsCrossing = true });
            Assert.Empty(GuiMatch.ToTakeAll(sees with { IsCrossing = true }));
            Assert.Equal((false, RestStays.None), (state.Beside!.TakesAll, state.Beside.Stays));
            Assert.Empty(Assert.Single(GuiNow.Of(state, Learned.Nothing, false), i => i.Title == GuiWords.TheSilo).Facts);
        }

        var window = new Window(Open);
        window.Click(Spots.TakeAll);
        window.Click(Spots.TakeAll);
        Assert.Equal([Out(ore: 25), Out(Lying), Out(LyingPackA), Out(LyingPackB)], window.Sent);
    }

    // Fourteen small things, and a torch and 1000 ore there: 250 ore and the torch fill the last two squares. The ore lands first, and the server
    // counts the torch as in the bag; so does the word, which says the same before the torch has landed and after.
    [Fact]
    public void TheWordCountsWhatIsOnItsWay()
    {
        var small = new CrateRecipe(100, 100, 100, 6, 300, 1);
        ThingCarried[] own = [.. Enumerable.Range(40, 14).Select(id => new ThingCarried(id, small, GearPlace.None))];
        var before = Open with { Carried = own, Ore = 0, Beside = Told(1_000, (Lying, GearThings.CuttingTorch, 0)) };
        Assert.Equal([Out(ore: 250), Out(Lying)], GuiMatch.ToTakeAll(before));

        var word = new Word(WordKind.Emptied) { Emptied = new((byte)EmptiedWhat.Took, 250, OreLeft: 750, Stays: (byte)EmptiedStays.Room) };
        static string? Says(ClientSees sees) => Assert.Single(GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, false), i => i.Kind == GuiKind.Word).Why;
        var oreHasLanded = before with { Ore = 250, Word = word, IsCrossing = true, ComesOver = [GearThings.CuttingTorch] };
        var torchToo = oreHasLanded with { Carried = [.. own, new(Lying, GearThings.CuttingTorch, GearPlace.None)], Beside = Told(750), IsCrossing = false, ComesOver = [] };
        Assert.Equal(("You have no room for the rest.", "You have no room for the rest."), (Says(oreHasLanded), Says(torchToo)));
        Assert.Equal((RestStays.None, RestStays.NoSlot), (GuiMatch.StateOf(oreHasLanded).Beside!.Stays, GuiMatch.StateOf(torchToo).Beside!.Stays));

        // To one who knows the sentence it is in the word's facts, by the same count.
        Assert.Contains("no room for the rest", GuiNow.Of(GuiMatch.StateOf(oreHasLanded), GuiNow.LearnedOf(GuiMatch.StateOf(oreHasLanded)), false).Single(i => i.Kind == GuiKind.Word).Facts);
    }

    [Fact]
    public void WhatIsSentWhenItIsThrownAway()
    {
        Assert.Equal([new ThrowAway(Tool)], GuiMatch.ToThrow(Shut, 0));
        Assert.Equal([new ThrowAway(PackA), new(PackB)], GuiMatch.ToThrow(Open, 2));
        Assert.Equal([new ThrowAway(0, 60)], GuiMatch.ToThrow(Open, 3));
        Assert.Equal([new ThrowAway(0, 250)], GuiMatch.ToThrow(TwoSquaresOfOre, 1));
        Assert.Equal([new ThrowAway(0, 60)], GuiMatch.ToThrow(TwoSquaresOfOre, 2));
        Assert.Empty(GuiMatch.ToThrow(Open, InBox));
        Assert.Empty(GuiMatch.ToThrow(Open, Spots.BoxFirst));
        Assert.Empty(GuiMatch.ToThrow(Open, 8));
    }

    // The server does not throw away the cell that the lamp draws from: of a pile the question is of the others, and only they are sent. Over to
    // the silo it goes as before.
    [Fact]
    public void TheLampsCellIsNotAmongWhatIsAskedAboutAndSent()
    {
        ClientSees sees = FivePacks with { LampThingId = 33 };
        var window = new Window(sees);
        window.Press(1);
        Assert.Contains(window.Shown, i => i.Slot == Spots.Throw);
        window.Up(Spots.Throw);
        Assert.Equal(["4 cell packs, 1.20 kWh"], window.Question.Facts);
        var left = Backpack.WeightG([Packed.Of(GearThings.TestTool), Packed.Of(CellThings.Pack)], sees.Ore);
        Assert.Equal((float)left / Backpack.MaxWeightG, window.Shown.Single(i => i.Key == "B").Rest!.Value, 0.0001f);
        window.Wait(1_000);
        window.Click(Spots.Confirm);
        Assert.Equal([new ThrowAway(31), new(32), new(34), new(35)], window.Threw);

        Assert.Equal(["5 cell packs, 1.50 kWh"], Asked(FivePacks).Question.Facts);
        Assert.Equal(5, GuiMatch.ToCross(sees, 1).Count);
    }

    [Fact]
    public void TheLampsCellAloneIsNotOfferedToThrowAway()
    {
        var lit = Open with { LampThingId = Cassette };
        var window = new Window(lit);
        window.Press(1);
        Assert.DoesNotContain(window.Shown, i => i.Slot == Spots.Throw);
        window.Up(Spots.Throw);
        Assert.Equal(DropDoes.Nothing, window.Dropped.Does);
        Assert.Null(window.Hand.Asked);
        Assert.Empty(GuiMatch.ToThrow(lit, 1));
        Assert.Equal(DropDoes.Crosses, BagDrop.Of(lit, 1, InBox).Does);
        Assert.Equal(DropDoes.AsksToThrow, BagDrop.Of(lit, 0, Spots.Throw).Does);
        Assert.Equal(DropDoes.AsksToThrow, BagDrop.Of(Open, 1, Spots.Throw).Does);
    }

    // The yes is for just what the question named: a lamp that is lit, put out or goes over to another cell makes another question of it. That
    // the lamp draws, and that it goes over between cells elsewhere, does not.
    [Fact]
    public void WhenTheLampTakesAnotherCellNothingIsAskedAnyMore()
    {
        var lit = FivePacks with { LampThingId = 33 };
        foreach (var (before, after) in new[] { (FivePacks, lit), (lit, FivePacks), (lit, lit with { LampThingId = 34 }) })
        {
            var window = Asked(before);
            Assert.Equal(1, window.Hand.Asked);
            window.News(after);
            Assert.Null(window.Hand.Asked);
        }

        var alone = new Window(Open);
        alone.Drag(1, Spots.Throw);
        alone.News(Open with { LampThingId = Cassette });
        Assert.Null(alone.Hand.Asked);

        var draws = Asked(lit);
        draws.News(lit with { Carried = [.. lit.Carried.Select(c => c.Id == 33 ? c with { ChargeWh = 299 } : c)] });
        Assert.Equal(1, draws.Hand.Asked);
        Assert.Equal(["4 cell packs, 1.20 kWh"], draws.Question.Facts);

        var elsewhere = new Window(Open with { LampThingId = Cassette });
        elsewhere.Drag(2, Spots.Throw);
        elsewhere.News(Open with { LampThingId = 0 });
        Assert.Equal(2, elsewhere.Hand.Asked);

        // What is held is held on: it may be on its way somewhere else.
        var held = new Window(Open);
        held.Press(1);
        held.News(Open with { LampThingId = Cassette });
        Assert.Equal(1, held.Hand.Held);
    }

    // The tool in 0, 250 ore in 1 and 60 in 2.
    private static ClientSees TwoSquaresOfOre => Open with { Ore = 310, Carried = [Open.Carried[0]] };

    // The tool in 0 and a pile of five packs of 300 Wh in 1.
    private static ClientSees FivePacks => Open with { Carried = [Open.Carried[0], .. Enumerable.Range(31, 5).Select(id => new ThingCarried(id, CellThings.Pack, GearPlace.None, 300))], Beside = Told(25) };

    private static BesidePress In(int thing = 0, int ore = 0) => new((byte)BesideDo.In, (byte)BesideKind.Silo, 0, thing, ore);

    private static BesidePress Out(int thing = 0, int ore = 0) => new((byte)BesideDo.Out, (byte)BesideKind.Silo, 0, thing, ore);

    private static Window Asked(ClientSees sees)
    {
        var window = new Window(sees);
        window.Drag(1, Spots.Throw);
        return window;
    }

    internal static BesideNow Told(int ore, params (int Id, CrateRecipe Recipe, int Wh)[] things) =>
        new((byte)BesideKind.Silo, 0, [.. things.Select(t => new ThingSeen(t.Id, 0, 0, CrateRecipeWire.Of(t.Recipe)))], ore, [.. things.Select(t => t.Wh)]);

    // The mouse and the keys against the screen, as a window has them: once a frame what is known, what is shown, what E does.
    private sealed class Window
    {
        private readonly EKey e = new();
        private bool isDown;

        public Window(ClientSees sees)
        {
            Sees = sees;
            Frame();
        }

        public BagHand Hand { get; } = new();

        public ClientSees Sees { get; private set; }

        public IReadOnlyList<GuiItem> Shown { get; private set; } = [];

        public GuiItem Question => Assert.Single(Shown, i => i.Does == GuiDo.ThrowAway);

        public BagDrop Dropped { get; private set; }

        public List<GuiDo> Did { get; } = [];

        public List<ThrowAway> Threw { get; } = [];

        public List<BesidePress> Sent { get; } = [];

        public void News(ClientSees sees)
        {
            Sees = sees with { NowMs = Sees.NowMs, BesideAtMs = Sees.NowMs, ChosenSlot = Sees.ChosenSlot };
            Frame();
        }

        public void Point(int? at)
        {
            Sees = Sees with { ChosenSlot = GuiMatch.Choose(Sees, Hand.Chooses(at)) };
            Frame();
        }

        public void Press(int? at, StackKeys with = StackKeys.None)
        {
            Hand.Shows(at);
            Hand.Down(at, Sees.NowMs, true, with);
            Point(at);
        }

        public void Click(int? at, StackKeys with = StackKeys.None)
        {
            Press(at, with);
            Wait(50);
            Up(at);
        }

        public void Drag(int from, int to)
        {
            Press(from);
            Wait(100);
            Up(to);
        }

        public void Up(int? to)
        {
            var (clicked, square, dragged) = (Hand.Clicked(to), Hand.ClickedSquare(to), Hand.Up(to));
            if (Spots.AnswerOf(clicked) is { } answer)
            {
                if (answer == BoxAnswer.Confirm && Hand.Asked is { } asked)
                {
                    Threw.AddRange(GuiMatch.ToThrow(Sees, asked));
                }

                Hand.LetGo();
            }
            else if (clicked == Spots.TakeAll)
            {
                Sent.AddRange(GuiMatch.ToTakeAll(Sees));
                Sees = Sees with { IsCrossing = true };
            }
            else if (square is { } on && StackPress.Of(Sees, on.Spot, on.With) == StackDo.Crosses)
            {
                Sent.AddRange(GuiMatch.ToCross(Sees, on.Spot));
            }
            else if (dragged is { } drag)
            {
                Dropped = BagDrop.Of(Sees, drag.From, drag.To);
                if (Dropped.Does == DropDoes.AsksToThrow)
                {
                    Hand.Asks(drag.From, Sees, Sees.NowMs);
                }
                else if (Dropped.Does == DropDoes.Crosses)
                {
                    Sent.AddRange(GuiMatch.ToCross(Sees, drag.From));
                }
            }

            Frame();
        }

        public void Wheel()
        {
            Assert.Equal(WheelDo.Keep, GuiKeys.Wheel(Shown));
            Frame();
        }

        // The button goes down beside the windows, where the hand is not asked.
        public void Turn()
        {
            var mouse = new MouseHand();
            mouse.Down(MouseSide.Left, onWindow: false, Sees.NowMs);
            Assert.Equal(MouseDoes.Looks, mouse.Move(200, 0, Sees.NowMs));
            Frame();
        }

        public void Esc()
        {
            switch (GuiKeys.Esc(false, Hand.Held is not null, Hand.Asked is not null, GuiMatch.IsBesideOpen(Sees), false, Sees.BagOpen, false))
            {
                case EscDoes.LetsGo or EscDoes.Declines:
                    Hand.LetGo();
                    break;
                case EscDoes.ShutsBeside:
                    Sees = Sees with { Beside = null };
                    break;
                case EscDoes.ShutsBag:
                    B();
                    break;
            }

            Frame();
        }

        // 1, 2 and 3 are the shot's and the abilities', and with the tool in hand each of them would do something. All eight are the rows' of
        // an open locker, and each would move a thing there: it is not open with the bag, and nothing that is shown has a number for its key.
        public void Number(int number)
        {
            var (one, two, three) = (number == 1, number == 2, number == 3);
            Assert.Equal(number <= 3, new NumberKeys().Look(one, two, three, true, Shown, Sees.NowMs) != default);
            Assert.NotNull(OutpostText.LockerPress([.. Enumerable.Range(1, 8).Select(id => new LockerRow(id, ThingKind.Pack, false))], number));
            Assert.False(Sees.RowsOpen);
            Assert.DoesNotContain(Shown, i => i.Key == number.ToString(CultureInfo.InvariantCulture));
            Frame();
        }

        public void B()
        {
            Sees = Sees with { BagOpen = GuiKeys.Bag(true, Sees.BagOpen, false).Open };
            Hand.LetGo();
            Frame();
        }

        public void F1()
        {
            Hand.LetGo();
            Frame();
        }

        public void Wait(long ms)
        {
            Sees = Sees with { NowMs = Sees.NowMs + ms, BesideAtMs = Sees.NowMs + ms };
            Frame();
        }

        public void Tap()
        {
            Key(true);
            Wait(50);
            Key(false);
        }

        public void Key(bool down)
        {
            isDown = down;
            Frame();
        }

        private void Frame()
        {
            Hand.Look(Sees);
            Sees = Sees with { HeldSpot = Hand.Held, AskedSpot = Hand.Asked };
            var state = GuiMatch.StateOf(Sees);
            Shown = GuiNow.Of(state, Learned.Nothing, false);
            if (e.Look(isDown, Shown, state, Sees.NowMs) is var does and not GuiDo.None)
            {
                Did.Add(does);
            }
        }
    }
}

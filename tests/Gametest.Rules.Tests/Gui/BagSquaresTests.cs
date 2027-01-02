using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// Where the squares of the open bag are: what the mouse points at, and when they have moved under it.
public class BagSquaresTests
{
    // As at 1920 x 1080: eight in a row, 1022 wide with the last line beside them.
    private static readonly BagSquares Eight = Of(1024, last: 0);

    [Theory]
    [InlineData(1024, 0, 8, 16, 2)]
    [InlineData(960, 15, 8, 16, 2)]
    [InlineData(959, 15, 4, 16, 4)]
    [InlineData(1024, 17, 8, 18, 3)]
    [InlineData(702, 17, 4, 18, 5)]
    public void SixteenInTwoRowsOrFourAndTheOnesTooManyAfterThem(float width, int last, int inRow, int count, int rows)
    {
        var squares = Of(width, last);
        Assert.Equal((inRow, count, rows), (squares.InRow, squares.Count, squares.Rows));
        Assert.Equal(count, Enumerable.Range(0, rows).Sum(squares.CountIn));
        Assert.Equal(0, squares.CountIn(rows));
        Assert.Equal(173 + width - 2, squares.Edge(inRow));
    }

    // No pixel between two squares is nobody's, and none is two's.
    [Theory]
    [InlineData(1024, 15)]
    [InlineData(1024, 17)]
    [InlineData(702, 17)]
    public void EveryPixelIsOneSquaresAndTheirsAlone(float width, int last)
    {
        var squares = Of(width, last);
        for (var slot = 0; slot < squares.Count; slot++)
        {
            var (left, top, right, bottom) = squares.Of(slot);
            Assert.Equal((slot, slot), (squares.SlotAt(left, top), squares.SlotAt(right - 1, bottom - 1)));
            Assert.NotEqual(slot, squares.SlotAt(right, top));
            Assert.NotEqual(slot, squares.SlotAt(left, bottom));
        }

        Assert.Null(squares.SlotAt(squares.Left - 1, squares.Top));
        Assert.Null(squares.SlotAt(squares.Left, squares.Top - 1));
        Assert.Null(squares.SlotAt(squares.Edge(squares.InRow), squares.Top));
        Assert.Null(squares.SlotAt(squares.Left, squares.Top + (squares.Rows * squares.High)));
    }

    // Beside the two that are too many there is nothing to point at.
    [Fact]
    public void BesideAShortLastRowThereIsNoSquare()
    {
        var squares = Of(1024, last: 17);
        var y = squares.Bottom - 1;
        Assert.Null(squares.SlotAt(squares.Edge(2), y));
        Assert.Null(squares.SlotAt(squares.Edge(squares.InRow) - 1, y));
        Assert.Equal(17, squares.SlotAt(squares.Edge(2) - 1, y));
    }

    // With the silo open: every heading, line and square in a place of its own, inside the window, also when what is said at the top
    // pushes it all down, and with more in the bag than the law lets in.
    [Theory]
    [InlineData(1152, 648, 0, 15, 15, true)]
    [InlineData(1152, 648, 95, 15, 15, true)]
    [InlineData(1152, 648, 40, 17, 15, true)]
    [InlineData(960, 1080, 0, 15, 15, false)]
    [InlineData(960, 1080, 95, 15, 15, false)]
    [InlineData(960, 1040, 95, 15, 15, false)]
    [InlineData(960, 1080, 0, 17, 15, false)]
    [InlineData(1920, 1080, 150, 15, 15, true)]
    public void NothingLiesOnAnotherWithTheSiloOpen(int wide, int high, float news, int last, int boxLast, bool besideEachOther)
    {
        var room = RoomIn(wide, high, news);
        var places = BagPlaces.WithBox(room, last, boxLast, throws: true);
        var (bag, box, line) = (places.Bag, places.Box!, places.Throw!);

        Assert.Equal((4, 4), (bag.InRow, box.InRow));
        Assert.Equal(besideEachOther, box.Left > bag.Left);
        (string What, float Left, float Top, float Right, float Bottom)[] all =
        [
            ("the bag's heading", bag.Left, places.BagHead, bag.Left + bag.Width, places.BagHead + room.Heading),
            ("what it weighs", bag.Left, places.BagHead + room.Heading, bag.Left + bag.Width, bag.Top),
            ("the bag", bag.Left, bag.Top, bag.Edge(4) + room.Line, bag.Bottom + room.Line),
            ("the silo's heading", box.Left, places.BoxHead, box.Left + box.Width, places.BoxHead + room.Heading),
            ("the silo", box.Left, box.Top, box.Edge(4) + room.Line, box.Bottom + room.Line),
            ("the chosen", room.Left, places.Under, room.Left + room.Width, places.Under + room.Row),
            ("throw away", line.Left, line.Top, line.Left + line.Width, line.Top + line.High),
        ];
        foreach (var (a, i) in all.Select((a, i) => (a, i)))
        {
            Assert.True(a.Left >= room.Left && a.Right <= room.Left + room.Width && a.Top >= room.Top && a.Bottom <= room.Bottom, $"{a} is outside {room}");
            Assert.All(all.Skip(i + 1), b => Assert.False(a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom, $"{a} lies on {b}"));
        }

        // Two holders and not one: there is air between them, and more than between a square and the next.
        Assert.True(besideEachOther ? box.Left - bag.Edge(4) >= room.Gap : places.BagHead - box.Bottom >= room.Gap);
        Assert.InRange(bag.High, room.HighAtLeast, room.High);
        Assert.Equal(bag.High, box.High);
        Assert.InRange(bag.Width / 4, room.WideAtLeast - 1, room.Width / 4);
    }

    // Where there is no room for all of it the names are still read, and it goes on below.
    [Fact]
    public void ASquareIsNeverLowerThanItsName()
    {
        var room = RoomIn(960, 1040, 400);
        Assert.Equal(room.HighAtLeast, BagPlaces.WithBox(room, 15, 15, throws: false).Bag.High);
    }

    // A press there is the window's: it lifts nothing, and turns nothing either.
    [Theory]
    [InlineData(1152, 648, false)]
    [InlineData(1152, 648, true)]
    [InlineData(960, 1080, false)]
    [InlineData(960, 1080, true)]
    public void AWindowCoversItsHeadingsAndTheAirBetween(int wide, int high, bool withSilo)
    {
        var room = RoomIn(wide, high, 0);
        var places = OpenIn(room, withSilo, throws: true);
        var (bag, line) = (places.Bag, places.Throw!);
        List<(string What, float X, float Y)> all =
        [
            ("the bag's heading", bag.Left, places.BagHead), ("what it weighs", bag.Left + (bag.Width / 2), places.BagHead + room.Heading), ("the first square", bag.Left, bag.Top),
            ("the last line of the last row", bag.Left + bag.Width, bag.Bottom), ("the chosen one", room.Left, places.Under), ("its end", room.Left + (room.Width / 2), places.Under + room.Row - 1),
            ("the air over the line that throws away", line.Left, line.Top - 1), ("that line", line.Left, line.Top), ("its end", line.Left + line.Width - 1, line.Top + line.High - 1),
        ];
        if (places.Box is { } box)
        {
            all.AddRange([("the silo's heading", box.Left, places.BoxHead), ("the silo", box.Left, box.Top), ("its last square", box.Edge(4) - 1, box.Bottom - 1)]);
            all.Add(box.Left > bag.Left ? ("the air between the two", bag.Edge(4) + (room.Gap / 2), bag.Top + bag.High) : ("the air between the two", bag.Left + 5, places.BagHead - (room.Gap / 2)));
        }

        Assert.All(all, p => Assert.True(places.Covers(p.X, p.Y), $"{p} is the world's"));

        // While nothing is held its line is not there, and what is under the chosen one is the world.
        var free = OpenIn(room, withSilo, throws: false);
        Assert.True(free.Covers(room.Left, free.Under + room.Row - 1));
        Assert.False(free.Covers(line.Left, line.Top));
    }

    [Theory]
    [InlineData(1152, 648, false)]
    [InlineData(1152, 648, true)]
    [InlineData(960, 1080, false)]
    [InlineData(960, 1080, true)]
    public void BesideAWindowIsTheWorld(int wide, int high, bool withSilo)
    {
        var room = RoomIn(wide, high, 0);
        foreach (var places in new[] { OpenIn(room, withSilo, throws: false), OpenIn(room, withSilo, throws: true) })
        {
            var right = places.Box is { } box ? Math.Max(places.Bag.Left + places.Bag.Width, box.Left + box.Width) + room.Line : places.Bag.Left + places.Bag.Width + room.Line;
            var (top, bottom) = (room.Top, places.Throw is { } line ? line.Top + line.High : places.Under + room.Row);
            foreach (var y in new[] { top, (top + bottom) / 2, bottom - 1 })
            {
                Assert.True(places.Covers(room.Left, y));
                Assert.False(places.Covers(room.Left - 1, y));
                Assert.True(places.Covers(right - 1, y));
                Assert.False(places.Covers(right, y));
            }

            foreach (var x in new[] { room.Left, (room.Left + right) / 2, right - 1 })
            {
                Assert.True(places.Covers(x, top));
                Assert.False(places.Covers(x, top - 1));
                Assert.True(places.Covers(x, bottom - 1));
                Assert.False(places.Covers(x, bottom));
            }
        }
    }

    // What is said under the squares is the window's too, and a press on it turns no view; and nothing under the pointer has moved when it comes.
    [Fact]
    public void TheWordsUnderTheBagAreTheWindows()
    {
        var places = OpenIn(RoomIn(1920, 1080, 0), withSilo: true, throws: false);
        var said = places with { WordsEnd = places.UnderEnds + 60 };
        Assert.False(places.Covers(places.Bag.Left, places.UnderEnds + 59));
        Assert.True(said.Covers(places.Bag.Left, places.UnderEnds + 59));
        Assert.False(said.Covers(places.Bag.Left, places.UnderEnds + 60));
        Assert.True((places with { WordsEnd = places.UnderEnds - 60 }).Covers(places.Bag.Left, places.UnderEnds - 1));
        Assert.False(BagPlaces.HaveMoved(places, said));
        Assert.False(BagPlaces.HaveMoved(said, places));
    }

    // Take all ends where the box's squares do, in its heading and on no square. It comes and goes under a pointer without anything moving, and
    // behind a question it is not reached.
    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1152, 648)]
    [InlineData(960, 1080)]
    public void TakeAllIsInTheBoxsHeading(int wide, int high)
    {
        var room = RoomIn(wide, high, 0);
        var button = room.Heading - MathF.Round(19 * room.Heading / 71);
        var places = OpenIn(room, withSilo: true, throws: true);
        var with = places.WithTakeAll(3 * button, button);
        var line = with.TakeAll!;
        Assert.Equal((places.Box!.Left + places.Box.Width, places.BoxHead), (line.Left + line.Width, line.Top));
        Assert.True(line.Top + line.High <= places.Box.Top);
        var (x, y) = Middle(with, Spots.TakeAll);
        Assert.Equal((Spots.TakeAll, null), (with.SpotAt(x, y), places.SpotAt(x, y)));
        Assert.True(with.Covers(x, y));
        Assert.False(BagPlaces.HaveMoved(places, with));
        Assert.False(BagPlaces.HaveMoved(with, places));

        Assert.Null(with.Asking(room, room.Width / 2, 3.5f * button, room.Gap / 2, new(2 * button, 1.8f * button, button), room.Gap).SpotAt(x, y));
        Assert.Throws<ArgumentOutOfRangeException>(() => places.Of(Spots.TakeAll));
        Assert.Null(OpenIn(room, withSilo: false, throws: true).WithTakeAll(3 * button, button).TakeAll);
    }

    // The question stands in the middle of the squares and on no heading; its two buttons are in it, apart, and not where a thing is let go to be thrown away.
    // While it stands nothing else is pointed at, and a pointer that stood still is on neither button.
    [Theory]
    [InlineData(1920, 1080, true)]
    [InlineData(1920, 1080, false)]
    [InlineData(1152, 648, true)]
    [InlineData(1152, 648, false)]
    [InlineData(960, 1080, true)]
    [InlineData(960, 1080, false)]
    public void TheQuestionStandsInTheMiddle(int wide, int high, bool withSilo)
    {
        var room = RoomIn(wide, high, 0);
        var before = OpenIn(room, withSilo, throws: true);
        var button = room.Heading - MathF.Round(19 * room.Heading / 71);
        var (boxWide, boxHigh) = (room.Width / 2, 3.5f * button);
        var places = (before with { Throw = null }).Asking(room, boxWide, boxHigh, room.Gap / 2, new(2 * button, 1.8f * button, button), room.Gap);
        var (box, confirm, decline) = places.Asks!;

        Assert.Equal((boxWide, boxHigh), (box.Width, box.High));
        Assert.InRange(box.Left + (box.Width / 2) - ((room.Left + places.Right - room.Line) / 2), -1, 1);
        Assert.InRange(box.Top, places.Bag.Top, places.UnderEnds - box.High);
        Assert.True(places.Box is not { } silo || silo.Top == places.Bag.Top || box.Top > places.BagHead + room.Heading, "over the bag's heading");
        Assert.Equal((2 * button, 1.8f * button, button, button), (confirm.Width, decline.Width, confirm.High, decline.High));
        Assert.True(confirm.Left >= box.Left + (room.Gap / 2) && decline.Left + decline.Width <= box.Left + box.Width - (room.Gap / 2));
        Assert.Equal(room.Gap, decline.Left - (confirm.Left + confirm.Width));
        Assert.InRange(confirm.Top + confirm.High, box.Top, box.Top + box.High - (room.Gap / 2));
        Assert.True(before.Throw!.Top >= box.Top + box.High);

        Assert.Equal((Spots.Confirm, Spots.Decline), (places.SpotAt(confirm.Left, confirm.Top), places.SpotAt(decline.Left + decline.Width - 1, decline.Top + button - 1)));
        foreach (var spot in Enumerable.Range(0, 16).Concat(withSilo ? [Spots.BoxFirst, Spots.BoxFirst - 9] : []))
        {
            Assert.True(places.SpotAt(Middle(before, spot).X, Middle(before, spot).Y) is null or Spots.Confirm or Spots.Decline);
        }

        Assert.Null(places.SpotAt(confirm.Left + confirm.Width + 1, confirm.Top));
        Assert.Equal((confirm.Left, confirm.Top, confirm.Left + confirm.Width, confirm.Top + button), places.Of(Spots.Confirm));
        Assert.Equal(decline.Left, places.Of(Spots.Decline).Left);
        Assert.Throws<ArgumentOutOfRangeException>(() => before.Of(Spots.Confirm));
        Assert.True(places.Covers(box.Left, box.Top) && places.Covers(box.Left + box.Width - 1, box.Top + box.High - 1));
        Assert.True(BagPlaces.HaveMoved(before, places));
        Assert.True(BagPlaces.HaveMoved(places, before));
        Assert.False(BagPlaces.HaveMoved(places, places with { }));
    }

    // The window that asks how many lies inside what the bag covers and over the squares, and its places are in it and apart. While it stands they alone are pointed
    // at, but for the number, which is only read; and the slider's own two ends are its least and its most.
    [Theory]
    [InlineData(1920, 1080, true)]
    [InlineData(1280, 800, true)]
    [InlineData(1280, 720, true)]
    [InlineData(1152, 648, true)]
    [InlineData(960, 1080, true)]
    [InlineData(1152, 648, false)]
    public void TheWindowThatAsksHowManyLiesOverTheSquares(int wide, int high, bool withSilo)
    {
        var room = RoomIn(wide, high, 0);
        var before = OpenIn(room, withSilo, throws: false);
        var button = room.Heading - MathF.Round(19 * room.Heading / 71);
        var edge = MathF.Round(room.Gap / 2);
        var (boxWide, boxHigh) = (MathF.Round(room.Width / 2), MathF.Round((4.1f * button) + edge));
        var places = before.Splitting(room, boxWide, boxHigh, edge, new(1.4f * button, 2 * button, button), 2 * button, room.Gap);
        var (box, slider, number, ok, cancel) = places.Splits!;

        Assert.Equal((boxWide, boxHigh), (box.Width, box.High));
        Assert.InRange(box.Left + (box.Width / 2) - ((room.Left + places.Right - room.Line) / 2), -1, 1);
        Assert.InRange(box.Top, places.Bag.Top, places.UnderEnds - box.High);
        foreach (var (x, y) in new[] { (box.Left, box.Top), (box.Left + box.Width - 1, box.Top), (box.Left, box.Top + box.High - 1), (box.Left + box.Width - 1, box.Top + box.High - 1) })
        {
            Assert.True(before.Covers(x, y), $"({x}, {y}) is beside the bag");
        }

        BagLine[] four = [slider, number, ok, cancel];
        Assert.All(four, p => Assert.True(p.Left >= box.Left + edge && p.Left + p.Width <= box.Left + box.Width - edge && p.Top >= box.Top + edge && p.Top + p.High <= box.Top + box.High - edge, $"{p} is not in {box}"));
        for (var i = 0; i < four.Length; i++)
        {
            for (var j = i + 1; j < four.Length; j++)
            {
                var (a, b) = (four[i], four[j]);
                Assert.True(a.Left + a.Width < b.Left || b.Left + b.Width < a.Left || a.Top + a.High < b.Top || b.Top + b.High < a.Top, $"{a} touches {b}");
            }
        }

        Assert.Equal((Spots.Slider, Spots.Ok, Spots.Cancel, null), (places.SpotAt(slider.Left, slider.Top), places.SpotAt(ok.Left, ok.Top), places.SpotAt(cancel.Left, cancel.Top), places.SpotAt(number.Left, number.Top)));
        foreach (var spot in Enumerable.Range(0, 16).Concat(withSilo ? [Spots.BoxFirst, Spots.BoxFirst - 9] : []))
        {
            Assert.True(places.SpotAt(Middle(before, spot).X, Middle(before, spot).Y) is null or Spots.Slider or Spots.Ok or Spots.Cancel);
        }

        foreach (var (spot, line) in new[] { (Spots.Slider, slider), (Spots.Ok, ok), (Spots.Cancel, cancel) })
        {
            Assert.Equal((line.Left, line.Top, line.Left + line.Width, line.Top + line.High), places.Of(spot));
            Assert.Null(Spots.AnswerOf(spot));
            Assert.True(Spots.IsButton(spot));
            Assert.Throws<ArgumentOutOfRangeException>(() => { before.Of(spot); });
        }

        Assert.Equal((0f, 0f, 1f, 1f), (places.Splits!.ShareAt(slider.Left), places.Splits.ShareAt(-5_000), places.Splits.ShareAt(slider.Left + slider.Width - 1), places.Splits.ShareAt(5_000)));
        Assert.InRange(places.Splits.ShareAt(slider.Left + (slider.Width / 2)), 0.49f, 0.51f);
        Assert.True(places.Covers(box.Left, box.Top));
        Assert.True(BagPlaces.HaveMoved(before, places) && BagPlaces.HaveMoved(places, before));
        Assert.False(BagPlaces.HaveMoved(places, places with { WordsEnd = 5 }));
        Assert.Equal((-304, -305, -306), (Spots.Ok, Spots.Cancel, Spots.Slider));
    }

    private static BagPlaces OpenIn(BagRoom room, bool withSilo, bool throws) => withSilo ? BagPlaces.WithBox(room, 3, 2, throws) : BagPlaces.Alone(room, 3, throws);

    // The pointer goes where the hand puts it, and every place is where it is drawn: the squares of both sides, and the line that throws away.
    [Theory]
    [InlineData(1152, 648)]
    [InlineData(960, 1080)]
    public void EveryPlaceIsPointedAtWhereItIs(int wide, int high)
    {
        var held = BagPlaces.WithBox(RoomIn(wide, high, 0), 3, 2, throws: true);
        foreach (var spot in Enumerable.Range(0, 16).Concat(Enumerable.Range(0, 16).Select(i => Spots.BoxFirst - i)).Append(Spots.Throw))
        {
            var (left, top, right, bottom) = held.Of(spot);
            foreach (var (x, y) in new[] { (left, top), ((left + right) / 2, (top + bottom) / 2), (right - 1, bottom - 1) })
            {
                Assert.Equal(spot, held.SpotAt(x, y));
            }
        }
    }

    // Outside all of it nothing is pointed at, however near: what is let go there stays where it lay.
    [Theory]
    [InlineData(1152, 648)]
    [InlineData(960, 1080)]
    public void OutsideTheWindowsNothingIsPointedAt(int wide, int high)
    {
        var held = BagPlaces.WithBox(RoomIn(wide, high, 0), 3, 2, throws: true);
        var (_, throwY) = Middle(held, Spots.Throw);
        (float X, float Y)[] all = [(held.Bag.Left - 1, held.Bag.Top + 5), (held.Right, held.Box!.Top + 5), (held.Bag.Left - 1, throwY), (held.Bag.Left + 5, held.Throw!.Top + held.Throw.High), (-5_000, -5_000), (5_000, 5_000)];
        Assert.All(all, p => Assert.Null(held.SpotAt(p.X, p.Y)));
        Assert.All(all, p => Assert.False(held.Covers(p.X, p.Y)));
    }

    [Theory]
    [InlineData(1152, 648, true)]
    [InlineData(960, 1080, true)]
    [InlineData(960, 1080, false)]
    public void TheTargetIsThereOnlyWhileHeld(int wide, int high, bool isOpen)
    {
        BagPlaces Of(bool throws) => isOpen ? BagPlaces.WithBox(RoomIn(wide, high, 0), 3, 2, throws) : BagPlaces.Alone(RoomIn(wide, high, 0), 3, throws);
        var (held, free) = (Of(true), Of(false));
        var (x, y) = Middle(held, Spots.Throw);

        Assert.Equal(Spots.Throw, held.SpotAt(x, y));
        Assert.True(held.Throw!.Top >= held.Under + RoomIn(wide, high, 0).Row);
        Assert.Null(free.Throw);
        Assert.Null(free.SpotAt(x, y));
        Assert.Throws<ArgumentOutOfRangeException>(() => free.Of(Spots.Throw));

        // Nothing else moves for it: a drag that has begun is on what it was on.
        Assert.Equal(held with { Throw = null }, free);
        Assert.False(BagPlaces.HaveMoved(free, held));
        Assert.False(BagPlaces.HaveMoved(held, free));
    }

    // What is said at the top pushes the squares down, and in a low window they are lower too: another may be under a pointer that stood still.
    [Theory]
    [InlineData(1152, 648, 95, false)]
    [InlineData(960, 1040, 95, true)]
    [InlineData(1920, 1080, 66, false)]
    public void WhatIsSaidAtTheTopMovesTheSquares(int wide, int high, float news, bool lower)
    {
        var (before, after) = (BagPlaces.WithBox(RoomIn(wide, high, 0), 3, 2, true), BagPlaces.WithBox(RoomIn(wide, high, news), 3, 2, true));
        Assert.NotEqual(before.Box!.Top, after.Box!.Top);
        Assert.Equal(lower, after.Bag.High < before.Bag.High);
        Assert.True(BagPlaces.HaveMoved(before, after));
        Assert.True(BagPlaces.HaveMoved(after, before));
        Assert.False(BagPlaces.HaveMoved(before, before with { }));
    }

    // A countdown stands under the bag with the camera over the left shoulder: it matters more, and the squares give way before the line does.
    [Fact]
    public void WhereToThrowIsNotShownOnWhatStandsUnderTheBag()
    {
        var room = RoomIn(1152, 648, 0);
        var needs = BagPlaces.WithBox(room with { Bottom = 0 }, 3, 2, throws: false).Under + (2 * room.Row) + room.Air;
        Assert.NotNull(BagPlaces.WithBox(room with { Bottom = needs }, 3, 2, throws: true).Throw);
        Assert.Null(BagPlaces.WithBox(room with { Bottom = needs - 1 }, 3, 2, throws: true).Throw);
        var alone = BagPlaces.Alone(room, 3, throws: true);
        Assert.NotNull(alone.Throw);
        Assert.Null(BagPlaces.Alone(room with { Bottom = alone.Throw.Top + alone.Throw.High - 1 }, 3, throws: true).Throw);
    }

    // The bag opens or shuts, the silo beside it does, or one more lies there than the law lets in: the squares are others.
    [Fact]
    public void WhatOpensOrShutsMovesTheSquares()
    {
        var room = RoomIn(960, 1080, 0);
        var (open, shut) = (BagPlaces.WithBox(room, 3, 2, false), BagPlaces.Alone(room, 3, false));
        Assert.True(BagPlaces.HaveMoved(null, shut));
        Assert.True(BagPlaces.HaveMoved(shut, null));
        Assert.True(BagPlaces.HaveMoved(shut, open));
        Assert.True(BagPlaces.HaveMoved(open, shut));
        Assert.True(BagPlaces.HaveMoved(shut, BagPlaces.Alone(room, 16, false)));

        // What lies there and how much is not their place.
        Assert.False(BagPlaces.HaveMoved(shut, BagPlaces.Alone(room, 9, false)));
        Assert.False(BagPlaces.HaveMoved(null, null));
    }

    private static (float X, float Y) Middle(BagPlaces places, int spot)
    {
        var (left, top, right, bottom) = places.Of(spot);
        return ((left + right) / 2, (top + bottom) / 2);
    }

    // The sizes that client/Gui/GuiStyle.cs has in a window; that the client has these is what tools/gui-check.sh sees.
    private static BagRoom RoomIn(int wide, int high, float news)
    {
        var scale = MathF.Min(high, MathF.Sqrt(wide * high / 1.6f)) / 1080f;
        float Px(float at) => MathF.Round(at * scale);
        float Text(float at) => Math.Max(17, (int)((scale * at) + 0.01f));
        var (small, key, gap) = (MathF.Round(Text(26) * 1.28f), MathF.Round(Text(31) * 1.68f), Px(19));
        return new(Px(173), Px(150) + news, Math.Min(Px(1024), wide - (2 * Px(173))), high - Px(61))
        {
            Gap = Px(38),
            Heading = key + gap,
            Weighs = Math.Max(2, Px(5)) + gap,
            Row = key + (2 * gap),
            Air = Px(7),
            Line = Math.Max(1, Px(2)),
            WideAtLeast = Px(120),
            HighAtLeast = (2 * small) + (2 * Px(7)),
            High = Px(104),
        };
    }

    private static BagSquares Of(float width, int last) => BagSquares.In(173, 245, width, 2, 120, 104, last);
}

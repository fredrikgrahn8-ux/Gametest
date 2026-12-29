using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// Where the squares of the open bag are: what the mouse points at, and where the pointer is when they move under it.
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

    [Theory]
    [InlineData(-5_000, -5_000, 0)]
    [InlineData(5_000, -5_000, 7)]
    [InlineData(-5_000, 5_000, 8)]
    [InlineData(5_000, 5_000, 15)]
    public void ThePointerStopsAtTheOutermostSquares(float x, float y, int slot)
    {
        var (atX, atY) = Eight.Inside(x, y);
        Assert.Equal(slot, Eight.SlotAt(atX, atY));
        Assert.Equal((atX, atY), Eight.Inside(atX, atY));
    }

    // Beside the two that are too many there is nothing to point at.
    [Fact]
    public void BesideAShortLastRowThereIsNoSquare()
    {
        var squares = Of(1024, last: 17);
        var (x, y) = squares.Inside(5_000, 5_000);
        Assert.Null(squares.SlotAt(x, y));
        Assert.Equal(17, squares.SlotAt(squares.Edge(2) - 1, y));
    }

    // A notice with its explanation pushes the squares 66 pixels down, most of a square, and lets them up again when it goes.
    [Theory]
    [InlineData(66)]
    [InlineData(-66)]
    [InlineData(250)]
    public void ThePointerGoesAlongWhenTheSquaresMove(float down)
    {
        var moved = Eight with { Top = Eight.Top + down };
        for (var slot = 0; slot < Eight.Count; slot++)
        {
            var (left, top, right, bottom) = Eight.Of(slot);
            foreach (var (x, y) in new[] { (left, top), ((left + right) / 2, (top + bottom) / 2), (right - 1, bottom - 1) })
            {
                var (atX, atY) = moved.Follow(Eight, x, y);
                Assert.Equal((x, y + down), (atX, atY));
                Assert.Equal(slot, moved.SlotAt(atX, atY));
            }
        }
    }

    // The row with the ones too many goes away while the pointer is on it: it is then on the last row there is.
    [Fact]
    public void ThePointerIsNeverLeftOutsideTheSquares()
    {
        var more = Of(1024, last: 17);
        var (left, top, _, _) = more.Of(17);
        var (x, y) = Eight.Follow(more, left, top);
        Assert.Equal(9, Eight.SlotAt(x, y));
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

    private static BagPlaces OpenIn(BagRoom room, bool withSilo, bool throws) => withSilo ? BagPlaces.WithBox(room, 3, 2, throws) : BagPlaces.Alone(room, 3, throws);

    [Theory]
    [InlineData(1152, 648)]
    [InlineData(960, 1080)]
    public void ThePointerReachesTheBoxAndTheTarget(int wide, int high)
    {
        var held = BagPlaces.WithBox(RoomIn(wide, high, 0), 3, 2, throws: true);
        foreach (var spot in Enumerable.Range(0, 16).Concat(Enumerable.Range(0, 16).Select(i => Spots.BoxFirst - i)).Append(Spots.Throw))
        {
            var (left, top, right, bottom) = held.Of(spot);
            foreach (var (x, y) in new[] { (left, top), ((left + right) / 2, (top + bottom) / 2), (right - 1, bottom - 1) })
            {
                Assert.Equal((x, y), held.Reachable(x, y));
                Assert.Equal(spot, held.SpotAt(x, y));
            }
        }

        // From the tool in the bag to the silo and on to the line, three pixels at a time: what lies between holds nobody back.
        var (atX, atY) = Middle(held, 0);
        foreach (var to in new[] { Spots.BoxFirst - 5, Spots.Throw, 0 })
        {
            var (toX, toY) = Middle(held, to);
            for (var i = 0; i < 2_000 && held.SpotAt(atX, atY) != to; i++)
            {
                (atX, atY) = held.Reachable(atX + Math.Clamp(toX - atX, -3, 3), atY + Math.Clamp(toY - atY, -3, 3));
            }

            Assert.Equal(to, held.SpotAt(atX, atY));
        }

        // And never out of it all.
        Assert.Equal((held.Bag.Left, Math.Min(held.Bag.Top, held.Box!.Top)), held.Reachable(-5_000, -5_000));
        Assert.Equal(held.Throw!.Top + held.Throw.High - 1, held.Reachable(5_000, 5_000).Y);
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

        // Nothing else moves for it, and the pointer that was on it is let in again.
        Assert.Equal(held with { Throw = null }, free);
        var after = free.Follow(held, x, y)!.Value;
        Assert.True(after.Y < free.Under);
        Assert.Equal(after, free.Reachable(after.X, after.Y));
    }

    // What is said at the top takes some of a low window's height: the squares go down and are lower, and the pointer is on the one it was on.
    [Theory]
    [InlineData(1152, 648, 95, false)]
    [InlineData(960, 1040, 95, true)]
    [InlineData(1920, 1080, 66, false)]
    public void ThePointerGoesAlongOnBothSides(int wide, int high, float news, bool lower)
    {
        var (before, after) = (BagPlaces.WithBox(RoomIn(wide, high, 0), 3, 2, true), BagPlaces.WithBox(RoomIn(wide, high, news), 3, 2, true));
        Assert.NotEqual(before.Box!.Top, after.Box!.Top);
        Assert.Equal(lower, after.Bag.High < before.Bag.High);
        foreach (var spot in Enumerable.Range(0, 16).SelectMany(i => new[] { i, Spots.BoxFirst - i }).Append(Spots.Throw))
        {
            var ((x, y), bottom) = (Middle(before, spot), before.Of(spot).Bottom);
            foreach (var at in new[] { y, bottom - 2 })
            {
                var there = after.Follow(before, x, at)!.Value;
                Assert.Equal(spot, after.SpotAt(there.X, there.Y));
                var back = before.Follow(after, there.X, there.Y)!.Value;
                Assert.Equal(spot, before.SpotAt(back.X, back.Y));
            }
        }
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

    // When the silo opens or shuts the squares are others, and the pointer goes to what is chosen.
    [Fact]
    public void ThePointerDoesNotGoAlongWhenTheSiloOpensOrShuts()
    {
        var room = RoomIn(960, 1080, 0);
        var (open, shut) = (BagPlaces.WithBox(room, 3, 2, false), BagPlaces.Alone(room, 3, false));
        Assert.Null(open.Follow(shut, room.Left + 5, shut.Bag.Top + 5));
        Assert.Null(shut.Follow(open, room.Left + 5, open.Bag.Top + 5));
        Assert.NotNull(shut.Follow(shut, room.Left + 5, shut.Bag.Top + 5));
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

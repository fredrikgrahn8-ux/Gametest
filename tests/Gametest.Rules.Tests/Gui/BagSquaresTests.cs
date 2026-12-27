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

    private static BagSquares Of(float width, int last) => BagSquares.In(173, 245, width, 2, 120, 104, last);
}

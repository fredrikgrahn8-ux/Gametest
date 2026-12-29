using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// The squares move under a pointer that stands still: what slides in under it was never pointed at.
public class PointerRestsTests
{
    private static readonly BagSquares Squares = BagSquares.In(173, 245, 1024, 2, 120, 104, 0);

    private readonly PointerRests pointer = new();

    [Fact]
    public void BeforeItMovesItIsOnNothing()
    {
        Assert.Null(pointer.At);
        pointer.Shifted();
        Assert.Null(pointer.At);
    }

    [Fact]
    public void ItIsWhereItWasMoved()
    {
        pointer.Moved(12, 34);
        Assert.Equal((12f, 34f), pointer.At);
        pointer.Moved(-5, 2_000);
        Assert.Equal((-5f, 2_000f), pointer.At);
    }

    // The bag shuts and opens again with the second square where the pointer stands: a press there is on nothing, and a pixel to the side on it.
    [Fact]
    public void ASquareThatSlidInIsNotPointedAt()
    {
        var (left, top, _, _) = Squares.Of(1);
        pointer.Moved(left + 5, top + 5);
        Assert.Equal(1, Under());
        pointer.Shifted();
        Assert.Null(Under());
        pointer.Moved(left + 6, top + 5);
        Assert.Equal(1, Under());
    }

    private int? Under() => pointer.At is var (x, y) ? Squares.SlotAt(x, y) : null;
}

using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

// The mouse button in the open bag: down on one square and up on another is a move.
public class BagHandTests
{
    private readonly BagHand hand = new();

    [Fact]
    public void DownOnOneAndUpOnAnotherIsAMove()
    {
        hand.Down(2);
        Assert.Equal((2, 7), hand.Up(7));

        // The button is up: letting go once more moves nothing.
        Assert.Null(hand.Up(8));
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(2, null)]
    [InlineData(null, 7)]
    [InlineData(null, null)]
    public void AClickAndWhatIsOutsideMoveNothing(int? down, int? up)
    {
        hand.Down(down);
        Assert.Null(hand.Up(up));
    }

    // The window lost the keys, or the bag closed, with the button down.
    [Fact]
    public void AfterItWasLetGoNothingMoves()
    {
        hand.Down(2);
        hand.LetGo();
        Assert.Null(hand.Up(7));
    }
}

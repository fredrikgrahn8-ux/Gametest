using Gametest.Rules.Camera;

namespace Gametest.Rules.Tests;

public class MouseHandTests
{
    // Before a press is known for a click or a drag it does nothing, but the button is down: what the pointer is on is not said then.
    [Fact]
    public void AButtonThatIsDownIsSoFromTheFirst()
    {
        foreach (var (side, onWindow) in new[] { (MouseSide.Left, false), (MouseSide.Right, false), (MouseSide.Left, true) })
        {
            var mouse = new MouseHand();
            Assert.False(mouse.IsDown);
            mouse.Down(side, onWindow, 1_000);
            Assert.True(mouse.IsDown);
            mouse.Look(2_000);
            Assert.True(mouse.IsDown);
            mouse.Up(side, 2_010);
            Assert.False(mouse.IsDown);
            mouse.Down(side, onWindow, 3_000);
            mouse.LetGo();
            Assert.False(mouse.IsDown);
        }

        // The right one on a window does nothing at all, and with both down it is so until both are up.
        var both = new MouseHand();
        both.Down(MouseSide.Left, false, 1_000);
        both.Down(MouseSide.Right, false, 1_010);
        both.Up(MouseSide.Left, 1_020);
        Assert.True(both.IsDown);
        both.Up(MouseSide.Right, 1_030);
        Assert.False(both.IsDown);
    }

    // Long after any focus: a press at this time is an ordinary one.
    private const long T = 10_000;

    private static MouseHand Pressed(MouseSide side, bool onWindow = false)
    {
        var hand = new MouseHand();
        hand.Down(side, onWindow, T);
        return hand;
    }

    [Theory]
    [InlineData(249, 4.9f, true)]
    [InlineData(250, 0f, false)]
    [InlineData(100, 5f, false)]
    public void AShortPressThatStandsStillIsAClick(long ms, float pixels, bool click)
    {
        var hand = Pressed(MouseSide.Left);
        hand.Move(pixels, 0, T + 1);
        Assert.Equal(click, hand.Up(MouseSide.Left, T + ms));
    }

    [Theory]
    [InlineData(3f, true)]
    [InlineData(5f, false)]
    public void ATremblingHandClicks(float pixels, bool click)
    {
        var hand = Pressed(MouseSide.Left);
        for (var i = 0; i < 4; i++)
        {
            hand.Move(pixels, 0, T + 10);
            hand.Move(-pixels, 0, T + 20);
        }

        Assert.Equal(click, hand.Up(MouseSide.Left, T + 100));
    }

    [Fact]
    public void ADragBeginsFivePixelsAway()
    {
        var hand = Pressed(MouseSide.Left);
        Assert.Equal(MouseDoes.Nothing, hand.Move(0, 4, T + 1));
        Assert.Equal(MouseDoes.Looks, hand.Move(0, 1, T + 2));
        Assert.Equal(MouseDoes.Looks, hand.Does);
    }

    // The engine gives all that the mouse went since the last picture in one move: a quick one is not lost, but for its first pixels.
    [Fact]
    public void TheFirstFivePixelsTurnNothingAndWhatIsBeyondThemDoes()
    {
        var hand = Pressed(MouseSide.Right);
        hand.Move(0, 4, T + 1);
        Assert.Equal((0f, 0f), hand.TurnsBy);
        hand.Move(30, 36, T + 2);
        Assert.Equal(27, hand.TurnsBy.X, 3);
        Assert.Equal(36, hand.TurnsBy.Y, 3);
        hand.Move(-3, 1, T + 3);
        Assert.Equal((-3f, 1f), hand.TurnsBy);

        // Nothing without a button, or on a window, and what trembles on the spot has gone nowhere.
        hand.Up(MouseSide.Right, T + 4);
        hand.Move(50, 0, T + 5);
        Assert.Equal((0f, 0f), hand.TurnsBy);
        hand = Pressed(MouseSide.Left, onWindow: true);
        hand.Move(50, 0, T + 5);
        Assert.Equal((0f, 0f), hand.TurnsBy);
        hand = Pressed(MouseSide.Left);
        hand.Move(5, 0, T + 5);
        Assert.Equal((MouseDoes.Looks, (0f, 0f)), (hand.Does, hand.TurnsBy));
    }

    // A button that has been down long is a drag before it moves: then all of it turns.
    [Fact]
    public void AHeldButtonTurnsFromItsFirstPixel()
    {
        var hand = Pressed(MouseSide.Left);
        hand.Look(T + 250);
        hand.Move(1, 0, T + 251);
        Assert.Equal((1f, 0f), hand.TurnsBy);
    }

    [Fact]
    public void AHeldButtonBecomesADragByItself()
    {
        var hand = Pressed(MouseSide.Left);
        Assert.Equal(MouseDoes.Nothing, hand.Look(T + 249));
        Assert.Equal(MouseDoes.Looks, hand.Look(T + 250));
        Assert.Equal(MouseDoes.Looks, hand.Does);
    }

    [Fact]
    public void TheRightOneTurns()
    {
        var hand = Pressed(MouseSide.Right);
        Assert.Equal(MouseDoes.Turns, hand.Move(10, 0, T + 1));
    }

    [Fact]
    public void BothAreTheRightOne()
    {
        var hand = Pressed(MouseSide.Left);
        hand.Move(10, 0, T + 1);
        Assert.Equal(MouseDoes.Turns, hand.Down(MouseSide.Right, false, T + 2));
        Assert.Equal(MouseDoes.Turns, hand.Does);
    }

    [Fact]
    public void TheLeftOneGoesOnWhenTheRightIsLetGo()
    {
        var hand = Pressed(MouseSide.Left);
        hand.Move(10, 0, T + 1);
        hand.Down(MouseSide.Right, false, T + 2);
        Assert.False(hand.Up(MouseSide.Right, T + 3));
        Assert.Equal(MouseDoes.Looks, hand.Does);
        Assert.False(hand.Up(MouseSide.Left, T + 4));
        Assert.Equal(MouseDoes.Nothing, hand.Does);
    }

    [Fact]
    public void ARightClickIsNoClickInTheWorld()
    {
        var hand = Pressed(MouseSide.Right);
        Assert.False(hand.Up(MouseSide.Right, T + 50));
    }

    [Theory]
    [InlineData(MouseSide.Right, MouseSide.Left)]
    [InlineData(MouseSide.Left, MouseSide.Right)]
    public void TheOtherButtonInADragPressesNothing(MouseSide first, MouseSide other)
    {
        var hand = Pressed(first);
        hand.Move(10, 0, T + 1);
        Assert.Equal(MouseDoes.Turns, hand.Down(other, onWindow: true, T + 2));
        Assert.False(hand.Up(other, T + 3));
        Assert.False(hand.Up(first, T + 4));
    }

    // The engine reports it at the middle of the window also when the first button has gone up: it is still the drag's.
    [Fact]
    public void TheOtherButtonOfADragStaysTheDragsWhenTheFirstIsUp()
    {
        var hand = Pressed(MouseSide.Right);
        hand.Move(10, 0, T + 1);
        hand.Down(MouseSide.Left, onWindow: true, T + 2);
        hand.Up(MouseSide.Right, T + 3);
        Assert.Equal(MouseDoes.Looks, hand.Does);
        Assert.False(hand.Up(MouseSide.Left, T + 4));
    }

    [Fact]
    public void TheRightButtonOnAWindowDoesNothing()
    {
        var hand = new MouseHand();
        Assert.Equal(MouseDoes.Nothing, hand.Down(MouseSide.Right, onWindow: true, T));
        Assert.Equal(MouseDoes.Nothing, hand.Move(50, 0, T + 1));
        Assert.Equal(MouseDoes.Nothing, hand.Look(T + 500));
        Assert.False(hand.Up(MouseSide.Right, T + 501));
    }

    [Fact]
    public void WhileAWindowHasTheOneTheOtherDoesNothing()
    {
        var hand = Pressed(MouseSide.Left, onWindow: true);
        Assert.Equal(MouseDoes.OnWindow, hand.Down(MouseSide.Right, false, T + 1));
        Assert.Equal(MouseDoes.OnWindow, hand.Move(50, 0, T + 2));
        Assert.Equal(MouseDoes.OnWindow, hand.Look(T + 500));
        Assert.False(hand.Up(MouseSide.Right, T + 501));
        Assert.Equal(MouseDoes.OnWindow, hand.Does);
        hand.Up(MouseSide.Left, T + 502);
        Assert.Equal(MouseDoes.Nothing, hand.Does);
    }

    [Theory]
    [InlineData(MouseSide.Left, MouseSide.Right)]
    [InlineData(MouseSide.Right, MouseSide.Left)]
    public void TwoButtonsAtOnceAreNoClick(MouseSide first, MouseSide other)
    {
        var hand = Pressed(first);
        hand.Down(other, false, T + 10);
        Assert.False(hand.Up(other, T + 20));
        Assert.False(hand.Up(first, T + 30));
    }

    [Fact]
    public void APressOnAWindowNeverReachesTheWorld()
    {
        var hand = new MouseHand();
        Assert.Equal(MouseDoes.OnWindow, hand.Down(MouseSide.Left, onWindow: true, T));
        Assert.Equal(MouseDoes.OnWindow, hand.Move(200, 0, T + 1));
        Assert.False(hand.Up(MouseSide.Left, T + 2));
        Assert.Equal(MouseDoes.Nothing, hand.Does);
    }

    [Theory]
    [InlineData(299, false)]
    [InlineData(300, true)]
    public void ThePressThatGaveTheFocusIsNoClick(long after, bool isOrdinary)
    {
        var hand = new MouseHand();
        hand.Focused(T);
        Assert.Equal(MouseDoes.Nothing, hand.Down(MouseSide.Left, false, T + after));
        Assert.Equal(isOrdinary, hand.Up(MouseSide.Left, T + after + 50));
        Assert.Equal(isOrdinary ? MouseDoes.OnWindow : MouseDoes.Nothing, hand.Down(MouseSide.Left, onWindow: true, T + after));
    }

    [Theory]
    [InlineData(MouseSide.Left, MouseDoes.Looks)]
    [InlineData(MouseSide.Right, MouseDoes.Turns)]
    public void ThePressThatGaveTheFocusCanTurn(MouseSide side, MouseDoes does)
    {
        var hand = new MouseHand();
        hand.Focused(T);
        hand.Down(side, onWindow: true, T + 1);
        Assert.Equal(does, hand.Move(10, 0, T + 2));
    }

    [Fact]
    public void UpWithoutDownIsNothing()
    {
        var hand = new MouseHand();
        Assert.False(hand.Up(MouseSide.Left, T));
        Assert.False(hand.Up(MouseSide.Right, T));
        Assert.Equal(MouseDoes.Nothing, hand.Does);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LetGoElsewhereEndsIt(bool onWindow)
    {
        var hand = Pressed(MouseSide.Left, onWindow);
        hand.Move(10, 0, T + 1);
        hand.LetGo();
        Assert.Equal(MouseDoes.Nothing, hand.Does);
        Assert.Equal(MouseDoes.Nothing, hand.Move(50, 0, T + 2));
        Assert.False(hand.Up(MouseSide.Left, T + 3));
    }

    // Nothing of the press before stays: the next one is measured from where it went down, and can be a click.
    [Fact]
    public void ThePressAfterADragCanBeAClick()
    {
        var hand = Pressed(MouseSide.Right);
        hand.Move(100, 0, T + 1);
        hand.Up(MouseSide.Right, T + 2);
        Assert.Equal(MouseDoes.Nothing, hand.Down(MouseSide.Left, false, T + 1000));
        Assert.Equal(MouseDoes.Nothing, hand.Move(1, 0, T + 1001));
        Assert.True(hand.Up(MouseSide.Left, T + 1002));
    }
}

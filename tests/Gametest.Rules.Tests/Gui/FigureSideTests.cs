using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

public class FigureSideTests
{
    [Fact]
    public void TheSideIsWhereTheFigureIsSeenAndDoesNotFlickerInBetween()
    {
        var side = new FigureSide();
        Assert.False(side.Look((double?)null));
        Assert.False(side.Look(0));
        Assert.False(side.Look(-0.17));
        Assert.False(side.Look(0.06));
        Assert.True(side.Look(0.11));

        // On the way back, and while a wall has the camera so near that the figure is not in the picture.
        Assert.True(side.Look(0.06));
        Assert.True(side.Look((double?)null));
        Assert.False(side.Look(0.03));
        Assert.False(side.Look(0.06));
    }

    // Counted from the left of the picture, as the engine has it: in the right half it is to the right.
    [Fact]
    public void ThePlaceInThePictureIsCountedFromItsMiddle()
    {
        var side = new FigureSide();
        Assert.False(side.Look((480, 960, 1040)));
        Assert.True(side.Look((600, 960, 1040)));
        Assert.True(side.Look(((double X, double Width, double Height)?)null));
        Assert.False(side.Look((360, 960, 1040)));
    }

    // Nearly straight above, the figure comes to the middle: the card goes over once, and trembling there moves it no more.
    [Fact]
    public void ACameraThatTremblesOverTheHeadMovesTheCardOnceAtMost()
    {
        var side = new FigureSide();
        Assert.True(side.Look(0.2));
        var (before, moved) = (true, 0);
        for (var i = 0; i < 400; i++)
        {
            var now = side.Look(Math.Max(0, 0.2 - (i * 0.001)) + (i % 2 == 0 ? 0.014 : -0.014));
            (before, moved) = (now, moved + (now == before ? 0 : 1));
        }

        Assert.Equal((false, 1), (before, moved));
    }
}

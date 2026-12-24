using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

public class FigureSideTests
{
    [Fact]
    public void TheSideIsWhereTheFigureIsSeenAndDoesNotFlickerInBetween()
    {
        var side = new FigureSide();
        Assert.False(side.Look(null));
        Assert.False(side.Look(0));
        Assert.False(side.Look(-0.17));
        Assert.False(side.Look(0.06));
        Assert.True(side.Look(0.11));

        // On the way back, and while a wall has the camera so near that the figure is not in the picture.
        Assert.True(side.Look(0.06));
        Assert.True(side.Look(null));
        Assert.False(side.Look(0.03));
        Assert.False(side.Look(0.06));
    }
}

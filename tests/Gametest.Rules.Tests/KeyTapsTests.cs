using Gametest.Rules;

namespace Gametest.Rules.Tests;

/// <summary>A key that is only touched is pressed all the same, however few frames there are.</summary>
public class KeyTapsTests
{
    private const string E = "pick_up";
    private const string H = "hand";

    private readonly KeyTaps taps = new();

    [Fact]
    public void ATapBetweenTwoFramesIsOnePress()
    {
        taps.WentDown(E);
        taps.NextFrame();
        Assert.True(taps.IsDown(E, false));
        Assert.True(taps.Pressed(E, false));

        taps.NextFrame();
        Assert.False(taps.IsDown(E, false));
        Assert.False(taps.Pressed(E, false));
    }

    [Fact]
    public void AKeyThatIsHeldIsPressedOnce()
    {
        taps.WentDown(E);
        for (var frame = 0; frame < 3; frame++)
        {
            taps.NextFrame();
            Assert.Equal(frame == 0, taps.Pressed(E, true));
            Assert.True(taps.IsDown(E, true));
        }
    }

    [Fact]
    public void AKeyThatNoEventToldOfIsPressedWhenItIsDown()
    {
        // The keys of a timeline are down without having come as events.
        taps.NextFrame();
        Assert.True(taps.Pressed(E, true));
        taps.NextFrame();
        Assert.False(taps.Pressed(E, true));
    }

    [Fact]
    public void AKeyLetGoAndTouchedAgainBetweenTwoFramesIsPressedAgain()
    {
        taps.WentDown(E);
        taps.NextFrame();
        Assert.True(taps.Pressed(E, true));

        taps.WentDown(E);
        taps.NextFrame();
        Assert.True(taps.Pressed(E, true));
    }

    [Fact]
    public void EachKeyIsItsOwn()
    {
        taps.WentDown(H);
        taps.NextFrame();
        Assert.False(taps.Pressed(E, false));
        Assert.True(taps.Pressed(H, false));
    }

    [Fact]
    public void ATapThatNoOneAskedForIsForgotten()
    {
        // A press while the player lies down, or before the world is there, does nothing afterwards.
        taps.WentDown(E);
        taps.NextFrame();
        taps.NextFrame();
        Assert.False(taps.Pressed(E, false));
    }

    [Fact]
    public void TheKeyEDoesWhatTheScreenSaysForATapOfNoLength()
    {
        var key = new Rules.Gui.EKey();
        taps.WentDown(E);
        taps.NextFrame();
        Assert.Equal(Rules.Gui.GuiDo.PickUp, key.Look(taps.IsDown(E, false), Rules.Gui.GuiDo.PickUp));
        taps.NextFrame();
        Assert.Equal(Rules.Gui.GuiDo.None, key.Look(taps.IsDown(E, false), Rules.Gui.GuiDo.PickUp));
    }
}

using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class PutBackGlideTests
{
    private static PutBack Back(uint turn, int xCm, int zCm) => new(turn, new State(xCm, zCm, 0));

    [Fact]
    public void WithoutAPutBackThereIsNoGlide()
    {
        var glide = new PutBackGlide();
        Assert.Null(glide.At(0));
        Assert.Null(glide.Target);
    }

    [Fact]
    public void TheBodyGlidesToThePutBackStateOverAHundredAndFiftyMilliseconds()
    {
        var glide = new PutBackGlide();
        Assert.True(glide.Take(Back(10, 0, 0), 300, -150, 1_000));
        Assert.Equal(new GlidePlace(300, -150, Done: false), glide.At(1_000));
        Assert.Equal(new GlidePlace(150, -75, Done: false), glide.At(1_075));
        Assert.Equal(new GlidePlace(0, 0, Done: true), glide.At(1_000 + PutBackGlide.GlideMs));
        Assert.Null(glide.At(1_200));
        Assert.Null(glide.Target);
    }

    [Fact]
    public void ALateLookEndsTheGlideOnThePutBackState()
    {
        var glide = new PutBackGlide();
        glide.Take(Back(10, 120, 40), 0, 0, 0);
        Assert.Equal(new GlidePlace(120, 40, Done: true), glide.At(5_000));
    }

    // Who wakes in the outpost was drawn over the land from where they fell, on their own screen.
    [Fact]
    public void AJumpIsANewPlaceAndNoGlide()
    {
        var glide = new PutBackGlide();
        Assert.True(glide.Take(Back(10, -186_550, 31_000), -111_400, 400, 1_000));
        Assert.Equal(new GlidePlace(-186_550, 31_000, Done: true), glide.At(1_000));
        Assert.Null(glide.Target);
    }

    [Fact]
    public void AsFarAsAWayCanBeIsStillAGlide()
    {
        var glide = new PutBackGlide();
        Assert.True(glide.Take(Back(10, Interpolator.NewPlaceCm, 0), 0, 0, 1_000));
        Assert.Equal(new GlidePlace(Interpolator.NewPlaceCm / 2.0, 0, Done: false), glide.At(1_075));
    }

    [Fact]
    public void AClockBeforeTheStartStaysAtTheStart()
    {
        var glide = new PutBackGlide();
        glide.Take(Back(10, 100, 0), 0, 0, 1_000);
        Assert.Equal(new GlidePlace(0, 0, Done: false), glide.At(900));
    }

    [Fact]
    public void APutBackOlderThanOneTakenIsIgnored()
    {
        var glide = new PutBackGlide();
        Assert.True(glide.Take(Back(20, 500, 0), 0, 0, 0));
        Assert.False(glide.Take(Back(19, -500, 0), 0, 0, 10));
        Assert.Equal(500, glide.Target?.XCm);
        Assert.Equal(new GlidePlace(500, 0, Done: true), glide.At(200));
        Assert.False(glide.Take(Back(18, -500, 0), 500, 0, 300));
        Assert.Null(glide.At(300));
    }

    [Fact]
    public void ANewerPutBackWinsEvenDuringAGlide()
    {
        var glide = new PutBackGlide();
        glide.Take(Back(20, 500, 0), 0, 0, 0);
        Assert.True(glide.Take(Back(21, 0, 500), 250, 0, 75));
        Assert.Equal(new GlidePlace(250, 0, Done: false), glide.At(75));
        Assert.Equal(new GlidePlace(0, 500, Done: true), glide.At(225));
    }

    [Fact]
    public void ARepeatedPutBackOfTheSameTurnIsTakenAgain()
    {
        var glide = new PutBackGlide();
        glide.Take(Back(20, 500, 0), 0, 0, 0);
        glide.At(200);
        Assert.True(glide.Take(Back(20, 500, 0), 520, 0, 400));
        Assert.Equal(new GlidePlace(500, 0, Done: true), glide.At(550));
    }

    [Fact]
    public void ANullPutBackIsRefused()
    {
        var glide = new PutBackGlide();
        Assert.Throws<ArgumentNullException>(() => glide.Take(null!, 0, 0, 0));
    }
}

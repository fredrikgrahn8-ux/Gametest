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

    // Whoever stands up where one practises may do so a few steps from where it lay.
    [Theory]
    [InlineData(4_800)]
    [InlineData(200)]
    public void StandingUpIsANewPlaceHoweverNear(int cm)
    {
        var glide = new PutBackGlide();
        Assert.True(glide.Take(Back(10, cm, 0), 0, 0, 1_000, isNewPlace: true));
        Assert.Equal(new GlidePlace(cm, 0, Done: true), glide.At(1_000));
        Assert.Null(glide.Target);

        // The next is a step taken back again.
        Assert.True(glide.Take(Back(11, 0, 0), cm, 0, 1_100));
        Assert.Equal(new GlidePlace(cm, 0, Done: false), glide.At(1_100));
    }

    // Two that come between two looks: the body is still where it lay when the second is taken, and does not glide from there.
    [Fact]
    public void ANewPlaceStaysOneUntilTheBodyIsThere()
    {
        var glide = new PutBackGlide();
        glide.Take(Back(10, 4_800, 0), 0, 0, 1_000, isNewPlace: true);
        Assert.True(glide.Take(Back(11, 4_800, 0), 0, 0, 1_010));
        Assert.Equal(new GlidePlace(4_800, 0, Done: true), glide.At(1_010));

        Assert.True(glide.Take(Back(12, 4_800, 0), 4_700, 0, 1_100));
        Assert.Equal(new GlidePlace(4_700, 0, Done: false), glide.At(1_100));
    }

    // Asked before a put-back is taken, by whoever has to know that first.
    [Fact]
    public void AnOldPutBackIsKnownBeforeItIsTaken()
    {
        var glide = new PutBackGlide();
        Assert.False(glide.IsOld(Back(20, 0, 0), 0));
        glide.Take(Back(20, 500, 0), 0, 0, 0);
        Assert.Equal((true, false, false), (glide.IsOld(Back(19, 0, 0), 9), glide.IsOld(Back(20, 0, 0), 9), glide.IsOld(Back(21, 0, 0), 9)));
        Assert.Throws<ArgumentNullException>(() => glide.IsOld(null!, 0));
    }

    // Whoever stands up is answered for each state from where it lay that was on its way. It has been in its place since, and may have
    // walked off. What is said of a later state counts, and of another place, and after a while everything does.
    [Fact]
    public void AnAnswerToWhatWasSentBeforeTheNewPlaceIsOld()
    {
        var glide = new PutBackGlide();
        Assert.True(glide.Take(Back(10, 4_800, 0), 0, 0, 1_000, isNewPlace: true, nextTurn: 15));
        glide.At(1_000);

        Assert.False(glide.Take(Back(14, 4_800, 0), 4_900, 0, 1_100));
        Assert.Null(glide.Target);
        Assert.Equal((true, false), (glide.IsOld(Back(14, 4_800, 0), 3_000), glide.IsOld(Back(14, 4_800, 0), 3_001)));
        Assert.False(glide.IsOld(Back(14, 4_700, 0), 1_100));
        Assert.False(glide.IsOld(Back(15, 4_800, 0), 1_100));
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

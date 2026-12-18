using Gametest.Rules.Load;

namespace Gametest.Rules.Tests;

public class GcPauseFeedTests
{
    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    private static GcRead[] Kinds(long ephemeral, TimeSpan ephemeralPause, long full = 0, TimeSpan full1 = default, long background = 0, TimeSpan background1 = default, TimeSpan background2 = default) =>
    [
        new GcRead(ephemeral, [ephemeralPause]),
        new GcRead(full, [full1]),
        new GcRead(background, [background1, background2]),
    ];

    // The window's longest pause in microseconds, after one turn with one player so the window has figures.
    private static int LongestAfterWindow(LoadFigures figures, GcPauseFeed feed)
    {
        figures.Turn(Ms(5), [1]);
        feed.EndWindow(figures);
        return figures.TakeWindow()!.LongestGcPauseMicros;
    }

    [Fact]
    public void TheFirstReadIsOnlyWhereCountingStarts()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();

        feed.Read(figures, Kinds(4, Ms(30)), Ms(30));

        Assert.Equal(0, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void AKindWhoseIndexMovedFeedsItsPausesThatAreNotZero()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();
        feed.Read(figures, Kinds(4, Ms(30)), Ms(30));

        feed.Read(figures, Kinds(5, Ms(2), background: 1, background1: Ms(1.5), background2: TimeSpan.Zero), Ms(33.5));

        Assert.Equal(2000, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void AKindWhoseIndexStaysIsNotFedAgain()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();
        feed.Read(figures, Kinds(4, Ms(30)), Ms(30));
        feed.Read(figures, Kinds(5, Ms(2)), Ms(32));
        Assert.Equal(2000, LongestAfterWindow(figures, feed));

        feed.Read(figures, Kinds(5, Ms(2)), Ms(32));

        Assert.Equal(0, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void TheLongestOfSeveralKindsBetweenTwoTurnsCounts()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();
        feed.Read(figures, Kinds(4, Ms(1)), Ms(1));

        feed.Read(figures, Kinds(5, Ms(2), full: 1, full1: Ms(9)), Ms(12));

        Assert.Equal(9000, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void AMissedPauseIsFedAsTheLargestStepOfTheTotal()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();
        feed.Read(figures, Kinds(4, Ms(1)), Ms(1));

        // Two ephemeral collections between two turns: only the last, 2 ms, is still readable; the total moved 9 ms.
        feed.Read(figures, Kinds(6, Ms(2)), Ms(10));
        feed.Read(figures, Kinds(7, Ms(3)), Ms(13));

        Assert.Equal(9000, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void NoStepIsFedWhenThePausesFedCoverTheTotal()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();
        feed.Read(figures, Kinds(4, Ms(1)), Ms(1));

        feed.Read(figures, Kinds(5, Ms(2)), Ms(3));
        feed.Read(figures, Kinds(6, Ms(4)), Ms(7));

        Assert.Equal(4000, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void EachWindowChecksItsOwnTotal()
    {
        var figures = new LoadFigures(1);
        var feed = new GcPauseFeed();
        feed.Read(figures, Kinds(4, Ms(1)), Ms(1));
        feed.Read(figures, Kinds(6, Ms(2)), Ms(10));
        Assert.Equal(9000, LongestAfterWindow(figures, feed));

        feed.Read(figures, Kinds(7, Ms(3)), Ms(13));

        Assert.Equal(3000, LongestAfterWindow(figures, feed));
    }

    [Fact]
    public void ReadsNeedTheirKinds()
    {
        var feed = new GcPauseFeed();

        Assert.Throws<ArgumentNullException>(() => feed.Read(null!, [], TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() => feed.Read(new LoadFigures(1), null!, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() => feed.EndWindow(null!));
    }
}

using Gametest.Logic.Fights.Opponent;

namespace Gametest.Logic.Tests.Fights.Opponent;

/// <summary>A round of a square of ten metres: its posts are at (0, 0) and (1 000, 1 000).</summary>
public class RoundWalkTests
{
    private static readonly WatchRound Square = new(500, 500, [(0, 0), (1_000, 0), (1_000, 1_000), (0, 1_000)]);

    [Fact]
    public void HeGoesAsFarAsHeIsTold()
    {
        var spot = Forward(new(0, 0), 340);
        Assert.Equal(new RoundSpot(0, 340), spot);
        Assert.Equal((340, 0), RoundWalk.At(Square, spot));
        Assert.Equal(spot, Forward(spot, 0));
    }

    [Fact]
    public void PastACornerHeIsOnTheNextLeg()
    {
        var spot = Forward(new(0, 950), 100);
        Assert.Equal(new RoundSpot(1, 50), spot);
        Assert.Equal((1_000, 50), RoundWalk.At(Square, spot));
        Assert.Equal(new RoundSpot(1, 0), Forward(new(0, 950), 50));
        Assert.Equal(new RoundSpot(0, 0), Forward(new(3, 950), 50));
    }

    [Fact]
    public void HeStopsAtAPostAndNotAtACorner()
    {
        var atThePost = RoundWalk.Step(Square, new(1, 950), 100, back: false, stopsAtPosts: true);
        Assert.Equal(new RoundSpot(2, 0), atThePost);
        Assert.True(RoundWalk.IsAtPost(Square, atThePost));

        var pastTheCorner = RoundWalk.Step(Square, new(0, 950), 100, back: false, stopsAtPosts: true);
        Assert.Equal(new RoundSpot(1, 50), pastTheCorner);
        Assert.False(RoundWalk.IsAtPost(Square, pastTheCorner));
        Assert.False(RoundWalk.IsAtPost(Square, new(1, 0)));
        Assert.False(RoundWalk.IsAtPost(Square, new(2, 1)));

        // Past the last corner the next post is the first.
        Assert.Equal(new RoundSpot(0, 0), RoundWalk.Step(Square, new(3, 950), 100, back: false, stopsAtPosts: true));
    }

    [Fact]
    public void BackHeStopsAtAPostToo()
    {
        Assert.Equal(new RoundSpot(2, 0), RoundWalk.Step(Square, new(2, 50), 100, back: true, stopsAtPosts: true));
        Assert.Equal(new RoundSpot(0, 950), RoundWalk.Step(Square, new(1, 50), 100, back: true, stopsAtPosts: true));
        Assert.Equal(new RoundSpot(0, 0), RoundWalk.Step(Square, new(1, 50), 1_100, back: true, stopsAtPosts: true));
    }

    [Fact]
    public void FromAPostHeGoesOn()
    {
        Assert.Equal(new RoundSpot(2, 100), RoundWalk.Step(Square, new(2, 0), 100, back: false, stopsAtPosts: true));
        Assert.Equal(new RoundSpot(1, 900), RoundWalk.Step(Square, new(2, 0), 100, back: true, stopsAtPosts: true));
    }

    [Fact]
    public void BackIsTheSameRoad()
    {
        Assert.Equal(new RoundSpot(0, 950), Back(new(1, 50), 100));
        Assert.Equal(new RoundSpot(3, 950), Back(new(0, 0), 50));
        Assert.Equal(new RoundSpot(1, 0), Back(new(1, 50), 50));
    }

    [Fact]
    public void ALongStepGoesRoundAsOftenAsItIs()
    {
        Assert.Equal(new RoundSpot(0, 340), Forward(new(0, 0), 4_340));
        Assert.Equal(new RoundSpot(3, 660), Back(new(0, 0), 4_340));
    }

    [Fact]
    public void NoStepIsLessThanNothing() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => { Forward(new(0, 340), -1); });

    [Fact]
    public void TheShorterWayIsChosen()
    {
        Assert.True(RoundWalk.GoesBack(Square, new(0, 100), new(3, 900)));
        Assert.False(RoundWalk.GoesBack(Square, new(0, 100), new(1, 100)));
        Assert.False(RoundWalk.GoesBack(Square, new(3, 900), new(0, 100)));

        // Where he is already, and right across: forward.
        Assert.False(RoundWalk.GoesBack(Square, new(0, 100), new(0, 100)));
        Assert.False(RoundWalk.GoesBack(Square, new(0, 100), new(2, 100)));
        Assert.True(RoundWalk.GoesBack(Square, new(0, 100), new(2, 101)));
    }

    [Fact]
    public void TheNearestPlaceOfTheRoundIsFound()
    {
        Assert.Equal(new RoundSpot(0, 300), RoundWalk.Nearest(Square, 300, -200));
        Assert.Equal(new RoundSpot(0, 300), RoundWalk.Nearest(Square, 300, 200));
        Assert.Equal(new RoundSpot(1, 700), RoundWalk.Nearest(Square, 5_000, 700));
        Assert.Equal(new RoundSpot(3, 600), RoundWalk.Nearest(Square, 100, 400));

        // Outside a corner it is the corner, as the start of the leg that begins there.
        Assert.Equal(new RoundSpot(1, 0), RoundWalk.Nearest(Square, 1_300, -200));
        Assert.Equal(new RoundSpot(0, 0), RoundWalk.Nearest(Square, -300, -200));
    }

    [Fact]
    public void OnASlantingLegAPlaceIsTheNearestWholeCentimetre()
    {
        // The first leg is 224 cm (223.6) and the last 141 (141.4), below nothing on both axes.
        var slanting = new WatchRound(0, 0, [(0, 0), (-200, -100), (-300, 0), (-100, 100)]);
        Assert.Equal((-89, -45), RoundWalk.At(slanting, new(0, 100)));
        Assert.Equal(new RoundSpot(1, 0), RoundWalk.Step(slanting, new(0, 0), 224, back: false, stopsAtPosts: false));
        Assert.Equal(new RoundSpot(0, 0), RoundWalk.Step(slanting, new(3, 0), 141, back: false, stopsAtPosts: false));
        Assert.Equal(new RoundSpot(0, 100), RoundWalk.Nearest(slanting, -89, -45));
    }

    private static RoundSpot Forward(RoundSpot from, int cm) => RoundWalk.Step(Square, from, cm, back: false, stopsAtPosts: false);

    private static RoundSpot Back(RoundSpot from, int cm) => RoundWalk.Step(Square, from, cm, back: true, stopsAtPosts: false);
}

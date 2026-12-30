using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How a figure that aims turns to its mark: at a pace of its own to one that is new, and at once with one that goes past.</summary>
public class TowardMarkTests
{
    private const double Most = 63;

    // Whoever jogs past one who stands still, twenty metres off and five: he comes to him at the pace, and is then never behind.
    [Theory]
    [InlineData(30, 20)]
    [InlineData(30, 5)]
    [InlineData(144, 20)]
    [InlineData(144, 5)]
    public void WhoGoesPastIsFollowedAtOnce(int picturesASecond, double metres)
    {
        double Bearing(int picture) => Math.Atan2(8 - (5.0 * picture / picturesASecond), metres) * 180 / Math.PI;
        var drawn = TowardMark.Now(0, Bearing(0), 0, Most, 1.0 / picturesASecond);
        for (var picture = 1; picture <= 3 * picturesASecond; picture++)
        {
            drawn = TowardMark.Now(drawn, Bearing(picture), Bearing(picture) - Bearing(picture - 1), Most, 1.0 / picturesASecond);
            if (picture > 1.5 * picturesASecond)
            {
                Assert.Equal(Bearing(picture), drawn, 0.01);
            }
        }
    }

    // Marked, another marked instead, and nobody any more: nothing has gone past, and no step is greater than the pace's.
    [Theory]
    [InlineData(30, 0, 40)]
    [InlineData(30, -40, 40)]
    [InlineData(30, 40, 0)]
    [InlineData(144, 0, 40)]
    [InlineData(144, -40, 40)]
    [InlineData(144, 40, 0)]
    public void ToANewMarkItGoesAtItsPace(int picturesASecond, double from, double to)
    {
        var (drawn, share) = (from, 1 - Math.Exp(-7.0 / picturesASecond));
        for (var picture = 0; picture < picturesASecond; picture++)
        {
            var next = TowardMark.Now(drawn, to, 0, Most, 1.0 / picturesASecond);

            Assert.Equal(share * Math.Abs(to - drawn), Math.Abs(next - drawn), 1e-9);
            drawn = next;
        }

        Assert.Equal(to, drawn, 0.1);
    }

    // What is left of the way to a new one is gone at the pace, however fast he goes past meanwhile.
    [Fact]
    public void WhatIsLeftOfTheWayGoesAtThePace() =>
        Assert.Equal(10 + 3 + (20 * (1 - Math.Exp(-7.0 / 60))), TowardMark.Now(10, 33, 3, Most, 1.0 / 60), 1e-9);

    // The figure is turned only so far. A mark that goes on behind it, from the one side to the other, is come to by the front and at the pace; and one that comes back is waited for.
    [Theory]
    [InlineData(63, -179, 2)]
    [InlineData(-63, 179, -2)]
    public void BehindOneItDoesNotLeapToTheOtherSide(double drawn, double wanted, double moved) =>
        Assert.Equal(drawn * (1 - (2 * (1 - Math.Exp(-7.0 / 60)))), TowardMark.Now(drawn, wanted, moved, Most, 1.0 / 60), 1e-9);

    [Fact]
    public void BeyondTheMostItStaysThere()
    {
        Assert.Equal(63, TowardMark.Now(63, 70, -10, Most, 1.0 / 60), 1e-9);
        Assert.Equal(60, TowardMark.Now(63, 60, -10, Most, 1.0 / 60), 1e-9);
    }
}

using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class PanningTests
{
    [Theory]
    [InlineData(0, 10, 0, 1)]
    [InlineData(0, -10, 0, -1)]
    [InlineData(0, 0, -10, 0)]
    [InlineData(90, 0, 10, 1)]
    [InlineData(90, 10, 0, 0)]
    [InlineData(180, 10, 0, -1)]
    public void TheSideFollowsThePlaceAndTheHeading(double facing, double x, double z, double side) =>
        Assert.InRange(Panning.Of(new SoundPlace(x, z), facing), (side * Panning.Most) - 1e-9, (side * Panning.Most) + 1e-9);

    [Fact]
    public void WhatIsInTheHeadOrAtTheFeetIsInTheMiddle()
    {
        Assert.InRange(Panning.Of(null, 40), 0, 0);
        Assert.InRange(Panning.Of(new SoundPlace(0.3, 0), 0), 0, 0.1);
    }

    [Fact]
    public void BehindIsDullerThanAhead()
    {
        Assert.InRange(Panning.CutoffHz(10_000, new SoundPlace(0, -10), 0), 9_999, 10_001);
        Assert.InRange(Panning.CutoffHz(10_000, new SoundPlace(0, 10), 0), 5_900, 6_100);
        Assert.InRange(Panning.CutoffHz(10_000, null, 0), 9_999, 10_001);
    }

    [Fact]
    public void ASideIsAsLoudAsTheMiddle()
    {
        // The engine's panner gives a sound that is alike in both ears (1 - p) to the left and (1 + p) to the right.
        const double p = 0.8;
        var power = (Math.Pow(1 - p, 2) + Math.Pow(1 + p, 2)) * Math.Pow(10, Panning.EvenDb(p) / 10);

        Assert.InRange(power, 2 - 1e-9, 2 + 1e-9);
    }
}

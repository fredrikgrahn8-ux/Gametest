using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How somebody stands behind a counter all day.</summary>
public class SellerMannerTests
{
    private const double Frame = 1.0 / 30;

    private static IEnumerable<double> Times => Enumerable.Range(0, 30 * 300).Select(i => i * Frame);

    [Fact]
    public void TheWeightGoesToBothFeetAndStaysAWhileOverEach()
    {
        var over = Times.Select(SellerManner.Sway).ToArray();

        Assert.All(over, x => Assert.InRange(x, -SellerManner.SwayMost, SellerManner.SwayMost));
        Assert.InRange(over.Count(x => x > 0.9 * SellerManner.SwayMost), over.Length / 5, over.Length);
        Assert.InRange(over.Count(x => x < -0.9 * SellerManner.SwayMost), over.Length / 5, over.Length);
    }

    [Fact]
    public void NobodyThrowsTheWeightOver() =>
        // Two centimetres a second and a half are a shift; more of them would be a jump.
        Assert.All(Times, t => Assert.InRange(Math.Abs(SellerManner.Sway(t + Frame) - SellerManner.Sway(t)) / Frame, 0, 0.035));

    [Fact]
    public void AHandAtLeastIsAlwaysOnThePlateOrOnItsWay() =>
        Assert.All(Times, t => Assert.True(SellerManner.Lies(true, t) + SellerManner.Lies(false, t) >= 1 - 1e-9));

    [Fact]
    public void EachHandIsLiftedAtTimesAndLaidDownAgainWithoutAJump()
    {
        foreach (var isLeft in new[] { true, false })
        {
            Assert.Contains(Times, t => SellerManner.Lies(isLeft, t) < 1e-9);
            Assert.Contains(Times, t => SellerManner.Lies(isLeft, t) > 1 - 1e-9);
            Assert.All(Times, t => Assert.InRange(Math.Abs(SellerManner.Lies(isLeft, t + Frame) - SellerManner.Lies(isLeft, t)), 0, 1.01 * Frame / 1.1));
        }
    }

    [Fact]
    public void BothHandsLieThereWhenOneComes() => Assert.InRange(SellerManner.Lies(true, 0) + SellerManner.Lies(false, 0), 2 - 1e-9, 2 + 1e-9);

    [Fact]
    public void TheEyesAreMostlyWithWhoeverStandsThere()
    {
        var away = Times.Count(SellerManner.Glances) / (double)Times.Count();

        Assert.InRange(away, 0.1, 0.3);
        Assert.False(SellerManner.Glances(0));
    }
}

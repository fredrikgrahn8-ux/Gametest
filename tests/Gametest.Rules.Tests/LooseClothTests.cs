using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class LooseClothTests
{
    private const double Rest = 0.2;
    private const double Free = -9;

    [Fact]
    public void TheFastestRunIsNoLeapInASlowFrameAndToWakeSomewhereElseIs()
    {
        const double fastest = Gametest.Logic.StepCheck.TopSpeedCmPerSecond / 100.0;

        Assert.False(LooseCloth.IsLeap(fastest * 0.25));
        Assert.True(LooseCloth.IsLeap(4));
        Assert.True(LooseCloth.IsLeap(800));
        Assert.True(LooseCloth.IsLeap(double.NaN));
    }

    [Theory]
    [InlineData(1.0 / 240)]
    [InlineData(1.0 / 60)]
    [InlineData(1.0 / 30)]
    public void NoAirLiftsItOverTheSetAngle(double step)
    {
        foreach (var air in (double[])[5, 22, 800, 50_000, -50_000])
        {
            var (angle, rate) = (Rest, 0.0);
            for (var i = 0; i < 400; i++)
            {
                // The air turns about, so that the swing is helped along each time.
                var along = i % 40 < 20 ? air : -air;
                var goal = Rest + (1.5 * LooseCloth.Lift(along, Math.Abs(air), Math.Sin(i * 0.3)));
                (angle, rate) = LooseCloth.Swing(angle, rate, goal, Rest, Free, step);
                Assert.InRange(angle, -2, Rest + LooseCloth.MostSwing);
            }
        }
    }

    [Fact]
    public void ALegMayLiftItFartherAndItComesBack()
    {
        var (angle, rate) = LooseCloth.Swing(Rest, 0, Rest, Rest, 1.2, 1.0 / 60);
        Assert.Equal(1.2, angle, 9);

        (angle, rate) = LooseCloth.Swing(angle, rate, Rest, Rest, Free, 1.0 / 60);
        Assert.InRange(angle, 1.0, 1.2);
        for (var i = 0; i < 120; i++)
        {
            (angle, rate) = LooseCloth.Swing(angle, rate, Rest, Rest, Free, 1.0 / 60);
        }

        Assert.Equal(Rest, angle, 2);
    }

    [Fact]
    public void OnWhoStandsTheGroundIsNotInTheWay()
    {
        var (least, most) = LooseCloth.Ground(1.0, 0.65, 0, -1);

        Assert.True(double.IsNegativeInfinity(least));
        Assert.True(double.IsPositiveInfinity(most));
    }

    [Fact]
    public void OnWhoIsLowItIsPushedOutUntilItsHemIsOnTheGround()
    {
        var (least, most) = LooseCloth.Ground(0.4, 0.65, 0, -1);

        Assert.Equal(0.4, 0.65 * Math.Cos(least), 9);
        Assert.True(double.IsPositiveInfinity(most));
    }

    [Theory]
    // On his back: what is before him, behind him and at his sides.
    [InlineData(1.0, 0.24)]
    [InlineData(-1.0, 0.04)]
    [InlineData(0.0, 0.14)]
    public void AboutWhoLiesItIsNotSpreadOut(double outUp, double above)
    {
        var (least, most) = LooseCloth.Ground(above, 0.65, outUp, 0);
        var angle = Math.Min(Math.Max(Rest, least), most);

        // A skirt that stood out like a bell was at 0.95.
        Assert.InRange(angle, -0.1, Rest);
        Assert.True(above + (0.65 * Math.Sin(angle) * outUp) > -1e-9, "it is under the ground");
    }

    [Fact]
    public void ItHangsOnWhoStandsAndKneelsAndLiesAlongWhoLies()
    {
        Assert.Equal(1, LooseCloth.Hangs(1), 9);
        Assert.Equal(1, LooseCloth.Hangs(0.7), 9);
        Assert.Equal(0, LooseCloth.Hangs(0.1), 9);
        Assert.InRange(LooseCloth.Hangs(0.42), 0.3, 0.7);
    }
}

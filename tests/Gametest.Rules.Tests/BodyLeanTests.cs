using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How the trunk leans when the speed or the way changes.</summary>
public class BodyLeanTests
{
    private const int PicturesASecond = 60;
    private const double Jog = 5;

    [Fact]
    public void WhoStartsLeansIntoIt()
    {
        var leans = Go(Stood(), 2, _ => (Jog, 0, 0));

        Assert.True(Until(leans, 0.25).Max(l => l.Ahead) > 5);
        Assert.True(leans.Max(l => l.Ahead) <= BodyLean.Most);
        Assert.All(From(leans, 1.5), l => Assert.InRange(l.Ahead, 0, 0.5));
        Assert.All(leans, l => Assert.Equal(0, l.Right, 1e-9));
    }

    // A trunk that stands still does not go at full speed in the next picture; and it is as soon and as far forward all the same.
    [Fact]
    public void TheLeanBeginsSoftlyAndIsNotLateForIt()
    {
        var leans = Go(Stood(), 2, _ => (Jog, 0, 0));

        Assert.InRange(leans[0].Ahead, 0.1, 0.5);
        Assert.True(Until(leans, 0.2).Max(l => l.Ahead) > 6.2);
        Assert.InRange(MostStep(leans), 0, 0.9);
    }

    [Fact]
    public void WhoStopsLeansBack()
    {
        var leans = Go(After(3, Jog, 0), 1, _ => (0, 0, 0));

        Assert.True(Until(leans, 0.25).Min(l => l.Ahead) < -5);
        Assert.True(leans.Min(l => l.Ahead) >= -BodyLean.Most);
    }

    [Fact]
    public void WhoChangesSideLeansTheNewWay()
    {
        var leans = Go(After(3, Jog, 90), 1, _ => (Jog, -90, 0));

        Assert.True(Until(leans, 0.3).Min(l => l.Right) < -6);
        Assert.True(leans.Min(l => l.Right) >= -BodyLean.Most);
    }

    // Straight ahead all the time, and turned with the mouse: that is a curve.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void WhoTurnsWhileHeJogsLeansInward(int side)
    {
        var lean = Go(After(3, Jog, 0), 3, t => (Jog, side * 90 * t, side * 90 * t))[^1];

        Assert.InRange(side * lean.Right, 3.5, 5);
        Assert.InRange(lean.Ahead, 2.5, 3.5);
    }

    [Fact]
    public void WhoAimsLeansLittle()
    {
        var starts = Go(Stood(), 2, _ => (Jog, 0, 0), aims: true);
        var stops = Go(After(3, Jog, 0), 1, _ => (0, 0, 0), aims: true);
        var changes = Go(After(3, Jog, 90), 1, _ => (Jog, -90, 0), aims: true);

        Assert.All(starts.Concat(stops).Concat(changes), l => Assert.InRange(Size(l), 0, BodyLean.MostAiming));
        Assert.True(starts.Max(Size) > 2.5 && stops.Max(Size) > 2.5 && changes.Max(Size) > 2.5);
    }

    // One taps D and A in turn, faster than the body can follow.
    [Fact]
    public void ToAndFroNeverLeansPastTheMost()
    {
        var leans = Go(Stood(), 3, t => (Jog, (int)((t / 0.15) + 1e-9) % 2 == 0 ? 90 : -90, 0));

        Assert.InRange(leans.Max(Size), 1, BodyLean.Most);
        // The brief allows 3; from one end to the other and back it is 1.7 at whatever rate he taps.
        Assert.InRange(MostStep(leans), 0, 1.7);
    }

    // As another's are read from whole centimetres.
    [Fact]
    public void ASpeedThatWaversLeansLittle()
    {
        double Wavers(double t, double by) => Math.Sin(t * PicturesASecond * by) > 0 ? 1 : -1;
        var leans = Go(Stood(), 6, t => (Jog + (0.15 * Wavers(t, 2.4)), 3 * Wavers(t, 1.7), 0));

        Assert.InRange(From(leans, 2.5).Max(Size), 0, 1);
    }

    // He has not started and has not stopped: he is somewhere else.
    [Fact]
    public void WhoIsPutElsewhereDoesNotLean()
    {
        var lean = After(3, Jog, 0);
        Go(lean, 0.1, _ => (0, 0, 0));
        lean.Stand();

        Assert.Equal((0, 0), (lean.Ahead, lean.Right));
        Assert.All(Go(lean, 2, _ => (Jog, 130, 40)), l => Assert.InRange(Size(l), 0, 0.5));
    }

    // As the match has it: he is told as standing in the first picture, and his speed is read from his places from then on, over some tenths of a second. He went all the time.
    [Theory]
    [InlineData(5)]
    [InlineData(8)]
    public void WhoIsFirstSeenWhileHeGoesDoesNotLeanAsIfHeStarted(double speed)
    {
        var (lean, tracker) = (new BodyLean(), new GaitTracker());
        lean.Stand();
        for (var i = 0; i < 120; i++)
        {
            var now = i * 1000L / PicturesASecond;
            tracker.Observe(now, 0, -Math.Round(speed * now / 10) / 100);
            lean.Go(tracker.Shown(now), tracker.Way, 0, 1.0 / PicturesASecond);
            Assert.InRange(Size((lean.Ahead, lean.Right)), 0, 0.5);
        }

        Assert.Equal(speed, tracker.Shown(120 * 1000L / PicturesASecond), 0.3);
        // And who stops after that leans back.
        Assert.True(Go(lean, 0.25, _ => (0, 0, 0)).Min(l => l.Ahead) < -5);
    }

    [Fact]
    public void WhoBeginsToWorkIsNotSnappedUpright()
    {
        var lean = After(3, Jog, 0);
        Go(lean, 0.1, _ => (0, 0, 0));
        var at = (lean.Ahead, lean.Right);
        Assert.InRange(at.Ahead, -4.5, -3.9);

        var leans = new List<(double Ahead, double Right)> { at };
        for (var i = 0; i < PicturesASecond; i++)
        {
            lean.Rest(1.0 / PicturesASecond);
            leans.Add((lean.Ahead, lean.Right));
        }

        Assert.InRange(MostStep(leans), 0.1, 1.2);
        Assert.All(From(leans, 0.25), l => Assert.InRange(Size(l), 0, 0.5));
        // And who goes on after the work has not started from where he went before it.
        Assert.All(Go(lean, 1, _ => (0, 0, 0)), l => Assert.InRange(Size(l), 0, 0.01));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheLimitGlidesWhenOneBeginsToAim(bool aimsFirst)
    {
        var lean = Stood();
        Go(lean, 0.13, _ => (Jog, 0, 0), aims: aimsFirst);
        var at = (lean.Ahead, lean.Right);

        Assert.InRange(MostStep([at, .. Go(lean, 1, _ => (Jog, 0, 0), aims: !aimsFirst)]), 0, 1);
    }

    // His place comes late, so that he is taken to stand for a moment, and goes again (GaitTracker). It is a known limit, and no more than this.
    [Fact]
    public void AStateThatComesLateIsNoFall()
    {
        var leans = Go(After(3, Jog, 0), 2, t => (t < 0.1 ? 0 : Jog * (1 - Math.Exp(-(t - 0.1) / 0.15)), 0, 0));

        Assert.All(leans, l => Assert.InRange(l.Ahead, -6, 2.5));
    }

    [Fact]
    public void ItIsTheSameWhateverThePicturesAre()
    {
        double At(int picturesASecond)
        {
            var lean = new BodyLean();
            for (var i = 0; i < picturesASecond * 3 / 10; i++)
            {
                lean.Go(Jog, 0, 0, 1.0 / picturesASecond);
            }

            return lean.Ahead;
        }

        Assert.InRange(Math.Abs(At(30) - At(120)), 0, 0.5);
    }

    private static BodyLean Stood()
    {
        var lean = new BodyLean();
        Go(lean, 1, _ => (0, 0, 0));
        return lean;
    }

    /// <summary>One who has gone like this for so long, facing north.</summary>
    private static BodyLean After(double seconds, double speed, double bearing)
    {
        var lean = Stood();
        Go(lean, seconds, _ => (speed, bearing, 0));
        return lean;
    }

    /// <summary>So long goes one as is said for each moment, and how far he leans in each picture.</summary>
    private static List<(double Ahead, double Right)> Go(BodyLean lean, double seconds, Func<double, (double Speed, double Bearing, double Faces)> goes, bool aims = false)
    {
        var leans = new List<(double, double)>();
        for (var i = 0; i < (int)Math.Round(seconds * PicturesASecond); i++)
        {
            var (speed, bearing, faces) = goes((double)i / PicturesASecond);
            lean.Go(speed, bearing, faces, 1.0 / PicturesASecond, aims);
            leans.Add((lean.Ahead, lean.Right));
        }

        return leans;
    }

    private static IEnumerable<(double Ahead, double Right)> Until(List<(double Ahead, double Right)> leans, double seconds) => leans.Take((int)Math.Round(seconds * PicturesASecond));

    private static IEnumerable<(double Ahead, double Right)> From(List<(double Ahead, double Right)> leans, double seconds) => leans.Skip((int)Math.Round(seconds * PicturesASecond));

    private static double Size((double Ahead, double Right) lean) => Math.Sqrt((lean.Ahead * lean.Ahead) + (lean.Right * lean.Right));

    private static double MostStep(List<(double Ahead, double Right)> leans) =>
        leans.Zip(leans.Skip(1), (one, next) => Size((next.Ahead - one.Ahead, next.Right - one.Right))).Max();
}

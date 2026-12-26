namespace Gametest.Rules.Tests;

/// <summary>The gas giant that Fjord World goes round: where it stands, and what it gives.</summary>
public class RingedGiantTests
{
    // The way home, from the silo to the outpost, east and north.
    private static readonly (double X, double Z) Home = (-750, 333);

    private static IEnumerable<uint> Day => Enumerable.Range(0, 480).Select(i => (uint)(i * (long)DayClock.DayLengthMs / 480));

    private static double Between((float X, float Y, float Z) one, (float X, float Y, float Z) other) =>
        double.RadiansToDegrees(Math.Acos(Math.Clamp((one.X * other.X) + (one.Y * other.Y) + (one.Z * other.Z), -1f, 1f)));

    /// <summary>The giant is behind one who walks out; then the other moon is before him, high enough over the plain.</summary>
    [Fact]
    public void OneWhoWalksOutHasTideWorldBeforeHim()
    {
        var way = RingedGiant.SisterWay;
        Assert.Equal(1, Math.Sqrt((way.X * way.X) + (way.Y * way.Y) + (way.Z * way.Z)), 5);
        var aside = double.RadiansToDegrees(Math.Acos(-((way.X * Home.X) + (way.Z * Home.Z)) / Math.Sqrt(((way.X * way.X) + (way.Z * way.Z)) * ((Home.X * Home.X) + (Home.Z * Home.Z)))));
        Assert.InRange(aside, 0, 42);
        Assert.InRange(double.RadiansToDegrees(Math.Asin(way.Y)), 12, 26);
    }

    [Fact]
    public void ItsWayAndItsAxisHaveTheLengthOne()
    {
        foreach (var (x, y, z) in new[] { RingedGiant.Way, RingedGiant.Axis })
        {
            Assert.Equal(1, Math.Sqrt((x * x) + (y * y) + (z * z)), 5);
        }
    }

    [Fact]
    public void OneWhoWalksHomeHasAllOfItsGlobeBeforeHim()
    {
        var way = RingedGiant.Way;
        var aside = double.RadiansToDegrees(Math.Acos(((way.X * Home.X) + (way.Z * Home.Z)) / Math.Sqrt(((way.X * way.X) + (way.Z * way.Z)) * ((Home.X * Home.X) + (Home.Z * Home.Z)))));
        var half = double.RadiansToDegrees(Math.Asin(RingedGiant.Size));
        // The match's camera sees 53 degrees to each side of where it looks, on a screen of 16 to 9.
        Assert.InRange(aside + half, 0, 50);
        // And it is clear of the mountains, that stand to six degrees or so there.
        Assert.True(double.RadiansToDegrees(Math.Asin(way.Y)) - half > 4);
    }

    [Fact]
    public void TheSunNeverGoesBehindIt()
    {
        var reach = double.RadiansToDegrees(Math.Asin(RingedGiant.Size)) * RingedGiant.RingReach;
        Assert.All(Day, at => Assert.True(Between(RingedGiant.Way, DayLight.At(at).ToSun) > reach, $"{at}"));
    }

    [Fact]
    public void ItIsLitFromTheSunsSideAsAMoonIs()
    {
        var way = RingedGiant.Way;
        Assert.Equal(1, RingedGiant.LitShare((-way.X, -way.Y, -way.Z)), 5);
        Assert.Equal(0, RingedGiant.LitShare(way), 5);
        Assert.All(Day, at => Assert.InRange(RingedGiant.LitShare(DayLight.At(at).ToSun), 0.08f, 0.95f));
    }

    [Fact]
    public void ItLightsTheLandOnlyWhenTheSunNoLongerDoes()
    {
        foreach (var at in Day)
        {
            var hour = DayLight.At(at);
            Assert.True(!hour.SunShines || RingedGiant.NightLight(hour) <= 0, $"{at}");
        }

        Assert.InRange(RingedGiant.NightLight(DayLight.At(0)), 0.05f, 0.5f);
    }

    /// <summary>The light goes over from the one to the other in the dark between them: neither is turned while it shines.</summary>
    [Fact]
    public void ItsLightComesGradually()
    {
        var steps = Enumerable.Range(0, 4801).Select(i => RingedGiant.NightLight(DayLight.At((uint)(i * (long)DayClock.DayLengthMs / 4800)))).ToArray();
        Assert.All(steps.Zip(steps.Skip(1)), s => Assert.InRange(Math.Abs(s.First - s.Second), 0, 0.02f));
    }
}

namespace Gametest.Generators.Tests;

/// <summary>The evening's shade comes over one who walks, and does not blink.</summary>
public class SunLeftTests
{
    private static readonly LandHorizon Horizon = new(LandGroundTests.World);

    /// <summary>A place south-west of the outpost where the horizon's own answer is another by a third, half a metre farther on: found by looking for it, as the reviewer did.</summary>
    private static readonly (double X, double Z, double Degrees) Edge = FindEdge();

    [Fact]
    public void AStepAtTheLandsEndIsAGlideAndNotALeap()
    {
        Assert.True(Steps(Edge) > 0.25);
        var left = new SunLeft(Horizon);
        Assert.Equal(At(Edge.X), Follow(left, Edge.X, 0), 1e-9);
        var before = left.Now;
        var most = 0.0;
        for (var frame = 0; frame < 60; frame++)
        {
            var now = Follow(left, Edge.X + 0.5, 1 / 60.0);
            most = Math.Max(most, Math.Abs(now - before));
            before = now;
        }

        Assert.InRange(most, 0.001, 0.06);
        Assert.Equal(At(Edge.X + 0.5), before, 0.005);
    }

    /// <summary>So long after the step there is as much light at every frame rate, and also when one frame took long.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(144)]
    [InlineData(1_000)]
    public void ItTakesAsLongAtEveryFrameRate(int frames)
    {
        var left = new SunLeft(Horizon);
        Follow(left, Edge.X, 0);
        for (var frame = 0; frame < frames; frame++)
        {
            Follow(left, Edge.X + 0.5, 0.2 / frames);
        }

        var (from, to) = (At(Edge.X), At(Edge.X + 0.5));
        Assert.Equal(to + ((from - to) * Math.Exp(-0.2 / SunLeft.GlideSeconds)), left.Now, 1e-6);
    }

    /// <summary>A whole walk out of the sun into the shade, at a run: at 15 frames a second as at 120.</summary>
    [Fact]
    public void AWalkIsTheSameAtEveryFrameRate()
    {
        var (slow, fast) = (Walk(15), Walk(120));
        Assert.True(slow.Max() - slow.Min() > 0.5, $"{slow.Min()} to {slow.Max()}");
        Assert.InRange(slow.Zip(fast, (one, other) => Math.Abs(one - other)).Max(), 0, 0.08);

        // What is left at each fifteenth of a second.
        static double[] Walk(int rate)
        {
            var left = new SunLeft(Horizon);
            var seen = new List<double>();
            for (var frame = 0; frame <= 60 * rate; frame++)
            {
                var now = left.Follow(-1_500 + (8.0 * frame / rate), 40, To(2.2), 2.2, 1.0 / rate);
                if (frame % (rate / 15) == 0)
                {
                    seen.Add(now);
                }
            }

            return [.. seen];
        }
    }

    [Fact]
    public void WhoIsPutSomewhereElseHasTheLightOfThatPlaceAtOnce()
    {
        var left = new SunLeft(Horizon);
        Follow(left, Edge.X + 40, 0);
        Assert.Equal(At(Edge.X), Follow(left, Edge.X, 1 / 60.0), 1e-9);
        // Another hour, too.
        Assert.Equal(1, left.Follow(Edge.X, Edge.Z, (0, 1, 0), 90, 1 / 60.0));
        Assert.Equal(At(Edge.X), Follow(left, Edge.X, 1 / 60.0), 1e-9);
        // And when it was not followed for a while.
        left.Forget();
        Assert.Equal(At(Edge.X + 0.5), Follow(left, Edge.X + 0.5, 1 / 60.0), 1e-9);
        // The coats are at rest after as long a leap.
        Assert.Contains($"LeapMetres = {SunLeft.LeapMetres};", HighlandShaderTests.Read("src/Gametest.Rules/Bodies/LooseCloth.cs"), StringComparison.Ordinal);
    }

    private static double Follow(SunLeft left, double x, double seconds) => left.Follow(x, Edge.Z, To(Edge.Degrees), Edge.Degrees, seconds);

    private static double At(double x) => Leave(x, Edge.Z, Edge.Degrees);

    private static double Leave(double x, double z, double degrees)
    {
        var (east, up, north) = To(degrees);
        return Horizon.Leave(x, z, east, up, north);
    }

    private static double Steps((double X, double Z, double Degrees) at) => Math.Abs(Leave(at.X + 0.5, at.Z, at.Degrees) - Leave(at.X, at.Z, at.Degrees));

    /// <summary>The way to a sun in the west, as it stands when it goes down.</summary>
    private static (double East, double Up, double North) To(double degrees)
    {
        var (up, level) = Math.SinCos(degrees * Math.PI / 180);
        return (-level, up, 0);
    }

    private static (double X, double Z, double Degrees) FindEdge() =>
        (from z in Enumerable.Range(0, 25).Select(i => -410 + (30.0 * i))
         from degrees in new[] { 1.5, 2, 2.5, 3 }
         from i in Enumerable.Range(0, 200)
         select (-1_980 + (0.5 * i), z, degrees)).MaxBy(Steps);
}

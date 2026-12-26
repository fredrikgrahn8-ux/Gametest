using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What the eyes and the lids do by themselves.</summary>
public class GazeTests
{
    private const float Step = 1 / 60f;

    private static List<EyesNow> Run(ulong seed, double seconds, Func<double, (float Left, float Up)> head, bool aims = false)
    {
        var gaze = new Gaze(seed);
        var seen = new List<EyesNow>();
        for (var t = 0.0; t < seconds; t += Step)
        {
            var (left, up) = head(t);
            seen.Add(gaze.Next(Step, left, up, aims));
        }

        return seen;
    }

    [Fact]
    public void TheEyesStayNearWhereTheHeadLooks()
    {
        var seen = Run(3, 60, _ => (0.4f, 0));

        Assert.All(seen, e => Assert.InRange(e.Left, -Gaze.MostAside, Gaze.MostAside));
        Assert.All(seen, e => Assert.InRange(e.Up, -Gaze.MostUp, Gaze.MostUp));
        Assert.InRange(seen.Average(e => e.Left), -0.05, 0.05);
    }

    [Fact]
    public void TheyRestOnSomethingWhileTheHeadSways()
    {
        // The head sways a degree. What the eyes rest on in the world stands still between their leaps.
        var gaze = new Gaze(5);
        var still = 0;
        var before = 0f;
        for (var i = 0; i < 1200; i++)
        {
            var head = 0.017f * MathF.Sin(i * Step * 2);
            var world = head + gaze.Next(Step, head, 0, aims: false).Left;
            still += MathF.Abs(world - before) < 1e-4f ? 1 : 0;
            before = world;
        }

        Assert.InRange(still, 1000, 1200);
    }

    [Fact]
    public void TheyLeapAndDoNotGlide()
    {
        // The head has turned half way round: the eyes are there within a tenth of a second, and are never beyond their reach meanwhile.
        var gaze = new Gaze(1);
        gaze.Next(Step, 0, 0, aims: false);
        for (var i = 0; i < 6; i++)
        {
            Assert.InRange(gaze.Next(Step, 1.5f, 0, aims: false).Left, -Gaze.MostAside, Gaze.MostAside);
        }

        Assert.InRange(gaze.Next(Step, 1.5f, 0, aims: false).Left, -0.3f, 0.3f);
    }

    [Fact]
    public void WhoAimsLooksStraightAlongTheSight() =>
        Assert.All(Run(9, 20, _ => (0, 0), aims: true).Skip(20), e => Assert.InRange(MathF.Abs(e.Left) + MathF.Abs(e.Up), 0, 0.02f));

    [Fact]
    public void OneBlinksAFewTimesAMinuteAndTheEyesAreMostlyOpen()
    {
        var seen = Run(11, 120, _ => (0, 0));
        var blinks = seen.Zip(seen.Skip(1)).Count(p => p.First.Shut < 0.5f && p.Second.Shut >= 0.5f);

        Assert.InRange(blinks, 16, 48);
        Assert.InRange(seen.Count(e => e.Shut > 0.05f) / (double)seen.Count, 0.01, 0.12);
        Assert.Contains(seen, e => e.Shut > 0.98f);
        Assert.All(seen, e => Assert.InRange(e.Shut, 0, 1));
    }

    [Fact]
    public void TwoPeopleDoNotBlinkTogetherAndTheSameSeedIsTheSame()
    {
        var one = Run(1, 30, _ => (0, 0));

        Assert.Equal(one, Run(1, 30, _ => (0, 0)));
        Assert.NotEqual(one, Run(2, 30, _ => (0, 0)));
    }

    [Fact]
    public void ALidFallsFasterThanItRises()
    {
        Assert.InRange(Gaze.ShutAt(0), 0, 0.001f);
        Assert.InRange(Gaze.ShutAt(Gaze.Falls), 0.999f, 1);
        Assert.InRange(Gaze.ShutAt(Gaze.Falls + Gaze.Rests + Gaze.Rises), 0, 0.001f);
        Assert.True(Gaze.Falls < Gaze.Rises);
    }

    [Fact]
    public void ALongFrameIsTakenAsItIs()
    {
        var gaze = new Gaze(4);

        Assert.All(Enumerable.Range(0, 50).Select(_ => gaze.Next(3, 0, 0, aims: false)), e => Assert.True(float.IsFinite(e.Left) && float.IsFinite(e.Up) && e.Shut is >= 0 and <= 1));
    }
}

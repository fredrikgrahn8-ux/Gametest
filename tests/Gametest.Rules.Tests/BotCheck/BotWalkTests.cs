using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck;

public class BotWalkTests
{
    private const int Count = 30;
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Run = TimeSpan.FromSeconds(60);

    // The across-the-border preset's places: (-5 m, 0), (+5 m, 0), and each extra player 1 m further east.
    private static State StartOf(int index) =>
        index == 0 ? new State(-500, 0, 9000) : new State(500 + (100 * (index - 1)), 0, -9000);

    private static IEnumerable<int> Indices(WalkPattern pattern) =>
        Enumerable.Range(0, Count).Where(i => BotWalk.PatternOf(i, Count) == pattern);

    private static List<State> Samples(int index)
    {
        var pattern = BotWalk.PatternOf(index, Count);
        var start = StartOf(index);
        var samples = new List<State>();
        for (var t = TimeSpan.Zero; t <= Run; t += Step)
        {
            samples.Add(BotWalk.At(pattern, index, start, t));
        }

        return samples;
    }

    [Fact]
    public void FourFifthsCrowdAndTheRestCross()
    {
        Assert.Equal(Enumerable.Range(0, 24), Indices(WalkPattern.Crowd));
        Assert.Equal(Enumerable.Range(24, 6), Indices(WalkPattern.Cross));
    }

    [Fact]
    public void ACrowdBotStaysBetweenMinus180AndMinus20Metres()
    {
        foreach (var index in Indices(WalkPattern.Crowd))
        {
            var samples = Samples(index);
            var first = samples.FindIndex(s => s.XCm is >= -18000 and <= -2000);

            // It walks there from its Welcome place within half the run, and stays.
            Assert.InRange(first, 0, samples.Count / 2);
            Assert.All(samples.Skip(first), s => Assert.InRange(s.XCm, -18000, -2000));

            // And it walks the band, not only stands in it.
            Assert.Contains(samples, s => s.XCm < -17000);
        }
    }

    [Fact]
    public void ACrossBotCrossesTheBorderBothWays()
    {
        foreach (var index in Indices(WalkPattern.Cross))
        {
            var samples = Samples(index);
            Assert.True(Entries(samples, s => s.XCm < -2000) >= 2, $"bot {index} is west of -20 m fewer than two times");
            Assert.True(Entries(samples, s => s.XCm > 2000) >= 2, $"bot {index} is east of +20 m fewer than two times");
            Assert.All(samples.SkipWhile(s => s.XCm > 3000), s => Assert.InRange(s.XCm, -3000, 3000));
        }
    }

    [Fact]
    public void NoStepIsFasterThan5MetresASecond()
    {
        for (var index = 0; index < Count; index++)
        {
            var start = StartOf(index);
            var samples = Samples(index);
            Assert.Equal((start.XCm, start.ZCm), (samples[0].XCm, samples[0].ZCm));
            for (var i = 1; i < samples.Count; i++)
            {
                var dx = (double)samples[i].XCm - samples[i - 1].XCm;
                var dz = (double)samples[i].ZCm - samples[i - 1].ZCm;
                Assert.True(Math.Sqrt((dx * dx) + (dz * dz)) <= BotWalk.SpeedCmPerSecond / 10.0, $"bot {index} moves too fast at sample {i}");
            }
        }
    }

    [Fact]
    public void ABotsZStaysWithinPlusMinus100Metres()
    {
        var zs = new HashSet<int>();
        for (var index = 0; index < Count; index++)
        {
            var samples = Samples(index);
            Assert.All(samples, s => Assert.InRange(s.ZCm, -10000, 10000));
            zs.Add(samples[^1].ZCm);
        }

        // Each bot walks on its own z, so the crowd is spread out.
        Assert.True(zs.Count >= 20, $"only {zs.Count} different z among {Count} bots");
    }

    [Fact]
    public void ABotFacesTheWayItWalks()
    {
        var start = new State(0, 0, 0);

        // Heading h faces (sin h, -cos h): walking west, along -x, is -90 degrees.
        var walking = BotWalk.At(WalkPattern.Crowd, 0, start, TimeSpan.FromSeconds(1));
        Assert.Equal(-500, walking.XCm);
        Assert.Equal(-9000, walking.HeadingCentiDegrees);
    }

    private static readonly TimeSpan Fine = TimeSpan.FromMilliseconds(50);

    private static List<State> RoundSamples(int index, State start, TimeSpan run)
    {
        var samples = new List<State>();
        for (var t = TimeSpan.Zero; t <= run; t += Fine)
        {
            samples.Add(BotWalk.At(WalkPattern.Round, index, start, t));
        }

        return samples;
    }

    [Fact]
    public void RoundCrossesAllThreeBorders()
    {
        // One lap is 240 m at 5 m/s: 48 s, and up to 60 m more to reach the loop.
        var samples = RoundSamples(0, new State(-500, 0, 9000), TimeSpan.FromSeconds(300));
        Assert.Contains(samples, s => s.XCm < 0 && s.ZCm < 0);
        Assert.Contains(samples, s => s.XCm >= 0 && s.ZCm < 0);
        Assert.Contains(samples, s => s.XCm >= 0 && s.ZCm >= 0);
        Assert.Contains(samples, s => s.XCm < 0 && s.ZCm >= 0);
        Assert.All(samples.Skip(samples.Count / 2), s => Assert.True(Math.Max(Math.Abs(s.XCm), Math.Abs(s.ZCm)) == 3000));
    }

    [Fact]
    public void RoundStepsAreNoLongerThanTheClients()
    {
        foreach (var index in new[] { 0, 7, 24, 29 })
        {
            var samples = RoundSamples(index, StartOf(index), Run);
            for (var i = 1; i < samples.Count; i++)
            {
                var dx = Math.Abs(samples[i].XCm - samples[i - 1].XCm);
                var dz = Math.Abs(samples[i].ZCm - samples[i - 1].ZCm);

                // Along one axis, except in the sample that turns a corner.
                Assert.True(dx + dz <= (BotWalk.SpeedCmPerSecond / 20) + 1, $"bot {index} moves too far at sample {i}");
            }
        }
    }

    [Fact]
    public void RoundBotsAreSpreadAlongTheLoop()
    {
        var places = new HashSet<(int, int)>();
        for (var index = 0; index < 20; index++)
        {
            var at = BotWalk.At(WalkPattern.Round, index, new State(-500, 0, 0), TimeSpan.FromSeconds(60));
            places.Add((at.XCm, at.ZCm));
        }

        Assert.True(places.Count >= 15, $"only {places.Count} different places among 20 bots");
    }

    [Fact]
    public void PatternOfCornerCrowdsFourFifths()
    {
        Assert.Equal(Enumerable.Range(0, 24), Enumerable.Range(0, Count).Where(i => BotWalk.PatternOf(i, Count, Walk.Corner) == WalkPattern.Crowd));
        Assert.Equal(Enumerable.Range(24, 6), Enumerable.Range(0, Count).Where(i => BotWalk.PatternOf(i, Count, Walk.Corner) == WalkPattern.Round));
    }

    [Fact]
    public void PatternOfWithoutWalkIsUnchanged()
    {
        for (var i = 0; i < Count; i++)
        {
            Assert.Equal(BotWalk.PatternOf(i, Count), BotWalk.PatternOf(i, Count, Walk.Border));
        }
    }

    private static int Entries(List<State> samples, Func<State, bool> inside)
    {
        var entries = 0;
        var was = false;
        foreach (var s in samples)
        {
            var now = inside(s);
            if (now && !was)
            {
                entries++;
            }

            was = now;
        }

        return entries;
    }

    [Fact]
    public void CrowdPutsEveryBotInTheLoadPattern()
    {
        for (var i = 0; i < 300; i++)
        {
            Assert.Equal(WalkPattern.Load, BotWalk.PatternOf(i, 300, Walk.Crowd));
        }
    }

    [Fact]
    public void EveryLoadPositionOnceInTheBandIsInOneDeepestCell()
    {
        var cells = new HashSet<CellKey>();
        for (var i = 0; i < 300; i++)
        {
            var start = StartOf(i);
            for (var t = TimeSpan.Zero; t <= TimeSpan.FromSeconds(300); t += Step)
            {
                var state = BotWalk.At(WalkPattern.Load, i, start, t);

                // Past the walk in from the spawn (150 s is more than the longest walk in: the spawns are up to 300 m east, then 180 m in z, at 5 m/s), the bot is in the band.
                if (t >= TimeSpan.FromSeconds(150))
                {
                    cells.Add(CellKey.Of(CellKey.DeepestLevel, state.XCm, state.ZCm));
                }
            }
        }

        Assert.Equal([new CellKey(3, -1, 0)], cells);
    }
}

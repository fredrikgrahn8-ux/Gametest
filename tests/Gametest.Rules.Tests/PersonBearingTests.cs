using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How a body bears itself by what the rules say of it.</summary>
public class PersonBearingTests
{
    [Fact]
    public void WhoStandsWithNothingStandsUpright()
    {
        Assert.InRange(PersonBearing.Lean(0, false, 0), 0, 1e-9);
        Assert.InRange(PersonBearing.HipsDown(0, false, 0), 0, 1e-9);
        Assert.InRange(PersonBearing.HipsDown(8, false, 0), 0, 1e-9);
    }

    [Fact]
    public void AFasterRunLeansMoreAndALoadLeansMoreStill()
    {
        double[] speeds = [1.5, 5, 8];
        var leans = speeds.Select(s => PersonBearing.Lean(s, false, 0)).ToList();

        Assert.Equal(leans.Order(), leans);
        Assert.InRange(leans[^1] - leans[0], 8, 20);
        Assert.All(speeds, s => Assert.True(PersonBearing.Lean(s, false, 1) > PersonBearing.Lean(s, false, 0.2)));
        Assert.True(PersonBearing.HipsDown(1.5, false, 1) > PersonBearing.HipsDown(1.5, false, 0));
    }

    [Fact]
    public void OnlyACreepIsLow()
    {
        Assert.True(PersonBearing.HipsDown(1.5, true, 0) > 0.1);
        Assert.True(PersonBearing.SeemsToCreep(1.5));
        Assert.False(PersonBearing.SeemsToCreep(0));
        Assert.False(PersonBearing.SeemsToCreep(5 * 0.85));
    }

    [Theory]
    [InlineData(false, 0, Deed.Cuts)]
    [InlineData(false, 1, Deed.Unlocks)]
    [InlineData(false, 2, Deed.Kneels)]
    [InlineData(false, 3, Deed.Lifts)]
    [InlineData(false, 4, Deed.None)]
    [InlineData(true, 0, Deed.Unlocks)]
    [InlineData(true, 2, Deed.Unlocks)]
    public void EveryStepHasItsDeed(bool isRepair, int step, Deed deed) => Assert.Equal(deed, PersonBearing.OfStep(isRepair, step));

    [Fact]
    public void TheLiftGoesUpAllTheWay()
    {
        var down = Enumerable.Range(0, 21).Select(i => PersonBearing.LiftDown(i / 20.0)).ToList();

        Assert.Equal(down.OrderDescending(), down);
        Assert.InRange(down[^1], 0, 1e-9);
    }

    [Fact]
    public void ABreathIsDrawnInBeforeItIsSeen()
    {
        var breath = Enumerable.Range(0, 100).Select(i => PersonBearing.BreathOut(3 + (i / 100.0))).ToList();

        Assert.All(breath.Take(45), b => Assert.InRange(b, 0, 1e-9));
        Assert.InRange(breath.Max(), 0.95, 1);
        Assert.True(PersonBearing.BreathSeconds(1) < PersonBearing.BreathSeconds(0));
        Assert.InRange(PersonBearing.Cold(0, 0, false), 0, 1e-9);
        Assert.True(PersonBearing.Cold(1, 0, false) > 0.5);
    }

    [Fact]
    public void WhoHasStoodForLongLooksAboutAndNeverLeapsWithTheHead()
    {
        foreach (var chance in new[] { 0, 0.37, 0.9 })
        {
            var seen = Enumerable.Range(0, 60 * 60).Select(i => PersonBearing.LooksAbout(i / 60.0, chance)).ToList();

            Assert.All(seen.Take(5 * 60), s => Assert.InRange(Math.Abs(s.Left) + Math.Abs(s.Up), 0, 1e-9));
            Assert.All(seen, s => Assert.InRange(s.Left, -40, 40));
            Assert.True(seen.Max(s => s.Left) - seen.Min(s => s.Left) > 30);
            Assert.All(seen.Zip(seen.Skip(1)), s => Assert.InRange(Math.Abs(s.First.Left - s.Second.Left), 0, 2.4));
        }
    }

    [Fact]
    public void TheLoadThatSlowsTheMostIsTheMost()
    {
        Assert.InRange(PersonBearing.Load(0), 0, 1e-9);
        Assert.InRange(PersonBearing.Load(30_000), 1 - 1e-9, 1);
        Assert.InRange(PersonBearing.Load(90_000), 1 - 1e-9, 1);
    }
}

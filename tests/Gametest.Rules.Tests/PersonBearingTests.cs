using Gametest.Logic.Things;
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

    [Fact]
    public void WhoStrollsIsUprightAndBreathesNearlyAsAtAJog()
    {
        Assert.False(PersonBearing.SeemsToCreep(1.7, strolls: true));
        Assert.Equal(0, PersonBearing.HipsDown(1.7, false, 0));
        Assert.Equal(0, PersonBearing.Lean(1.7, false, 0));

        var (creep, stroll, jog) = (PersonBearing.Strain(1.5, false), PersonBearing.Strain(1.7, true), PersonBearing.Strain(5, false));
        Assert.True(creep < stroll && stroll < jog && jog - stroll < stroll - creep);
        Assert.Equal((0.0, 1.0), (PersonBearing.Strain(0, true), PersonBearing.Strain(8, true)));
    }

    [Theory]
    [InlineData(0, true, true)]
    [InlineData(1.5, false, true)]
    [InlineData(1.7, true, false)]
    [InlineData(5, false, false)]
    public void OneAimsStandingOrCreepingAndAStrollIsNoBetterThanAJog(double speed, bool strolls, bool aims) =>
        Assert.Equal(aims, PersonBearing.CanAim(speed, strolls));

    [Fact]
    public void TheFullLoadIsWhereTheRulesSlowOneNoMore()
    {
        const int full = (int)(PersonBearing.MostKilograms * 1000);

        Assert.Equal(CarriedLoad.SlowestSpeedPermille, CarriedLoad.SpeedPermille(full));
        Assert.True(CarriedLoad.SpeedPermille(full - 1000) > CarriedLoad.SlowestSpeedPermille);
        Assert.Equal(1, PersonBearing.Load(full), 1e-9);
    }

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

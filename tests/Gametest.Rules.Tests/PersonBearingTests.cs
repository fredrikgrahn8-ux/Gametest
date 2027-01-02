using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How a body bears itself by what the rules say of it.</summary>
public class PersonBearingTests
{
    // Into a run one leans, and not away from it: whoever goes sideways or backward is upright but for what is on the back.
    [Fact]
    public void OnlyWhoGoesAheadLeansIntoIt()
    {
        Assert.Equal(PersonBearing.Lean(8, false, 0.5), PersonBearing.Lean(8, false, 0.5, 0));
        Assert.InRange(PersonBearing.Lean(8, false, 0, 45), 5, PersonBearing.Lean(8, false, 0) - 1);
        foreach (var way in new[] { 90, -90, 135, 180 })
        {
            Assert.Equal(PersonBearing.Lean(1, false, 0.5), PersonBearing.Lean(8, false, 0.5, way), 1e-9);
        }
    }

    [Fact]
    public void TheLegsAreToldWhichWay() => Assert.Equal(new Going(5, false, -90), new PersonSeen { Speed = 5, Way = -90 }.Goes);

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

    // Over what he carries. Nobody runs like that: whoever has just stopped sinks as his speed goes.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void HeSinksAQuarterOfAMetre(double load)
    {
        Assert.Equal(PersonBearing.HipsDown(0, false, load) + 0.25, PersonBearing.HipsDown(0, false, load, takesAim: true), 9);
        Assert.Equal(PersonBearing.HipsDown(8, false, load), PersonBearing.HipsDown(8, false, load, takesAim: true), 9);
    }

    // On what is steep the hind knee is near the ground, which rises before the foot: the steeper it is, the less he sinks, and he always sinks some.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(0.4, 1)]
    [InlineData(0.7, 0.7)]
    [InlineData(1, 0.4)]
    [InlineData(3, 0.4)]
    public void WhereItIsSteepHeBracesLess(double rise, double share)
    {
        Assert.Equal(share, PersonBearing.BracesOn(rise), 9);
        Assert.Equal(share * 0.25, PersonBearing.HipsDown(0, false, 0, takesAim: true, rise), 9);
        Assert.Equal(PersonBearing.HipsDown(0, false, 0), PersonBearing.HipsDown(0, false, 0, takesAim: false, rise), 9);
    }

    // Wiring: he leans into the weapon over a moment, and his feet are set farther apart, both only while he takes aim.
    [Fact]
    public void WhoTakesAimLeansIntoItWithTheFeetApart()
    {
        var (figure, stance) = (ClientProject.RepoFile("client", "PersonFigure.cs"), ClientProject.RepoFile("client", "Stance.cs"));
        Assert.Contains("braced = Mathf.Lerp(braced, now.TakesAim ? 1 : 0, isPlaced ? 1 : 1 - Mathf.Exp(-10 * step));", figure, StringComparison.Ordinal);
        Assert.Contains("Math.Min(more, 4) + ((float)PersonBearing.AimsLean * braced), steadied)", figure, StringComparison.Ordinal);
        Assert.Contains("body.Stance.Braces) = ((float)down, now.TakesAim ? (float)PersonBearing.BracesOn(rise) : 0)", figure, StringComparison.Ordinal);
        Assert.Contains("Narrower - ((float)PersonBearing.AimsApart * Braces)", stance, StringComparison.Ordinal);
    }

    // The key counts for one who stands still, and only in his own window: he is no lower there than all others see him.
    [Fact]
    public void WhoHoldsTheCreepKeyAsHeTakesAimSinksNoLower() =>
        Assert.Equal(PersonBearing.HipsDown(0, false, 0, takesAim: true), PersonBearing.HipsDown(0, true, 0, takesAim: true), 9);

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
    [InlineData(0, true)]
    [InlineData(1.7, true)]
    [InlineData(5, true)]
    [InlineData(6.4, true)]
    [InlineData(6.8, false)]
    [InlineData(8, false)]
    public void OneAimsAtEveryPaceButTheRun(double speed, bool aims) => Assert.Equal(aims, PersonBearing.CanAim(speed));

    // The server and the picture mean the same by a run.
    [Fact]
    public void ARunBeginsWhereTheRulesHaveIt()
    {
        Assert.NotEqual(Pace.Run, Paces.FromSpeed(650));
        Assert.Equal(Pace.Run, Paces.FromSpeed(651));
        Assert.Equal(6.5, PersonBearing.RunsFrom);
    }

    // At the edges themselves: 6.5 is a run for who is drawn, and who had the weapon down has it up only under 6.0.
    [Theory]
    [InlineData(6.5, false, true)]
    [InlineData(6.49, false, false)]
    [InlineData(6.0, true, true)]
    [InlineData(5.99, true, false)]
    public void TheWeaponGoesDownFromTheRunAndUpUnderAJog(double speed, bool was, bool isDown)
    {
        Assert.Equal(6.0, PersonBearing.AimsAgainBelow);
        Assert.Equal(isDown, PersonBearing.IsDownForARun(speed, was));
        Assert.Equal(speed < 6.5, PersonBearing.CanAim(speed));
    }

    [Fact]
    public void ARunUphillDoesNotRaiseAndLowerTheWeapon()
    {
        var (isDown, changes) = (false, 0);
        foreach (var speed in Enumerable.Range(0, 40).Select(i => i % 2 == 0 ? 6.3 : 6.7))
        {
            var was = isDown;
            isDown = PersonBearing.IsDownForARun(speed, was);
            changes += isDown == was ? 0 : 1;
        }

        Assert.True(isDown);
        Assert.InRange(changes, 0, 1);
        Assert.False(PersonBearing.IsDownForARun(5.9, isDown));
        // Who has not run aims at the same speed.
        Assert.False(PersonBearing.IsDownForARun(6.3, was: false));
    }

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

    [Fact]
    public void WhoStandsBesideAnotherHasTheWeaponLetDownInAnotherWay()
    {
        var ways = Enumerable.Range(1, 60).Select(PersonBearing.RestsAs).ToList();

        Assert.All(ways, w => Assert.InRange(w, 0, 2));
        Assert.All(ways.Zip(ways.Skip(1)), w => Assert.NotEqual(w.First, w.Second));
        // Four weapons go round by the number, and every one of them is seen in every way.
        Assert.Equal(12, ways.Select((w, i) => (w, i % 4)).Distinct().Count());
    }

    [Fact]
    public void WhoHasStoodForAWhileRestsOnOneFootAndThenOnTheOther()
    {
        foreach (var chance in new[] { 0, 0.37, 0.62, 0.95 })
        {
            var on = Enumerable.Range(0, 60 * 60).Select(i => PersonBearing.Weight(i / 60.0, chance)).ToList();

            Assert.All(on.Take(60), w => Assert.InRange(w, -1e-9, 1e-9));
            Assert.All(on, w => Assert.InRange(w, -1 - 1e-9, 1 + 1e-9));
            Assert.InRange(on.Count(w => w > 0.95), on.Count / 4, on.Count);
            Assert.InRange(on.Count(w => w < -0.95), on.Count / 4, on.Count);
            // Slowly over: from one foot to the other in more than a second.
            Assert.All(on.Zip(on.Skip(1)), w => Assert.InRange(Math.Abs(w.First - w.Second), 0, 1.8 / 60));
        }
    }

    [Fact]
    public void TwoWhoStopTogetherDoNotShiftTheirWeightTogether()
    {
        // As the players' numbers give it.
        static double Chance(int number) => number * 0.6180339887 % 1;
        for (var number = 1; number < 12; number++)
        {
            var apart = Enumerable.Range(0, 600).Select(i => Math.Abs(PersonBearing.Weight(i / 10.0, Chance(number)) - PersonBearing.Weight(i / 10.0, Chance(number + 1)))).Average();

            Assert.True(apart > 0.4, $"{number} and the next are {apart:0.00} apart");
        }
    }
}

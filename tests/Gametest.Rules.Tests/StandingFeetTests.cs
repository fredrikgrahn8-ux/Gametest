using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>What the feet of one who stands do when the body over them turns, moves or starts to walk.</summary>
public class StandingFeetTests
{
    private const double Step = 1 / 60.0;

    private static FootAt[] Wanted(double turn, double x = 0) =>
        [new(x + (0.12 * Math.Cos(turn)), 0.12 * Math.Sin(turn), turn), new(x - (0.12 * Math.Cos(turn)), -0.12 * Math.Sin(turn), turn)];

    private static List<FootAt[]> Run(StandingFeet feet, double seconds, Func<double, FootAt[]> wanted, bool stands = true)
    {
        var seen = new List<FootAt[]>();
        for (var t = 0.0; t < seconds; t += Step)
        {
            var at = wanted(t);
            feet.Next(Step, stands, at);
            seen.Add(at);
        }

        return seen;
    }

    private static double Moved(in FootAt one, in FootAt other) => Math.Sqrt(Math.Pow(one.X - other.X, 2) + Math.Pow(one.Z - other.Z, 2));

    [Fact]
    public void AFootOnTheGroundStaysWhenTheBodySwaysOverIt()
    {
        var seen = Run(new StandingFeet(), 5, t => Wanted(0.05 * Math.Sin(3 * t), 0.02 * Math.Sin(2 * t)));

        Assert.All(seen, s => Assert.InRange(Moved(s[0], seen[0][0]) + Moved(s[1], seen[0][1]), 0, 1e-6));
    }

    [Fact]
    public void WhoTurnsStepsRoundOneFootAtATimeAndEndsWhereTheBodyIs()
    {
        var feet = new StandingFeet();
        Run(feet, 1, _ => Wanted(0));
        var seen = Run(feet, 3, t => Wanted(Math.Min(t, 1) * Math.PI / 2));

        Assert.All(seen, s => Assert.True(Math.Min(s[0].Lift, s[1].Lift) < 1e-9, "one foot stands"));
        Assert.Contains(seen, s => s[0].Lift > 0.03);
        Assert.Contains(seen, s => s[1].Lift > 0.03);
        Assert.InRange(Moved(seen[^1][0], Wanted(Math.PI / 2)[0]), 0, 0.04);
        Assert.InRange(Math.Abs(seen[^1][1].Turn - (Math.PI / 2)), 0, 0.17);

        // What is on the ground does not slide, but for one that is drawn along when the body spins.
        foreach (var (before, now) in seen.Zip(seen.Skip(1)))
        {
            Assert.True(now[0].Lift > 0 || before[0].Lift > 0 || Moved(before[0], now[0]) < 1e-6);
        }
    }

    [Fact]
    public void AStandingFootNeverPointsFarAwayFromTheBody()
    {
        var seen = Run(new StandingFeet(), 2, t => Wanted(9 * t));

        Assert.All(seen.Select((s, i) => Math.Abs(Math.IEEERemainder(s[0].Turn - (9 * i * Step), 2 * Math.PI))), off => Assert.InRange(off, 0, 1.3));
    }

    [Fact]
    public void AWalkTakesTheFeetFromWhereTheyStandWithoutALeap()
    {
        var feet = new StandingFeet();
        var before = Run(feet, 1, _ => Wanted(0))[^1];
        var seen = Run(feet, 0.6, _ => Wanted(0, 0.1), stands: false);

        Assert.InRange(Moved(before[0], seen[0][0]), 0, 0.03);
        Assert.InRange(Moved(seen[^1][0], Wanted(0, 0.1)[0]), 0, 0.002);
    }

    [Fact]
    public void WhoIsPutElsewhereStandsThereAtOnce()
    {
        var feet = new StandingFeet();
        Run(feet, 1, _ => Wanted(0));
        var seen = Run(feet, Step / 2, _ => Wanted(1, 40));

        Assert.InRange(Moved(seen[0][0], Wanted(1, 40)[0]), 0, 1e-9);
    }
}

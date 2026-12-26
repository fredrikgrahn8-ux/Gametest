using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Bodies;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Xunit;
using Xunit.Abstractions;

namespace Gametest.Rules.Tests;

/// <summary>How one who is down is drawn lying: on free ground, beside every wall of the outpost and round the silo.</summary>
public class FallenBodyTests(ITestOutputHelper says)
{
    private static readonly IReadOnlyList<Obstacle> World = SolidWorld.Of(silo: true, outpost: true).Obstacles;

    // What the drawn forms cover, in centimetres: for each tenth of a metre from 0.5 m before the feet to 1.8 m behind them, how far to the left and to the right. Read off the client's own meshes.
    private static readonly (int Left, int Right)[] Man =
    [
        (-37, 35), (-36, 36), (-34, 31), (-32, 27), (-32, 27), (-33, 30), (-33, 31), (-33, 33), (-33, 30), (-32, 26), (-39, 23), (-32, 21), (-26, 19), (-24, 19),
        (-43, 21), (-51, 28), (-50, 38), (-49, 45), (-47, 49), (-47, 50), (-44, 56), (45, 60), (51, 57),
    ];

    private static readonly (int Left, int Right)[] Woman =
    [
        (-26, -11), (-25, 39), (-27, 40), (-28, 30), (-32, 27), (-36, 26), (-37, 26), (-38, 26), (-47, 23), (-48, 17), (-43, 11), (-41, 7), (-41, 3), (-73, -3),
        (-73, -3), (-72, -1), (-73, 9), (-76, 14), (-74, 14), (4, 15), (7, 16), (6, 20), (10, 16),
    ];

    // The one place where nobody can lie: between a bunk house and the peat that is stacked by it one just gets through, and a body is broader than that. There it lies along the gap, a little in the one or the other.
    private static readonly Obstacle Gap = Between(OutpostPlan.Plot("bunk-south").On, OutpostPlan.Solids.First(s => s.Of == "peat").On);

    // The weapon: before and behind its own place, and how far out.
    private static readonly (double Right, double Back)[] Weapon = [(-0.16, 0.23), (0, 0.23), (0, 0), (0.2, 0), (0.1, -0.3), (0.24, -0.58)];

    [Theory]
    [InlineData(0)]
    [InlineData(137.25)]
    [InlineData(-90)]
    public void OnFreeGroundItFallsStraightBackFromTheWayItFaced(double heading)
    {
        var lies = FallenBody.Of(new State(500_000, 500_000, (short)(heading * 100)), 1, World);

        Assert.Equal(new FallenBody(heading, 0, 0, 0.62, 0.25), lies);
        Assert.Equal(-0.9 * Math.Sin(heading * Math.PI / 180), lies.Middle(0.9).X, 9);
        Assert.Equal(0.9 * Math.Cos(heading * Math.PI / 180), lies.Middle(0.9).Z, 9);
    }

    [Fact]
    public void BesideEveryWallNoPartOfItIsInWhatIsSolid()
    {
        var (all, gap, most, moved, wrongs, weapons) = (0, 0, 0.0, 0.0, new List<string>(), new List<string>());
        foreach (var stood in ByTheWalls())
        {
            var number = 1 + (all++ % 2);
            var lies = FallenBody.Of(stood, number, World);
            var far = Math.Sqrt((lies.XMetres * lies.XMetres) + (lies.ZMetres * lies.ZMetres));
            if (Gap.Contains(stood.XCm, stood.ZCm))
            {
                gap++;
                continue;
            }

            (most, moved) = (Math.Max(most, far), moved + far);
            if (InWhat(stood, lies, Body(number)) is { Length: > 0 } what)
            {
                wrongs.Add($"{what}: {stood}, {number}: {lies}");
            }

            if (InWhat(stood, lies, Weapon.Select(p => (Math.Sign(lies.WeaponRight) * (Math.Abs(lies.WeaponRight) + p.Right), lies.WeaponBack + p.Back))) is { Length: > 0 } by)
            {
                weapons.Add($"{by}: {stood}, {number}: {lies}");
            }
        }

        says.WriteLine($"{all} places, {gap} of them in the gap: {wrongs.Count} bodies and {weapons.Count} weapons in something; moved {moved / all:0.00} m, and {most:0.00} m at the most");
        wrongs.Concat(weapons).Take(40).ToList().ForEach(says.WriteLine);
        Assert.InRange(all, 5_000, 200_000);
        Assert.InRange(gap, 1, all / 50);
        Assert.Empty(wrongs);
        Assert.InRange(most, 0.2, 0.5);
        Assert.InRange(weapons.Count, 0, all / 100);
    }

    /// <summary>At the silo, where one works for minutes with the face or the back to it.</summary>
    [Theory]
    [InlineData(0, 180, 90)]
    [InlineData(180, 0, 0)]
    [InlineData(90, 90, 0)]
    [InlineData(-90, 90, 0)]
    public void AtTheSiloItLiesBesideIt(double heading, double mostTurned, double leastTurned)
    {
        // South of it, where the heading 180 has the silo ahead and 0 has it behind.
        var stood = new State(Silo.XCm, Silo.ZCm - (Silo.DepthCm / 2) - 31, (short)(heading * 100));
        foreach (var number in new[] { 1, 2 })
        {
            var lies = FallenBody.Of(stood, number, World);
            says.WriteLine($"{number}: {lies}");
            Assert.Equal("", InWhat(stood, lies, Body(number)));
            Assert.InRange(Math.Abs(Math.IEEERemainder(lies.HeadingDegrees - heading, 360)), leastTurned, mostTurned);
            Assert.InRange(lies.ZMetres, -0.4, 0);
        }
    }

    /// <summary>Two windows that have the player a centimetre or a degree apart see the body lie alike, but for the few places where two ways are as good as each other.</summary>
    [Fact]
    public void ACentimetreChangesNothing()
    {
        var (all, other) = (0, 0);
        foreach (var stood in ByTheWalls().Where((_, i) => i % 7 == 0))
        {
            var (one, two) = (FallenBody.Of(stood, 1, World), FallenBody.Of(stood with { XCm = stood.XCm + 1, HeadingCentiDegrees = (short)Math.Min(18_000, stood.HeadingCentiDegrees + 100) }, 1, World));
            all++;
            other += Math.Abs(Math.IEEERemainder(one.HeadingDegrees - two.HeadingDegrees, 360)) > 25 ? 1 : 0;
        }

        says.WriteLine($"{other} of {all} lie another way");
        Assert.InRange(other, 0, all / 20);
    }

    [Fact]
    public void WhereNothingFitsItIsAsLittleInTheWallsAsCanBe()
    {
        // A cell a metre wide, with walls that are thin.
        Obstacle[] cell = [new(-60, -60, -50, 60), new(50, -60, 60, 60), new(-60, -60, 60, -50), new(-60, 50, 60, 60)];
        var lies = FallenBody.Of(new State(0, 0, 0), 1, cell);

        // It is not put on the other side of one.
        Assert.InRange(Math.Max(Math.Abs(lies.XMetres), Math.Abs(lies.ZMetres)), 0, 0.5);
        Assert.Equal(lies, FallenBody.Of(new State(0, 0, 0), 1, cell));
    }

    [Fact]
    public void ItIsNotMovedThroughAThinWall()
    {
        // Free ground is nearest beyond the board that is close ahead.
        Obstacle[] board = [new(-400, -34, 400, -31), new(-400, 60, 400, 400)];
        foreach (var heading in new[] { 0, 90, 180, -90 })
        {
            Assert.InRange(FallenBody.Of(new State(0, 0, (short)(heading * 100)), 2, board).ZMetres, -0.3, 0.6);
        }
    }

    private static Obstacle Between(OutpostArea house, OutpostArea stack) =>
        new((int)Outpost.XCm + house.EastCm, (int)Outpost.ZCm + stack.SouthCm - 60, (int)Outpost.XCm + stack.WestCm, (int)Outpost.ZCm + stack.NorthCm + 60);

    // Along every side of all that is solid, near it and farther from it, and facing all ways.
    private static IEnumerable<State> ByTheWalls()
    {
        var turn = 0;
        foreach (var on in World)
        {
            foreach (var away in new[] { 31, 80 })
            {
                foreach (var (x, z) in Round(on, away))
                {
                    if (World.Any(s => Math.Max(Math.Max(s.MinXCm - x, x - s.MaxXCm), Math.Max(s.MinZCm - z, z - s.MaxZCm)) < 30))
                    {
                        continue;
                    }

                    for (var heading = -180; heading < 180; heading += 90)
                    {
                        yield return new State(x, z, (short)((heading + (turn++ % 7 * 13)) * 100));
                    }
                }
            }
        }
    }

    private static IEnumerable<(int X, int Z)> Round(Obstacle on, int away)
    {
        for (var x = on.MinXCm - away; x <= on.MaxXCm + away; x += 120)
        {
            yield return (x, on.MinZCm - away);
            yield return (x, on.MaxZCm + away);
        }

        for (var z = on.MinZCm - away; z <= on.MaxZCm + away; z += 120)
        {
            yield return (on.MinXCm - away, z);
            yield return (on.MaxXCm + away, z);
        }
    }

    private static IEnumerable<(double Right, double Back)> Body(int number) =>
        (number % 2 == 1 ? Man : Woman).SelectMany((row, i) => Enumerable.Range(0, 7).SelectMany(n => new[] { 0, 0.05, 0.1 }.Select(b => ((row.Left + ((row.Right - row.Left) * n / 6.0)) / 100, Math.Min(1.76, -0.5 + (0.1 * i) + b)))));

    // What any of these places on the body is in, or nothing.
    private static string InWhat(State stood, FallenBody lies, IEnumerable<(double Right, double Back)> places)
    {
        var turn = lies.HeadingDegrees * Math.PI / 180;
        var near = World.Where(s => stood.XCm > s.MinXCm - 300 && stood.XCm < s.MaxXCm + 300 && stood.ZCm > s.MinZCm - 300 && stood.ZCm < s.MaxZCm + 300).ToArray();
        foreach (var (right, back) in places)
        {
            var x = stood.XCm + (100 * (lies.XMetres + (right * Math.Cos(turn)) - (back * Math.Sin(turn))));
            var z = stood.ZCm + (100 * (lies.ZMetres + (right * Math.Sin(turn)) + (back * Math.Cos(turn))));
            if (near.Any(s => x > s.MinXCm && x < s.MaxXCm && z > s.MinZCm && z < s.MaxZCm))
            {
                var on = near.First(s => x > s.MinXCm && x < s.MaxXCm && z > s.MinZCm && z < s.MaxZCm);
                return $"{right:0.00} right and {back:0.00} back is in {OutpostPlan.Solids.FirstOrDefault(s => s.On.WideCm == on.MaxXCm - on.MinXCm && s.On.DeepCm == on.MaxZCm - on.MinZCm).Of ?? "the silo"}";
            }
        }

        return "";
    }
}

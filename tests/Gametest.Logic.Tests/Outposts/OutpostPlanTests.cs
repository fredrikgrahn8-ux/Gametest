using System.Globalization;
using System.Runtime.CompilerServices;
using Gametest.Logic.Outposts;

namespace Gametest.Logic.Tests.Outposts;

/// <summary>The outpost's plan: that one gets where one is going, in a heavy suit and two abreast, and that the rules and the file of places agree with it.</summary>
public class OutpostPlanTests
{
    // The grid that ways are looked for on, in centimetres.
    private const int Cell = 20;
    private const int Half = 6_400 / Cell;

    [Fact]
    public void TheRulesPlacesAreThePlans()
    {
        foreach (var stand in OutpostPlan.Stands)
        {
            var spot = Outpost.Spots.Single(s => string.Equals(s.Place.ToString(), stand.Name, StringComparison.OrdinalIgnoreCase));
            Assert.Equal((Outpost.XCm + stand.XCm, Outpost.ZCm + stand.ZCm), (spot.XCm, spot.ZCm));
        }

        Assert.Equal((OutpostPlan.TownCm, OutpostPlan.ReachCm), (Outpost.RadiusCm, Outpost.ReachCm));
    }

    [Fact]
    public void AllOfItStandsWithinTheTown()
    {
        foreach (var solid in OutpostPlan.Solids)
        {
            foreach (var (x, z) in new[] { (solid.On.WestCm, solid.On.SouthCm), (solid.On.EastCm, solid.On.SouthCm), (solid.On.WestCm, solid.On.NorthCm), (solid.On.EastCm, solid.On.NorthCm) })
            {
                Assert.True(Math.Sqrt(((double)x * x) + ((double)z * z)) < OutpostPlan.TownCm + 800, $"{solid.Of} at {x}, {z}");
            }

            Assert.True(solid.On.WideCm > 0 && solid.On.DeepCm > 0 && solid.HighCm > 0, solid.Of);
        }
    }

    [Fact]
    public void NoTwoPlacesAreReachedFromTheSamePoint()
    {
        foreach (var (a, i) in OutpostPlan.Stands.Select((s, i) => (s, i)))
        {
            foreach (var b in OutpostPlan.Stands.Skip(i + 1))
            {
                Assert.True(Math.Sqrt(Math.Pow(a.XCm - b.XCm, 2) + Math.Pow(a.ZCm - b.ZCm, 2)) > 2 * OutpostPlan.ReachCm, $"{a.Name} and {b.Name}");
            }
        }
    }

    [Theory]
    [InlineData("board", "board", 60, 220)]
    [InlineData("counter", "counter", 60, 200)]
    [InlineData("locker", "depot", 60, 300)]
    [InlineData("bank", "bank", 60, 160)]
    public void OneStandsBeforeWhatOneUsesAndReachesIt(string place, string solid, int least, int most)
    {
        var stand = OutpostPlan.Stands.First(s => s.Name == place);
        Assert.True(OutpostPlan.HasRoom(stand.XCm, stand.ZCm), place);
        Assert.InRange(OutpostPlan.Solids.Where(s => s.Of == solid).Min(s => s.On.From(stand.XCm, stand.ZCm)), least, most);
    }

    [Theory]
    [InlineData("board", OutpostPlan.BodyCm)]
    [InlineData("counter", OutpostPlan.BodyCm)]
    [InlineData("locker", OutpostPlan.BodyCm)]
    [InlineData("gate", 2 * OutpostPlan.BodyCm)]
    [InlineData("bank", OutpostPlan.BodyCm)]
    public void AHeavySuitGetsFromTheLandToEachPlace(string place, int bodyCm)
    {
        var stand = OutpostPlan.Stands.First(s => s.Name == place);
        Assert.Contains((stand.XCm / Cell, stand.ZCm / Cell), Reached((6_200 / Cell, -2_500 / Cell), bodyCm));
    }

    /// <summary>The evening's ways, each a row of points: straight where that is said, and else with the one bend that a house in between asks for.</summary>
    public static TheoryData<string, int[]> Ways => new()
    {
        { "the arrival to the board", [2_300, -1_500, 3_000, -1_500] },
        { "the board to the lockers", [3_000, -1_500, -1_500, -2_000] },
        { "the arrival to the lockers", [2_300, -1_500, -1_500, -2_000] },
        { "the lockers to the gate", [-1_500, -2_000, 5_400, -2_400] },
        { "the gate to the counter", [5_400, -2_400, -500, 1_500] },
        { "the board to the counter", [3_000, -1_500, -500, 1_500] },
        { "the pad to the counter, through the gap", [3_600, -100, 2_110, 100, -500, 1_500] },
        { "the counter to the bank, past the lander's nose", [-500, 1_500, 600, 900, 1_000, 2_800] },
    };

    /// <summary>One walks from each of the evening's places to the next as the crow flies, a metre wide with a crate in one's arms: no pile may ever stand there again.</summary>
    [Theory]
    [MemberData(nameof(Ways))]
    public void TheEveningsWaysAreFree(string way, int[] points)
    {
        const int WideCm = 100;
        for (var leg = 0; leg + 3 < points.Length; leg += 2)
        {
            var (x, z, dx, dz) = (points[leg], points[leg + 1], points[leg + 2] - points[leg], points[leg + 3] - points[leg + 1]);
            foreach (var i in Enumerable.Range(0, 401))
            {
                var (atX, atZ) = (x + (dx * i / 400.0), z + (dz * i / 400.0));
                Assert.True(OutpostPlan.HasRoom(atX, atZ, WideCm), string.Create(CultureInfo.InvariantCulture, $"{way}: something stands at {atX:0}, {atZ:0}"));
            }
        }
    }

    /// <summary>The ways end where the places are, so that a place that is moved takes its way with it.</summary>
    [Fact]
    public void TheWaysGoBetweenThePlaces()
    {
        var ends = Ways.Select(w => (int[])w[1]).SelectMany(p => new[] { (p[0], p[1]), (p[^2], p[^1]) }).ToHashSet();
        Assert.All(OutpostPlan.Stands.Where(s => s.Name is "board" or "locker" or "gate" or "counter" or "bank" or "plate"), s => Assert.Contains((s.XCm, s.ZCm), ends));
    }

    /// <summary>Nobody walks along a line: whoever leaves the board anywhere within its reach still gets to the lockers without going round a pile.</summary>
    [Fact]
    public void NothingLiesBetweenTheBoardAndTheLockers()
    {
        Assert.DoesNotContain(OutpostPlan.Solids, s => s.On.EastCm > -1_200 && s.On.WestCm < 2_900 && s.On.NorthCm > -2_000 && s.On.SouthCm < -1_300);
    }

    /// <summary>The board is read from the yard, where the evening begins, and from the gate, where one comes home: nothing stands before it as high as a chest.</summary>
    [Theory]
    [InlineData(2_300, -1_500)]
    [InlineData(5_400, -2_400)]
    public void NothingStandsBeforeTheBoard(int xCm, int zCm)
    {
        var board = OutpostPlan.Plot("board").On;
        foreach (var z in Enumerable.Range(0, 11).Select(i => board.SouthCm + 30 + ((board.DeepCm - 60) * i / 10.0)))
        {
            var face = xCm < board.WestCm ? board.WestCm - 30 : board.EastCm + 30;
            Assert.All(Enumerable.Range(0, 201), i => Assert.DoesNotContain(OutpostPlan.Solids, s => s.HighCm > 120 && s.On.From(xCm + ((face - xCm) * i / 200.0), zCm + ((z - zCm) * i / 200.0)) <= 0));
        }
    }

    /// <summary>Before the bank's mouth nothing stands as far as one reaches: people queue there, with cells that weigh.</summary>
    [Fact]
    public void ItIsOpenBeforeTheBank()
    {
        var stand = OutpostPlan.Stands.First(s => s.Name == "bank");
        var before = new OutpostArea(stand.XCm - 150, stand.ZCm - OutpostPlan.ReachCm, stand.XCm + 150, stand.ZCm + 60);
        Assert.DoesNotContain(OutpostPlan.Solids, s => s.On.WestCm < before.EastCm && s.On.EastCm > before.WestCm && s.On.SouthCm < before.NorthCm && s.On.NorthCm > before.SouthCm);
    }

    [Fact]
    public void TwoMeetInTheYardOnTheWayToTheCounterAndTheLockers()
    {
        var reached = Reached((6_200 / Cell, -2_500 / Cell), 2 * OutpostPlan.BodyCm);
        Assert.Contains((-500 / Cell, 700 / Cell), reached);
        Assert.Contains((-1_000 / Cell, -2_000 / Cell), reached);
    }

    [Fact]
    public void EveryDoorIsWideEnoughAndHasRoomBeforeIt()
    {
        foreach (var door in OutpostPlan.Doors)
        {
            Assert.True(door.WideCm >= OutpostPlan.BodyCm, door.Of);
            Assert.True(door.HighCm >= 200, door.Of);
            Assert.True(OutpostPlan.HasRoom(door.XCm - (75 * door.InX), door.ZCm - (75 * door.InZ)), door.Of);
        }
    }

    [Fact]
    public void ThePlacesInTheFileAreThePlans()
    {
        var lines = File.ReadAllLines(Path.Combine(Root(), "src", "Gametest.Generators", "Outpost", "places.tsv")).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).ToArray();
        Assert.Equal(
            OutpostPlan.Stands.Select(s => (s.Name, s.XCm, s.ZCm, OutpostPlan.ReachCm)),
            lines.Select(l => (l[0], int.Parse(l[1], CultureInfo.InvariantCulture), int.Parse(l[2], CultureInfo.InvariantCulture), int.Parse(l[3], CultureInfo.InvariantCulture))));
    }

    private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", ".."));

    /// <summary>All the cells that a round body gets to from one.</summary>
    private static HashSet<(int X, int Z)> Reached((int X, int Z) from, int bodyCm)
    {
        var reached = new HashSet<(int X, int Z)> { from };
        var next = new Queue<(int X, int Z)>(reached);
        while (next.TryDequeue(out var here))
        {
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var there = (X: here.X + dx, Z: here.Z + dz);
                if (Math.Abs(there.X) <= Half && Math.Abs(there.Z) <= Half && !reached.Contains(there) && OutpostPlan.HasRoom(there.X * Cell, there.Z * Cell, bodyCm))
                {
                    reached.Add(there);
                    next.Enqueue(there);
                }
            }
        }

        return reached;
    }
}

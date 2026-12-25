using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Gametest.Generators.Tests;

/// <summary>The outpost's plan: that one gets where one is going, in a heavy suit and two abreast, and that the forms keep to it.</summary>
public class OutpostPlanTests
{
    // The grid that ways are looked for on, in centimetres.
    private const int Cell = 20;
    private const int Half = 6_400 / Cell;

    // A person's own height, with a hand's breadth over it.
    private const float HeadMetres = 1.95f;

    private static readonly Func<double, double, double> Slope = OutpostSlope.Height;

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

    /// <summary>Where one may go nothing hangs so low that one walks into it, and nothing stands that the plan does not have.</summary>
    [Fact]
    public void WhatIsSeenKeepsToThePlan()
    {
        var form = OutpostForm.Build(Slope, 0);
        var stray = new Dictionary<string, (int Count, Vector3 Worst, double By)>();
        foreach (var piece in form.Pieces.Where(p => p.Key != "yard"))
        {
            var positions = piece.Mesh.Mesh.Positions;
            for (var i = 0; i < positions.Length; i += 3)
            {
                var at = new Vector3(positions[i], positions[i + 1], positions[i + 2]);
                var over = at.Y - Slope(at.X, at.Z);
                var out_ = OutpostPlan.Solids.Min(s => s.On.From(100 * at.X, 100 * at.Z));
                // A step to a door, a foot of a wall and a sill may stand out; what is over one's head may be anywhere.
                if (over is > 0.45 and < HeadMetres && out_ > 50 && (!stray.TryGetValue(piece.Key, out var worst) || out_ > worst.By))
                {
                    stray[piece.Key] = (stray.GetValueOrDefault(piece.Key).Count + 1, at, out_);
                }
            }
        }

        Assert.True(stray.Count == 0, string.Join("; ", stray.Select(s => $"{s.Key}: {s.Value.Count}, {s.Value.By:F0} cm out at {s.Value.Worst}")));
    }

    [Fact]
    public void ALampHasANumberOfItsOwnAndLightsTheYardFromOverOnesHead()
    {
        var lamps = OutpostForm.Build(Slope, 0).Lamps;
        Assert.Equal(lamps.Count, lamps.Select(l => l.Number).Distinct().Count());
        Assert.All(lamps, l => Assert.InRange(l.At.Y - Slope(l.At.X, l.At.Z), 1.9, 24));
        Assert.Equal(lamps.OrderBy(l => l.Number).Select(l => l.Number), OutpostForm.Build(Slope, 2).Lamps.OrderBy(l => l.Number).Select(l => l.Number));
        Assert.Single(lamps, l => l.Sort == OutpostLampSort.Beacon);
    }

    /// <summary>Whoever sells is lit from before, where the one who buys sees it: by a lamp that is lit in every look, near the middle of its cone. The others reach that face from behind, or with the last of their cones.</summary>
    [Fact]
    public void ALampBetweenThemFallsOnTheFaceAndTheHandsOfWhoeverSells()
    {
        var form = OutpostForm.Build(Slope, 0);
        var plot = OutpostPlan.Plot("weigh");
        var floor = (float)Slope(plot.AtXCm / 100.0, plot.AtZCm / 100.0) + 0.07f;
        // As the client has it (OutpostTown.SellerAt): 8.05 m along the house and 1.25 m in from its front, with the counter's plate before her.
        var feet = new Vector3((plot.On.WestCm / 100f) + 8.05f, floor, (plot.On.SouthCm / 100f) + 1.25f);
        var lamp = form.Lamps.Single(l => l.Number == 21);

        Assert.True(lamp.IsFirst);
        foreach (var lit in new[] { feet + new Vector3(0, 1.6f, -0.1f), feet + new Vector3(0, 1.06f, -0.47f) })
        {
            var way = lit - lamp.At;
            Assert.True(way.Z > 0.2f, $"it hangs {way.Z} m before {lit}");
            Assert.InRange(way.Length(), 0.4f, 0.7f * lamp.Reach);
            Assert.InRange(MathF.Acos(Vector3.Dot(Vector3.Normalize(way), lamp.Way)) * 180 / MathF.PI, 0, 0.75f * lamp.Spread);
        }
    }

    private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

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

/// <summary>How open it is to the sky, and how much light there is from the lamps.</summary>
public class OutpostSkyTests
{
    private static readonly Func<double, double, double> Level = (_, _) => 0;

    [Fact]
    public void ItIsOpenInTheYardDarkUnderTheDeepRoofAndDarkerInTheRoom()
    {
        var sky = OutpostSky.Of(OutpostForm.Build(Level, 2), Level);
        var yard = sky.Open(new Vector3(8, 1.5f, -6));
        var roofed = sky.Open(new Vector3(-7, 1.5f, 15.4f));
        var room = sky.Open(new Vector3(-3, 1.5f, 22));
        Assert.InRange(yard, 0.85f, 1f);
        Assert.InRange(roofed, 0.02f, 0.5f);
        Assert.True(room < 0.5f * roofed, $"{room} in the room and {roofed} under the roof");
        Assert.InRange(sky.Open(new Vector3(8, 12, -6)), 0.97f, 1f);
    }

    [Fact]
    public void ALampLightsWhatItSeesAndNotWhatIsBehindAWall()
    {
        var form = OutpostForm.Build(Level, 2);
        var sky = OutpostSky.Of(form, Level);
        var counter = form.Lamps.First(l => l.Number == 1).At;
        Assert.True(Lit(sky, counter - new Vector3(0, 1.2f, 0)) > 0.15f);
        Assert.Equal(0, Lit(sky, new Vector3(-6, 1.2f, 27.5f)), 0.02f);
    }

    private static float Lit(OutpostSky sky, Vector3 at)
    {
        var cell = (at - OutpostSky.From) / OutpostSky.Cell;
        return sky.Bytes[(2 * (((((int)cell.Z * OutpostSky.High) + (int)cell.Y) * OutpostSky.Wide) + (int)cell.X)) + 1] / 255f;
    }
}

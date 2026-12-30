using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What is drawn of the outpost keeps to its plan, and a heavy suit and two abreast get about in it. The rest of the plan is tested with the rules (Gametest.Logic.Tests), where the mutation run sees it.</summary>
public class OutpostPlanTests
{
    // The grid that ways are looked for on, in centimetres.
    private const int Cell = 20;
    private const int Half = 6_400 / Cell;

    // A person's own height, with a hand's breadth over it.
    private const float HeadMetres = 1.95f;

    private static readonly Func<double, double, double> Slope = OutpostSlope.Height;

    // These two stand here because the mutation run runs all of the Logic tests for each change in the plan, and these take half a minute.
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

    [Fact]
    public void TwoMeetInTheYardOnTheWayToTheCounterAndTheLockers()
    {
        var reached = Reached((6_200 / Cell, -2_500 / Cell), 2 * OutpostPlan.BodyCm);
        Assert.Contains((-500 / Cell, 700 / Cell), reached);
        Assert.Contains((-1_000 / Cell, -2_000 / Cell), reached);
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

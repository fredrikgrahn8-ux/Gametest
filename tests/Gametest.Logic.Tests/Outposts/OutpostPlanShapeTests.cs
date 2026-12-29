using Gametest.Logic.Outposts;

namespace Gametest.Logic.Tests.Outposts;

/// <summary>How the parts of the outpost's plan hang together: what stands on which ground, where one goes in, what is roofed, and that nothing has a hole in it.</summary>
public class OutpostPlanShapeTests
{
    // Every plot that is not one of the things in the open is a house: a new one is asked for its walls, roof and door.
    private static readonly string[] Houses =
        [.. OutpostPlan.Plots.Where(p => p.Sort is not (OutpostSort.Mast or OutpostSort.Board or OutpostSort.Gate or OutpostSort.Plate or OutpostSort.Bank)).Select(p => p.Key)];

    // The solids, composed anew each time they are asked for. The plan keeps them in a value that is made once in a process,
    // and the mutation run ties the code that makes such a value to the one test that happened to come first: a changed wall
    // would pass every rule below unasked. Only rules are asked of this list; it is compared with nothing.
    private static IReadOnlyList<OutpostSolid> Composed => OutpostPlan.ComposeSolids();

    private static IEnumerable<OutpostSolid> Of(string name) => Composed.Where(s => s.Of == name);

    [Fact]
    public void ARectangleKnowsItsSizeAndHowFarAPointIsFromIt()
    {
        var area = new OutpostArea(100, 200, 400, 600);

        Assert.Equal((300, 400), (area.WideCm, area.DeepCm));
        Assert.Equal(0, area.From(250, 400));
        Assert.Equal(50, area.From(50, 400));
        Assert.Equal(70, area.From(470, 400));
        Assert.Equal(30, area.From(250, 170));
        Assert.Equal(40, area.From(250, 640));
        Assert.Equal(50, area.From(70, 160), 9);
        Assert.Equal(50, area.From(430, 640), 9);
    }

    [Fact]
    public void ABodyHasRoomWhereNothingStandsWithinHalfItsBreadth()
    {
        var last = OutpostPlan.Solids.MaxBy(s => s.On.EastCm);
        var (east, z) = (last.On.EastCm, (last.On.SouthCm + last.On.NorthCm) / 2);

        Assert.True(OutpostPlan.HasRoom(east + 40, z, 80));
        Assert.False(OutpostPlan.HasRoom(east + 39, z, 80));
        Assert.True(OutpostPlan.HasRoom(east + (OutpostPlan.BodyCm / 2), z));
        Assert.False(OutpostPlan.HasRoom(east + (OutpostPlan.BodyCm / 2) - 1, z));
        Assert.False(OutpostPlan.HasRoom(east - 1, z, 1));
    }

    [Fact]
    public void EveryPlotIsFoundByItsNameAndNoOtherIs()
    {
        Assert.All(OutpostPlan.Plots, p => Assert.Same(p, OutpostPlan.Plot(p.Key)));
        Assert.Throws<InvalidOperationException>(() => OutpostPlan.Plot("chapel"));
    }

    [Fact]
    public void EveryRectangleOfThePlanHasASize()
    {
        var all = OutpostPlan.Plots.Select(p => p.On).Concat(OutpostPlan.Roofs.Select(r => r.Over)).Concat(OutpostPlan.Terraces).Concat(OutpostPlan.Laid).Append(OutpostPlan.Yard);

        Assert.All(all, a => Assert.True(a.WideCm > 0 && a.DeepCm > 0, $"{a}"));
        Assert.All(Composed, s => Assert.True(!string.IsNullOrWhiteSpace(s.Of) && s.On.WideCm > 0 && s.On.DeepCm > 0 && s.HighCm > 0, $"{s}"));
        // What is not a house, a wall or the yard's edge is a thing put down: nothing of it is as long as 9 m.
        Assert.All(Composed.Where(s => !Houses.Contains(s.Of) && s.Of is not ("wall" or "terrace")), s => Assert.True(s.On.WideCm < 900 && s.On.DeepCm < 900, $"{s}"));
    }

    /// <summary>What carries a plot's name stands on that plot's ground, or under its roof or at its eave: the eaves are not counted as ground.</summary>
    [Fact]
    public void WhatCarriesAPlotsNameStandsOnItsGroundOrUnderItsRoof()
    {
        foreach (var plot in OutpostPlan.Plots)
        {
            var under = OutpostPlan.Roofs.Where(r => r.Of == plot.Key).Select(r => r.Over).Prepend(plot.On).ToList();
            Assert.All(Of(plot.Key), s => Assert.Contains(under, a => Holds(a, s.On) || Between(a, s.On) <= 60));
        }

        // The counter, what is on it and the scale beside it are under the weigh house's deep roof.
        Assert.All(Of("counter").Concat(Of("scale")), s => Assert.Contains(OutpostPlan.Roofs, r => r.Of == "weigh" && Holds(r.Over, s.On)));
    }

    /// <summary>A plot's floor is level with the ground where one comes to it: at its door, or where one stands at it (the counter, the lockers).</summary>
    [Fact]
    public void APlotsFloorIsLevelAtItsDoor()
    {
        foreach (var door in OutpostPlan.Doors)
        {
            var plot = OutpostPlan.Plot(door.Of);
            var ways = OutpostPlan.Stands.Select(s => (s.XCm, s.ZCm)).Prepend((door.XCm, door.ZCm));
            Assert.True(ways.Min(w => Apart(w.XCm, w.ZCm, plot.AtXCm, plot.AtZCm)) <= 200, door.Of);
        }

        Assert.All(OutpostPlan.Plots, p => Assert.InRange(p.On.From(p.AtXCm, p.AtZCm), 0, 300));
    }

    /// <summary>A house's door is in one of its sides, and the way in leads from outside into it; the gate's leads into the town.</summary>
    [Fact]
    public void OneGoesInThroughADoorFromOutside()
    {
        foreach (var door in OutpostPlan.Doors.Where(d => d.Of != "gate"))
        {
            var on = OutpostPlan.Plot(door.Of).On;
            Assert.True(on.From(door.XCm, door.ZCm) == 0 && (door.XCm == on.WestCm || door.XCm == on.EastCm || door.ZCm == on.SouthCm || door.ZCm == on.NorthCm), door.Of);
            Assert.True(on.From(door.XCm + (50 * door.InX), door.ZCm + (50 * door.InZ)) == 0, door.Of);
            Assert.True(on.From(door.XCm - (50 * door.InX), door.ZCm - (50 * door.InZ)) > 0, door.Of);
        }

        var gate = OutpostPlan.Doors.Single(d => d.Of == "gate");
        var stand = OutpostPlan.Stands.Single(s => s.Name == "gate");
        Assert.Equal((stand.XCm, stand.ZCm), (gate.XCm, gate.ZCm));
        Assert.True(Apart(gate.XCm + (100 * gate.InX), gate.ZCm + (100 * gate.InZ), 0, 0) < Apart(gate.XCm, gate.ZCm, 0, 0), "the way in at the gate leads into town");
    }

    /// <summary>Every house has a roof over all its ground, its ridge above its eaves and along the longer side, and the door goes under the eaves.</summary>
    [Fact]
    public void EveryHouseIsRoofed()
    {
        foreach (var house in Houses)
        {
            var on = OutpostPlan.Plot(house).On;
            var roof = OutpostPlan.Roofs.First(r => r.Of == house);
            Assert.True(Holds(roof.Over, on), house);
            // The walls go up to the eaves, and nothing of the house higher.
            Assert.Equal(roof.EavesCm, Of(house).Max(s => s.HighCm));
            Assert.True(OutpostPlan.Doors.Single(d => d.Of == house).HighCm <= roof.EavesCm, house);
        }

        Assert.All(OutpostPlan.Roofs, r => Assert.True(r.RidgeCm > r.EavesCm && r.RunsEast == (r.Over.WideCm > r.Over.DeepCm), $"{r}"));
    }

    [Fact]
    public void TheHousesWallsFillTheirPlots()
    {
        // The weigh house is the lander, drawn in at both ends: the middle of each of its sides is solid, its corners are not.
        foreach (var house in Houses)
        {
            var on = OutpostPlan.Plot(house).On;
            var (x, z) = ((on.WestCm + on.EastCm) / 2, (on.SouthCm + on.NorthCm) / 2);
            var eaves = OutpostPlan.Roofs.First(r => r.Of == house).EavesCm;
            // And there the wall goes up to the eaves.
            Assert.All(
                new[] { (x, on.SouthCm + 10), (x, on.NorthCm - 10), (on.WestCm + 10, z), (on.EastCm - 10, z), (x, z) },
                p => Assert.True(Of(house).Any(s => s.HighCm == eaves && s.On.From(p.Item1, p.Item2) == 0), $"{house} at {p}"));
        }

        var lander = OutpostPlan.Plot("weigh").On;
        Assert.False(IsSolid("weigh", lander.WestCm + 10, lander.SouthCm + 10) || IsSolid("weigh", lander.EastCm - 10, lander.NorthCm - 10));
    }

    /// <summary>The lander's two legs stand at the two ends of its deep roof, and between them it stands on nothing.</summary>
    [Fact]
    public void TheWeighHouseHasTwoLegsAtTheEndsOfItsDeepRoof()
    {
        var on = OutpostPlan.Plot("weigh").On;
        var deep = OutpostPlan.Roofs.Single(r => r.Of == "weigh" && r.Over.SouthCm < on.SouthCm).Over;
        var legs = Of("weigh").Where(s => s.On.NorthCm <= on.SouthCm).OrderBy(s => s.On.WestCm).ToList();

        Assert.Equal(2, legs.Count);
        Assert.InRange(legs[0].On.WestCm - deep.WestCm, 0, 150);
        Assert.InRange(deep.EastCm - legs[1].On.EastCm, 0, 150);
    }

    /// <summary>The depot's posts stand in a row under its roof, before the side that the lockers are on, from one end of it to the other.</summary>
    [Fact]
    public void TheDepotsPostsStandAlongTheLockers()
    {
        var on = OutpostPlan.Plot("depot").On;
        var posts = Of("depot").Where(s => s.On.WestCm >= on.EastCm).ToList();

        Assert.Equal(OutpostPlan.DepotPosts.Length, posts.Count);
        Assert.All(posts, p => Assert.True(p.On.WestCm - on.EastCm >= OutpostPlan.BodyCm && p.On.WideCm <= 100 && p.On.DeepCm <= 100, $"{p}"));
        Assert.InRange(posts.Min(p => p.On.SouthCm) - on.SouthCm, -50, 50);
        Assert.InRange(on.NorthCm - posts.Max(p => p.On.NorthCm), -50, 50);
    }

    [Fact]
    public void OnTheCounterStandsTheDrumAndBesideItTheScale()
    {
        var counter = Of("counter").MaxBy(s => s.On.WideCm);
        var drum = Of("counter").MinBy(s => s.On.WideCm);
        var scale = Assert.Single(Of("scale"));

        Assert.True(Holds(counter.On, drum.On) && drum.HighCm > counter.HighCm);
        Assert.InRange(scale.On.WestCm - counter.On.EastCm, 0, 100);
        Assert.True(scale.On.WideCm <= 100 && scale.On.DeepCm <= 100, $"{scale}");
        // Before the wall, not out in the yard.
        Assert.InRange(OutpostPlan.Plot("weigh").On.SouthCm - counter.On.NorthCm, -10, 10);
    }

    /// <summary>The mast rises over every roof from a low drum round its foot; the bank's mouth and the bell behind it stand in a low ring.</summary>
    [Theory]
    [InlineData("mast")]
    [InlineData("bank")]
    public void WhatIsRoundIsRoundAllTheWay(string name)
    {
        var on = OutpostPlan.Plot(name).On;
        var (x, z) = ((on.WestCm + on.EastCm) / 2.0, name == "bank" ? OutpostPlan.BankZCm : (on.SouthCm + on.NorthCm) / 2.0);
        // The low drum: what is about the middle, reaches farthest from it and is no higher than a person's chest.
        var round = Of(name).Where(s => Math.Abs(((s.On.WestCm + s.On.EastCm) / 2.0) - x) <= 1 && Math.Abs(((s.On.SouthCm + s.On.NorthCm) / 2.0) - z) <= 1 && s.HighCm < 200).ToList();
        var radius = round.Max(s => s.On.WideCm) / 2.0;

        Assert.True(radius >= 100, $"{name}: {radius}");
        for (var degrees = 0; degrees < 360; degrees += 5)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            Assert.Contains(round, s => s.On.From(x + (0.85 * radius * cos), z + (0.85 * radius * sin)) == 0);
        }

        // Nowhere more than a hand's breadth outside it.
        Assert.All(round, s => Assert.True(Apart(s.On.EastCm, s.On.NorthCm, x, z) <= radius + 10, $"{name}: {s}"));
    }

    [Fact]
    public void TheMastIsTheHighestThingThatStopsABody()
    {
        var mast = Of("mast").Max(s => s.HighCm);

        Assert.All(Composed.Where(s => s.Of != "mast"), s => Assert.True(s.HighCm < mast, $"{s}"));
    }

    /// <summary>One reads the board from the yard as from the gate: it spans from one post to the other, and the posts stand higher.</summary>
    [Fact]
    public void TheBoardStandsAcrossTheWayFromPostToPost()
    {
        var on = OutpostPlan.Plot("board").On;
        var x = (on.WestCm + on.EastCm) / 2;
        var panel = Of("board").MaxBy(s => s.On.DeepCm);
        var posts = Of("board").Where(s => s != panel).ToList();
        var south = posts.MinBy(s => s.On.SouthCm);
        var north = posts.MaxBy(s => s.On.NorthCm);

        Assert.True(panel.On.DeepCm > on.DeepCm * 9 / 10);
        for (var z = on.SouthCm + 5; z <= on.NorthCm - 5; z += 5)
        {
            Assert.True(IsSolid("board", x, z), $"at {z}");
        }

        Assert.True(south.HighCm > panel.HighCm && south.On.DeepCm < 50 && south.On.NorthCm < on.SouthCm + 100);
        Assert.True(north.HighCm > panel.HighCm && north.On.DeepCm < 50 && north.On.SouthCm > on.NorthCm - 100);
    }

    /// <summary>The gate is two pylons with the way between them, as wide as its door says.</summary>
    [Fact]
    public void TheGatesPylonsStandOneOnEachSideOfTheWay()
    {
        var door = OutpostPlan.Doors.Single(d => d.Of == "gate");

        var (north, south) = (door.ZCm + (door.WideCm / 2), door.ZCm - (door.WideCm / 2));
        Assert.Contains(Of("gate"), s => s.On.SouthCm >= north && s.On.SouthCm <= north + 100 && s.On.From(door.XCm, s.On.SouthCm) == 0);
        Assert.Contains(Of("gate"), s => s.On.NorthCm <= south && s.On.NorthCm >= south - 100 && s.On.From(door.XCm, s.On.NorthCm) == 0);
        Assert.All(Of("gate"), s => Assert.True(s.On.SouthCm >= door.ZCm + (door.WideCm / 2) || s.On.NorthCm <= door.ZCm - (door.WideCm / 2), $"{s}"));
    }

    /// <summary>The bank's mouth is toward the place where one stands at it.</summary>
    [Fact]
    public void TheBanksMouthIsBeforeItsShaft()
    {
        var on = OutpostPlan.Plot("bank").On;
        var stand = OutpostPlan.Stands.Single(s => s.Name == "bank");

        Assert.Equal(OutpostPlan.BankXCm, stand.XCm);
        Assert.Contains(Of("bank"), s => s.HighCm > 200 && s.On.From(OutpostPlan.BankXCm, on.SouthCm + 20) == 0);
    }

    /// <summary>The walls against the wind run without a gap from end to end, as high as said, and stand nowhere else.</summary>
    [Fact]
    public void TheWindWallsHaveNoGapsAndStandNowhereElse()
    {
        var walls = Of("wall").ToList();
        foreach (var (fromX, fromZ, toX, toZ, high) in OutpostPlan.WindWalls)
        {
            var steps = (int)Apart(fromX, fromZ, toX, toZ);
            for (var i = 1; i < steps; i++)
            {
                var (x, z) = (fromX + ((double)(toX - fromX) * i / steps), fromZ + ((double)(toZ - fromZ) * i / steps));
                // Well inside one of the pieces: where two only touch, the line between them is in neither.
                Assert.True(walls.Exists(w => w.HighCm == high && x > w.On.WestCm && x < w.On.EastCm && z > w.On.SouthCm && z < w.On.NorthCm), $"a gap at {x:0}, {z:0}");
            }
        }

        // A wall is thin: no corner of a piece is farther from its line than a short step.
        Assert.All(walls, w => Assert.Contains(OutpostPlan.WindWalls, line => new[] { (w.On.WestCm, w.On.SouthCm), (w.On.EastCm, w.On.SouthCm), (w.On.WestCm, w.On.NorthCm), (w.On.EastCm, w.On.NorthCm) }
            .All(c => w.HighCm == line.HighCm && FromLine(c.Item1, c.Item2, line.FromXCm, line.FromZCm, line.ToXCm, line.ToZCm) <= 30)));
    }

    /// <summary>One sits on the low walls at the yard's edges, and everything put down that leans on a house touches it.</summary>
    [Fact]
    public void TheTerracesAreLowAndWhatLeansOnAHouseTouchesIt()
    {
        // Asked of the list that the game reads too: the walls and the terraces are in it under their names.
        foreach (var solids in new[] { Composed, OutpostPlan.Solids })
        {
            Assert.Contains(solids, s => s.Of == "wall");
            var terraces = solids.Where(s => s.Of == "terrace").ToList();
            Assert.Equal(OutpostPlan.Terraces, terraces.Select(t => t.On));
            Assert.All(terraces, s => Assert.InRange(s.HighCm, 30, 60));
        }

        string[] leaning = ["bench-weigh", "weighed", "stored", "locker-door", "bottles", "bench-south", "flue", "bin", "tank", "peat", "firewood"];
        var houses = Composed.Where(s => Houses.Contains(s.Of) && s.On.WideCm >= 500).ToList();
        foreach (var name in leaning)
        {
            Assert.NotEmpty(Of(name));
            Assert.All(Of(name), s => Assert.True(houses.Exists(h => Between(s.On, h.On) <= 75), $"{name} at {s.On} leans on nothing"));
        }
    }

    /// <summary>One goes under the stair where it is high, between the two posts of its landing.</summary>
    [Fact]
    public void OneGoesBetweenThePostsOfTheStairsLanding()
    {
        var posts = Of("stair").Where(s => s.On.WideCm < 50).OrderBy(s => s.On.SouthCm).ToList();
        Assert.Equal(2, posts.Count);

        Assert.True(OutpostPlan.HasRoom(posts[0].On.WestCm + 8, (posts[0].On.NorthCm + posts[1].On.SouthCm) / 2.0));
        // And the stair itself rises beside them, against the bunk house.
        Assert.Contains(Of("stair"), s => s.On.WideCm > 50 && Between(s.On, OutpostPlan.Plot("bunk-south").On) == 0);
    }

    /// <summary>The yard holds all that is laid; the slabs hang together, and reach the lockers, the counter and the doors on the yard.</summary>
    [Fact]
    public void TheSlabsAreInTheYardAndHangTogether()
    {
        Assert.All(OutpostPlan.Laid, a => Assert.True(Holds(OutpostPlan.Yard, a), $"{a}"));
        var joined = new List<OutpostArea> { OutpostPlan.Laid[0] };
        for (var i = 0; i < OutpostPlan.Laid.Count; i++)
        {
            joined.AddRange(OutpostPlan.Laid.Where(a => !joined.Contains(a) && joined.Exists(j => Between(a, j) == 0)).ToList());
        }

        Assert.Equal(OutpostPlan.Laid.Count, joined.Count);
        var used = OutpostPlan.Stands.Where(s => s.Name is "locker" or "counter").Select(s => (s.XCm, s.ZCm))
            .Concat(OutpostPlan.Doors.Where(d => d.Of is "weigh" or "depot" or "bunk-south" or "bunk-north").Select(d => (d.XCm, d.ZCm)));
        Assert.All(used, p => Assert.Contains(OutpostPlan.Laid, a => a.From(p.XCm, p.ZCm) == 0));
    }

    /// <summary>The way leads from the yard out through the gate and on over the land, and the plate's leads off it to the plate, both with room to walk and without sharp bends.</summary>
    [Fact]
    public void TheWaysCanBeWalkedFromTheYardAndToThePlate()
    {
        var (way, plate) = (OutpostPlan.Way, OutpostPlan.PlateWay);
        var gate = OutpostPlan.Stands.Single(s => s.Name == "gate");

        Assert.InRange(OutpostPlan.Yard.From(way[0].XCm, way[0].ZCm), 0, 50);
        Assert.Contains((gate.XCm, gate.ZCm), way);
        Assert.True(Apart(way[^1].XCm, way[^1].ZCm, 0, 0) > OutpostPlan.TownCm, "on over the land");
        Assert.InRange(way.Zip(way.Skip(1), (a, b) => FromLine(plate[0].XCm, plate[0].ZCm, a.XCm, a.ZCm, b.XCm, b.ZCm)).Min(), 0, 50);
        Assert.Equal(0, OutpostPlan.Plot("plate").On.From(plate[^1].XCm, plate[^1].ZCm));

        foreach (var line in new[] { way, plate })
        {
            for (var leg = 0; leg + 1 < line.Count; leg++)
            {
                var ((ax, az), (bx, bz)) = (line[leg], line[leg + 1]);
                for (var i = 0; i <= 100; i++)
                {
                    Assert.True(OutpostPlan.HasRoom(ax + ((bx - ax) * i / 100.0), az + ((bz - az) * i / 100.0)), $"something stands on leg {leg} from {ax}, {az}");
                }

                if (leg + 2 < line.Count)
                {
                    var (cx, cz) = line[leg + 2];
                    var turn = Math.Atan2(((long)(bx - ax) * (cz - bz)) - ((long)(bz - az) * (cx - bx)), ((long)(bx - ax) * (cx - bx)) + ((long)(bz - az) * (cz - bz)));
                    Assert.InRange(Math.Abs(turn) * 180 / Math.PI, 0, 45);
                }
            }
        }
    }

    /// <summary>The server takes no step through a wall against the wind, wherever along it, its pieces' meetings included.</summary>
    [Fact]
    public void NoStepGoesThroughAWindWall()
    {
        var obstacles = Composed.Select(s => new Obstacle(Outpost.XCm + s.On.WestCm, Outpost.ZCm + s.On.SouthCm, Outpost.XCm + s.On.EastCm, Outpost.ZCm + s.On.NorthCm)).ToList();
        foreach (var (fromX, fromZ, toX, toZ, _) in OutpostPlan.WindWalls)
        {
            var length = Apart(fromX, fromZ, toX, toZ);
            var (acrossX, acrossZ) = (-(toZ - fromZ) / length * 150, (toX - fromX) / length * 150);
            var asked = 0;
            for (var at = 30; at < length - 30; at += 7)
            {
                var (x, z) = (Outpost.XCm + fromX + ((toX - fromX) * at / length), Outpost.ZCm + fromZ + ((toZ - fromZ) * at / length));
                var (ax, az, bx, bz) = ((int)(x - acrossX), (int)(z - acrossZ), (int)(x + acrossX), (int)(z + acrossZ));
                // A step that starts inside something else is not stopped by that thing: there is nothing to ask there.
                if (!obstacles.Any(o => o.Contains(ax, az)))
                {
                    asked++;
                    Assert.Equal(StepVerdict.Blocked, StepCheck.Check(Gametest.Logic.Ground.SmallWorld, ax, az, bx, bz, 60, 60, StepCheck.TopSpeedCmPerSecond, obstacles, 60));
                }
            }

            // And it was asked nearly everywhere along it: at most a tenth of the places start inside something.
            Assert.True(asked >= 0.9 * (length - 60) / 7, $"{asked} steps along the wall from {fromX}, {fromZ}");
        }
    }

    private static bool IsSolid(string of, int x, int z) => Of(of).Any(s => s.On.From(x, z) == 0);

    private static bool Holds(OutpostArea outer, OutpostArea inner) =>
        inner.WestCm >= outer.WestCm && inner.EastCm <= outer.EastCm && inner.SouthCm >= outer.SouthCm && inner.NorthCm <= outer.NorthCm;

    // How far two rectangles are from each other; 0 when they touch or overlap.
    private static double Between(OutpostArea a, OutpostArea b) =>
        Apart(Math.Max(Math.Max(a.WestCm - b.EastCm, b.WestCm - a.EastCm), 0), Math.Max(Math.Max(a.SouthCm - b.NorthCm, b.SouthCm - a.NorthCm), 0), 0, 0);

    private static double Apart(double ax, double az, double bx, double bz) => Math.Sqrt(((ax - bx) * (ax - bx)) + ((az - bz) * (az - bz)));

    private static double FromLine(double x, double z, double ax, double az, double bx, double bz)
    {
        var along = Math.Clamp((((x - ax) * (bx - ax)) + ((z - az) * (bz - az))) / (((bx - ax) * (bx - ax)) + ((bz - az) * (bz - az))), 0, 1);
        return Apart(x, z, ax + ((bx - ax) * along), az + ((bz - az) * along));
    }
}

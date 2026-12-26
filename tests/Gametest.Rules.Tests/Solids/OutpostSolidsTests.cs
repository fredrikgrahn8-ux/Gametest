using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.Solids;

// The outpost's walls are solid, by the plan the forms are drawn from. Places are given from the town's middle.
public class OutpostSolidsTests
{
    private const int GridCm = 20;
    private const int HalfCells = 7_000 / GridCm;

    private static readonly SolidWorld Town = SolidWorld.Of(false, true);

    private static State At(int x, int z) => new(Outpost.XCm + x, Outpost.ZCm + z, 0);

    [Fact]
    public void EverySolidOfThePlanStandsAtTheOutpostInTheWorld()
    {
        Assert.NotEmpty(OutpostPlan.Solids);
        Assert.Equal(
            OutpostPlan.Solids.Select(s => new Obstacle(-185_000 + s.On.WestCm, 33_000 + s.On.SouthCm, -185_000 + s.On.EastCm, 33_000 + s.On.NorthCm)),
            Town.Obstacles);
    }

    [Fact]
    public void AWorldHasTheSolidsOfWhatItHas()
    {
        Assert.Empty(SolidWorld.Of(false, false).Obstacles);
        Assert.Equal([Gametest.Logic.Work.Silo.Solid], SolidWorld.Of(true, false).Obstacles);
        Assert.Equal(Town.Obstacles.Count + 1, SolidWorld.Of(true, true).Obstacles.Count);
    }

    [Fact]
    public void TheRulesPlacesAreThePlans()
    {
        foreach (var stand in OutpostPlan.Stands)
        {
            var spot = Outpost.Spots.Single(s => string.Equals(s.Place.ToString(), stand.Name, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(At(stand.XCm, stand.ZCm), new State(spot.XCm, spot.ZCm, 0));
        }

        Assert.Equal((OutpostPlan.TownCm, OutpostPlan.ReachCm), (Outpost.RadiusCm, Outpost.ReachCm));
    }

    // A body as wide as the client's own walks from the land outside the gate to each of the five places, onto the very spot,
    // and to every place a preset with the outpost starts anyone at in the town.
    [Fact]
    public void EveryPlaceAndEveryStartIsReachedFromTheLand()
    {
        Assert.NotEmpty(Town.Obstacles);
        var reached = Reached(6_600, -2_500);
        foreach (var spot in Outpost.Spots)
        {
            Assert.True(reached.Contains(Grid(spot.XCm - Outpost.XCm, spot.ZCm - Outpost.ZCm)), $"{spot.Place}");
        }

        foreach (var (name, place) in Starts())
        {
            Assert.True(reached.Contains(Grid(place.XCm - Outpost.XCm, place.ZCm - Outpost.ZCm)), $"{name} at {place}");
        }
    }

    // One who was fetched by the distress signal stands free, and can walk from there to everything.
    [Fact]
    public void WhoWakesInTheOutpostStandsInNoWall()
    {
        var reached = Reached(6_600, -2_500);
        for (var player = 1; player <= 5; player++)
        {
            var (x, z) = DistressSignal.WakesAt(player);
            Assert.False(InWay(Town, x, z, SolidGuard.BodyRadiusCm), $"player {player} at {(x, z)}");
            Assert.True(reached.Contains(Grid(x - Outpost.XCm, z - Outpost.ZCm)), $"player {player} at {(x, z)}");
        }
    }

    [Fact]
    public void NobodyStartsInAWall()
    {
        foreach (var (name, place) in Starts())
        {
            Assert.False(InWay(Town, place.XCm, place.ZCm, SolidGuard.BodyRadiusCm), $"{name} at {place}");
        }
    }

    [Fact]
    public void TheServerStopsAStepIntoTheWeighHouseAndNotOnePastTheCounter()
    {
        var cell = new Cell(Ground.SmallWorld) { Outpost = true };
        cell.Join(1, At(-80, 1_500), "abc");
        cell.Tick(10);
        Assert.Equal(UpdateResult.Refused, cell.Update(1, new PlayerState(10, At(-80, 1_750))));
        Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(11, At(-700, 1_500))));
    }

    // The low wall east of the gate's way is 30 cm thin where it is crossed: a step longer than that does not pass over it.
    [Fact]
    public void AStepOverAThinWallIsStopped()
    {
        var cell = new Cell(Ground.SmallWorld) { Outpost = true };
        cell.Join(1, At(2_060, -480), "abc");
        cell.Tick(10);
        Assert.Equal(UpdateResult.Refused, cell.Update(1, new PlayerState(10, At(2_160, -480))));
    }

    [Fact]
    public void AHouseHidesAndALowWallDoesNot()
    {
        Assert.True(Between(-500, 1_400, -500, 2_700));
        Assert.Contains(Town.Obstacles, o => o.Contains(At(2_110, -480).XCm, At(2_110, -480).ZCm));
        Assert.False(Between(1_900, -480, 2_300, -480));
        Assert.False(Between(5_000, -2_400, 5_900, -2_400));
    }

    // The lander's east leg before the weigh house, 28 cm wide, exactly between two who stand still: one stops at it, and is seen past it.
    [Fact]
    public void APostStopsAStepAndHidesNobody()
    {
        Assert.Contains(Town.Obstacles, o => o.Contains(At(230, 1_190).XCm, At(230, 1_190).ZCm));
        var cell = new Cell(Ground.SmallWorld) { Outpost = true };
        cell.Join(1, At(380, 1_500), "abc");
        cell.Join(2, At(80, 880), "abc");
        var seen = Enumerable.Range(1, 60).Select(t => cell.Tick((uint)t).Single(m => m.PlayerId == 1).Message.Others).Last();

        Assert.Equal(2, Assert.Single(seen).PlayerId);
        cell.Join(3, At(230, 1_250), "abc");
        cell.Tick(70);
        Assert.Equal(UpdateResult.Refused, cell.Update(3, new PlayerState(70, At(230, 1_130))));
    }

    // The slanting wall's pieces are each narrower than a body, and together they hide as the straight wall's do.
    [Fact]
    public void APieceOfAWallHidesAndAPostDoesNot()
    {
        var narrow = OutpostSolids.All.Where(s => s.On.MaxXCm - s.On.MinXCm < SolidWorld.HidesCm && s.On.MaxZCm - s.On.MinZCm < SolidWorld.HidesCm).ToList();
        var (inTheWall, post) = (At(-2_770, 2_603), At(230, 1_190));

        Assert.True(SolidWorld.Hides(narrow.First(s => s.On.Contains(inTheWall.XCm, inTheWall.ZCm)), OutpostSolids.All));
        Assert.False(SolidWorld.Hides(narrow.First(s => s.On.Contains(post.XCm, post.ZCm)), OutpostSolids.All));
    }

    // A line asks only the solids in the squares it passes, and says the same as asking each solid that hides: from everywhere
    // round the town, along the squares' own edges, from the solids' corners, and of every length.
    [Fact]
    public void ALineAnswersAsEachSolidWould()
    {
        var hiding = OutpostSolids.All.Where(s => SolidWorld.Hides(s, OutpostSolids.All)).ToList();
        Assert.InRange(hiding.Count, OutpostSolids.All.Count / 2, OutpostSolids.All.Count - 1);
        var (behind, clear) = (0, 0);
        foreach (var (from, to) in Lines(hiding))
        {
            var each = hiding.Any(s => !Sightline.Passes(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm, s.On, s.HeightCm));
            Assert.True(each == Town.Between(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm), $"{from} to {to}: {each}");
            (behind, clear) = each ? (behind + 1, clear) : (behind, clear + 1);
        }

        Assert.True(behind > 10_000 && clear > 10_000, $"{behind} behind, {clear} clear");
    }

    // The slanting wind wall is made of squares that lie over each other: no step goes through between them, wherever along it but round
    // the corner at its free end.
    [Fact]
    public void TheSlantingWallHasNoHoles()
    {
        var wall = OutpostPlan.WindWalls.Single(w => w.ToXCm - w.FromXCm > 900);
        List<int> through = [];
        for (var x = wall.FromXCm; x <= wall.ToXCm - StepCheck.CornerCm; x++)
        {
            var z = wall.FromZCm + ((x - wall.FromXCm) * (wall.ToZCm - wall.FromZCm) / (wall.ToXCm - wall.FromXCm));
            var (from, to) = (At(x, z - 150), At(x, z + 150));
            if (!Town.Obstacles.Any(o => o.Contains(from.XCm, from.ZCm)) && StepGuard.Allows(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm, Town.Obstacles))
            {
                through.Add(x);
            }
        }

        Assert.Empty(through);
    }

    // The line where two solids only touch is inside neither of them: wherever two meet, no step goes through between them, whichever way
    // it is taken. (The own client stops a body's breadth before; this is for whoever cheats.)
    [Fact]
    public void NoStepGoesThroughWhereTwoSolidsMeet()
    {
        List<string> through = [];
        var (solids, meetings) = (Town.Obstacles, 0);
        for (var i = 0; i < solids.Count; i++)
        {
            for (var j = i + 1; j < solids.Count; j++)
            {
                var (one, other) = (solids[i], solids[j]);
                var (west, east) = (Math.Max(one.MinXCm, other.MinXCm), Math.Min(one.MaxXCm, other.MaxXCm));
                var (south, north) = (Math.Max(one.MinZCm, other.MinZCm), Math.Min(one.MaxZCm, other.MaxZCm));
                if (west <= east && south <= north)
                {
                    meetings++;
                    through.AddRange(WaysThrough((west + east) / 2, (south + north) / 2).Select(w => $"{i} and {j}: {w}"));
                }
            }
        }

        Assert.True(meetings > 60, $"{meetings} meetings");
        Assert.Empty(through);
    }

    // The bots in town know one way out: straight along their own line to the border beside it.
    [Fact]
    public void TheBotsWayOutOfTownIsClear()
    {
        var bots = OutpostPresetTests.Load("bots-town");
        foreach (var start in Enumerable.Range(0, bots.Places.Count).Select(bots.PlaceFor))
        {
            Assert.True(FootWay.IsClear(start, new State(-178_000, start.ZCm, 0)), $"{start}");
        }
    }

    // The steps through a point that the server lets pass, every fifteen degrees, each from just outside what stands there to just outside.
    private static IEnumerable<string> WaysThrough(int xCm, int zCm)
    {
        for (var degrees = 0; degrees < 180; degrees += 15)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            if (Outside(1) is { } from && Outside(-1) is { } to && StepGuard.Allows(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm, Town.Obstacles))
            {
                yield return $"{from} to {to}";
            }

            State? Outside(int way) => Enumerable.Range(1, 60)
                .Select(d => new State(xCm + (int)Math.Round(way * d * 10 * cos), zCm + (int)Math.Round(way * d * 10 * sin), 0))
                .Cast<State?>().FirstOrDefault(s => !Town.Obstacles.Any(o => o.Contains(s!.Value.XCm, s.Value.ZCm)));
        }
    }

    // 90 000 lines, scattered by Knuth's multiplicative hash: the same in every run.
    private static IEnumerable<(State From, State To)> Lines(List<Solid> hiding)
    {
        var (west, south) = (hiding.Min(s => s.On.MinXCm), hiding.Min(s => s.On.MinZCm));
        uint last = 1;
        for (var i = 0; i < 30_000; i++)
        {
            var from = At(Next(18_000) - 9_000, Next(18_000) - 9_000);
            yield return (from, At(Next(18_000) - 9_000, Next(18_000) - 9_000));
            var near = At(Next(9_000) - 4_500, Next(9_000) - 4_500);
            yield return (near, new State(near.XCm + Next(1_200) - 600, near.ZCm + Next(1_200) - 600, 0));

            // Straight along an edge of the squares of 5 m, or a centimetre beside it, and from a solid's corner.
            var (edge, on) = ((Next(24) * 500) + Next(3) - 1, hiding[Next(hiding.Count)].On);
            yield return i % 3 == 0 ? (new State(west + edge, near.ZCm, 0), new State(west + edge, from.ZCm, 0))
                : i % 3 == 1 ? (new State(near.XCm, south + edge, 0), new State(from.XCm, south + edge, 0))
                : (new State(on.MaxXCm, on.MinZCm, 0), near);
        }

        int Next(int below)
        {
            last = (last * 2_654_435_761) + 12_345;
            return (int)((last >> 8) % (uint)below);
        }
    }

    private static bool Between(int fromX, int fromZ, int toX, int toZ)
    {
        var (from, to) = (At(fromX, fromZ), At(toX, toZ));
        return Town.Between(Ground.SmallWorld, from.XCm, from.ZCm, to.XCm, to.ZCm);
    }

    private static bool InWay(SolidWorld world, int xCm, int zCm, double bodyCm) =>
        world.Obstacles.Any(o => xCm > o.MinXCm - bodyCm && xCm < o.MaxXCm + bodyCm && zCm > o.MinZCm - bodyCm && zCm < o.MaxZCm + bodyCm);

    private static List<(string Name, State Place)> Starts()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Gametest.slnx")))
        {
            dir = dir.Parent;
        }

        List<(string, State)> starts = [];
        foreach (var file in Directory.GetFiles(Path.Combine(dir.FullName, "cluster", "presets"), "*.json"))
        {
            var preset = Preset.Parse(File.ReadAllText(file));
            var all = Enumerable.Range(0, preset.Outpost ? preset.Places.Count : 0).Select(preset.PlaceFor);
            starts.AddRange(all.Where(p => Outpost.ZoneAt(p.XCm, p.ZCm) == Zone.Town).Select(p => (Path.GetFileName(file), p)));
        }

        Assert.NotEmpty(starts);
        return starts;
    }

    private static (int X, int Z) Grid(int x, int z) => ((int)Math.Round((double)x / GridCm), (int)Math.Round((double)z / GridCm));

    private static HashSet<(int X, int Z)> Reached(int fromX, int fromZ)
    {
        HashSet<(int X, int Z)> reached = [Grid(fromX, fromZ)];
        var next = new Queue<(int X, int Z)>(reached);
        while (next.TryDequeue(out var here))
        {
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var there = (X: here.X + dx, Z: here.Z + dz);
                if (Math.Abs(there.X) <= HalfCells && Math.Abs(there.Z) <= HalfCells && !reached.Contains(there)
                    && !InWay(Town, Outpost.XCm + (there.X * GridCm), Outpost.ZCm + (there.Z * GridCm), SolidGuard.BodyRadiusCm))
                {
                    reached.Add(there);
                    next.Enqueue(there);
                }
            }
        }

        return reached;
    }
}

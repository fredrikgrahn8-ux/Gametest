using System.Numerics;
using Gametest.Logic.Places;
using Gametest.Rules.Camera;
using Xunit.Abstractions;

namespace Gametest.Generators.Tests;

/// <summary>The fallen car as a place on the match's own ground: nothing but its things is high there, and the camera stays out of its halves.</summary>
public class CarSiteTests(ITestOutputHelper says)
{
    // So far from the middle nothing that is drawn is higher than what grows, but the thirteen.
    private const double FreeMetres = 40;

    // The boxes are drawn sunk so far, and a camera stands so high over the feet at the least.
    private const float SunkMetres = 1;
    private const double ClearanceMetres = 0.3;

    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly LandPlace Place = CarSite.On();
    private static readonly LandScars Scars = new(World, Chance, [Place]);
    private static readonly HighlandCover Cover = new(World, Chance, new LandHappened(new HighlandMarks(Chance, HighlandYard.Match), Chance), knollsRise: true);
    private static readonly LandGrowth Growth = new(World, Cover, Chance, HighlandGround.TrialSeed, [Place], Scars);
    private static readonly LandGrowth Without = new(World, Cover, Chance, HighlandGround.TrialSeed, null, Scars);
    private static readonly LandRichness Rich = new(0.2, 0.62);
    private static readonly (double X, double Z) Middle = Drawn(TheCar.Place.XCm, TheCar.Place.ZCm);

    [Fact]
    public void NothingHasRoomInAThing()
    {
        Assert.All(TheCar.Place.Things, t => Assert.True(Away(MiddleOf(t)) <= 0, t.Name));

        // One who stands at a crate of one's own stands 70 cm from it.
        Assert.InRange(Away(Drawn(TheCar.Place.A.XCm, TheCar.Place.A.ZCm)), 0.65, 0.75);
        Assert.InRange(Away(Drawn(TheCar.Place.B.XCm, TheCar.Place.B.ZCm)), 0.65, 0.75);

        // Between the things there is room for what is small, and never for what is large.
        Assert.Equal(0.75, Away((Middle.X - 10, Middle.Z - 20)), 6);
        Assert.Null(Place.Happened);
        Assert.Null(Place.IsHard);
    }

    [Fact]
    public void NothingButTheThirteenIsHighThere()
    {
        Assert.All(Scars.Craters, c => Assert.True(FromMiddle(c.X, c.Z) > FreeMetres, $"a crater at {c.X:0} {c.Z:0}"));
        foreach (var wreck in LandWrecks.Near(World, Scars, [Place]))
        {
            Assert.All(Enumerable.Range(0, wreck.Mesh.Positions.Length / 3), i => Assert.True(FromMiddle(wreck.Mesh.Positions[3 * i], wreck.Mesh.Positions[(3 * i) + 2]) > FreeMetres, wreck.Name));
        }

        // What grows and lies there is let in, and is low and out of the boxes.
        var (stones, stood) = (StonesOf(Growth), GrownOf(Growth).ToArray());
        Assert.All(stones, r => Assert.True(r.High <= LandGrowth.HighestMetres && Away((r.X, r.Z)) > 0, $"a stone {r.High:0.00} m high at {r.X:0.0} {r.Z:0.0}"));
        Assert.All(stood, g => Assert.True(g.High <= LandGrowth.HighestMetres && Away((g.X, g.Z)) > 0, $"{g.What} {g.High:0.00} m high at {g.X:0.0} {g.Z:0.0}"));
        says.WriteLine($"{stones.Length} stones, {string.Join(", ", stood.GroupBy(g => g.What).Select(g => $"{g.Count()} {g.Key}"))}");
        Assert.True(stones.Length > 10 && stood.Length > 200, $"{stones.Length} {stood.Length}");

        // Without the place something of each would be in a box, and large stones lie about.
        var (before, wild) = (StonesOf(Without), GrownOf(Without).ToArray());
        says.WriteLine($"without: {before.Length} stones, {before.Count(r => r.Reach > 0.65)} of them large and {before.Count(r => Away((r.X, r.Z)) <= 0)} in a box; {wild.Count(g => Away((g.X, g.Z)) <= 0)} of {wild.Length} others in one");
        Assert.DoesNotContain(stones, r => r.Reach > 0.65);
        Assert.Contains(before, r => r.Reach > 0.65);
        Assert.Contains(wild, g => Away((g.X, g.Z)) <= 0);
    }

    [Fact]
    public void WithoutTheCarTheLandIsTheSame()
    {
        // A cell from the silo's meadow and one just past the place's reach.
        foreach (var (x, z) in new[] { (LandWay.Silo.X + 30, LandWay.Silo.Z + 30), (Middle.X + 75, Middle.Z) })
        {
            var stone = (East: (int)Math.Floor(x / LandGrowth.StoneCellMetres), North: (int)Math.Floor(z / LandGrowth.StoneCellMetres));
            var tuft = (East: (int)Math.Floor(x / HighlandGrass.CellMetres), North: (int)Math.Floor(z / HighlandGrass.CellMetres));
            Assert.Equal(Without.Stones(stone.East, stone.North).Groups.SelectMany(g => g.Numbers), Growth.Stones(stone.East, stone.North).Groups.SelectMany(g => g.Numbers));
            Assert.Equal(Without.Grass(tuft.East, tuft.North, true, Rich)?.Numbers, Growth.Grass(tuft.East, tuft.North, true, Rich)?.Numbers);
            Assert.Equal(Without.Gravel(tuft.East, tuft.North).SelectMany(g => g.Numbers), Growth.Gravel(tuft.East, tuft.North).SelectMany(g => g.Numbers));
        }
    }

    [Fact]
    public void ThePlaceLiesUnderTheLine()
    {
        Assert.Equal(Middle, Place.Middle);
        var (aside, share) = LandTether.Off(Place.Middle.X, Place.Middle.Z);
        says.WriteLine($"{aside:0.00} m aside, at {share:0.000} of the line");
        Assert.InRange(aside, 0, 5);
        Assert.InRange(share, 0.1, 0.9);
    }

    /// <summary>With the back 40 cm from each side of a half, whichever way one looks: the camera is in no box, and nothing of one is between it and the head.</summary>
    [Fact]
    public void TheCameraStaysOutOfTheHalves()
    {
        var boxes = TheCar.Place.Things.Select(Box).ToArray();
        var sight = OutpostSight.Of(boxes);
        var (all, wantedIn, wrongs) = (0, 0, new List<string>());
        foreach (var half in TheCar.Place.Things.Where(t => t.Name is "K1" or "K2"))
        {
            foreach (var (x, z) in BesideEachSide(half, 0.4))
            {
                var ground = (double)World.Drawn(x, z).Height;
                var head = new Vector3((float)x, (float)ground + 1.5f, (float)z);
                for (var bearing = 0; bearing < 360; bearing += 15)
                {
                    var wanted = CameraRig.Pose(x, ground, z, bearing, 0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres, (a, b) => World.Drawn(a, b).Height, ClearanceMetres);
                    wantedIn += boxes.Any(b => IsIn(b, At(wanted))) ? 1 : 0;
                    var (walls, pose) = (new CameraAtWalls(), wanted);
                    for (var i = 0; i < 8; i++)
                    {
                        pose = walls.Of(wanted, head, (from, to) => sight.Free(from, to), sight.IsIn, false, 0.5, CameraRig.DefaultPitchDegrees);
                    }

                    all++;
                    var at = At(pose);
                    var steps = 1 + (int)((at - head).Length() / 0.02f);
                    if (Enumerable.Range(1, steps).Select(i => Vector3.Lerp(head, at, i / (float)steps)).Any(p => boxes.Any(b => IsIn(b, p))))
                    {
                        wrongs.Add($"{half.Name} from {x - Middle.X:0.0} {z - Middle.Z:0.0} to {bearing}: {at - head}");
                    }
                }
            }
        }

        says.WriteLine($"{all} looks, {wantedIn} of them with the camera wanted in a box, {wrongs.Count} wrong");
        wrongs.Take(20).ToList().ForEach(says.WriteLine);
        Assert.Empty(wrongs);
        Assert.InRange(wantedIn, all / 10, all);
    }

    private static double Away((double X, double Z) at) => Place.Away(at.X, at.Z);

    private static double FromMiddle(double x, double z) => Math.Sqrt(Math.Pow(x - Middle.X, 2) + Math.Pow(z - Middle.Z, 2));

    private static (double X, double Z) Drawn(double xCm, double zCm) => ((xCm / 100) - LandWay.Shift, (zCm / 100) - LandWay.Shift);

    private static (double X, double Z) MiddleOf(StandingThing thing) => Drawn((thing.Solid.On.MinXCm + thing.Solid.On.MaxXCm) / 2.0, (thing.Solid.On.MinZCm + thing.Solid.On.MaxZCm) / 2.0);

    private static Vector3 At(CameraPose pose) => new((float)pose.X, (float)pose.Y, (float)pose.Z);

    private static bool IsIn((Vector3 Least, Vector3 Most) box, Vector3 at) => Vector3.Clamp(at, box.Least, box.Most) == at;

    // As the match draws it: on the ground under its middle.
    private static (Vector3 Least, Vector3 Most) Box(StandingThing thing)
    {
        var ((x, z), on) = (MiddleOf(thing), thing.Solid.On);
        var (ground, half) = (World.Drawn(x, z).Height, new Vector3((on.MaxXCm - on.MinXCm) / 200f, 0, (on.MaxZCm - on.MinZCm) / 200f));
        var foot = new Vector3((float)x, ground, (float)z);
        return (foot - half - (SunkMetres * Vector3.UnitY), foot + half + (thing.Solid.HeightCm / 100f * Vector3.UnitY));
    }

    // Three places along each of its sides, so far out.
    private static IEnumerable<(double X, double Z)> BesideEachSide(StandingThing thing, double metres)
    {
        var ((x, z), on) = (MiddleOf(thing), thing.Solid.On);
        var (wide, deep) = ((on.MaxXCm - on.MinXCm) / 200.0, (on.MaxZCm - on.MinZCm) / 200.0);
        return
            from along in new[] { -0.9, 0, 0.9 }
            from side in new[] { -1, 1 }
            from at in new[] { (x + (along * wide), z + (side * (deep + metres))), (x + (side * (wide + metres)), z + (along * deep)) }
            select at;
    }

    private static HighlandRock[] StonesOf(LandGrowth growth) =>
        [.. Cells(LandGrowth.StoneCellMetres).SelectMany(c => growth.Stones(c.East, c.North).All).Where(r => FromMiddle(r.X, r.Z) <= FreeMetres)];

    // All that grows or lies in rows of numbers there, with how high it stands.
    private static IEnumerable<(string What, double X, double Z, double High)> GrownOf(LandGrowth growth)
    {
        var fungi = Enumerable.Range(0, LandFungus.Sorts * LandFungus.FormsEach).Select(i => LandFungus.Build(i / LandFungus.FormsEach, i % LandFungus.FormsEach).High).ToArray();
        var combs = Enumerable.Range(0, LandFungus.CombForms).Select(f => LandFungus.Comb(f).High).ToArray();
        var tufts =
            from c in Cells(HighlandGrass.CellMetres)
            from t in new[] { ("grass", growth.Grass(c.East, c.North, false, Rich)), ("tall grass", growth.Grass(c.East, c.North, true, Rich)), ("stems", growth.Wires(c.East, c.North, 0.5)) }
            where t.Item2 is not null
            from one in Placed(t.Item1, t.Item2.Numbers, HighlandTufts.NumbersEach, n => n[5])
            select one;
        var others =
            from c in Cells(LandGrowth.StoneCellMetres)
            from one in growth.Fungi(c.East, c.North).SelectMany(f => Placed("fungi", f.Numbers, HighlandRockGroup.NumbersEach, n => n[15] * fungi[(f.Sort * LandFungus.FormsEach) + f.Form]))
                .Concat(growth.Combs(c.East, c.North).SelectMany(f => Placed("combs", f.Numbers, HighlandRockGroup.NumbersEach, n => n[15] * combs[f.Form])))
            select one;
        return tufts.Concat(others).Where(g => FromMiddle(g.X, g.Z) <= FreeMetres);

        static IEnumerable<(string What, double X, double Z, double High)> Placed(string what, float[] numbers, int each, Func<float[], double> high) =>
            numbers.Chunk(each).Select(n => (what, (double)n[3], (double)n[11], high(n)));
    }

    private static IEnumerable<(int East, int North)> Cells(double metres)
    {
        for (var east = (int)Math.Floor((Middle.X - FreeMetres) / metres); east * metres < Middle.X + FreeMetres; east++)
        {
            for (var north = (int)Math.Floor((Middle.Z - FreeMetres) / metres); north * metres < Middle.Z + FreeMetres; north++)
            {
                yield return (east, north);
            }
        }
    }
}

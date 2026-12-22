using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineTargetTests
{
    private const int MostTriangles = 3000;
    private const float Millimetre = 0.001f;

    /// <summary>Every number of the recipe at one end of its range or the other, in every combination: 256 carbines.</summary>
    private static readonly CarbineRecipe[] Ends = [.. Enumerable.Range(0, 256).Select(bits =>
    {
        int End(int bit, int low, int high) => (bits >> bit & 1) == 0 ? low : high;
        return new CarbineRecipe(
            End(0, 280, 440), End(1, 160, 260), End(2, 220, 300), End(3, 50, 80),
            End(4, 200, 280), End(5, 100, 250), End(6, 120, 240), End(7, 30, 70), seed: 1);
    })];

    public static TheoryData<int> Indexes() => CarbineFormTests.Indexes();

    public static TheoryData<int> EndGroups() => [.. Enumerable.Range(0, 16)];

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryRoadmapRecipeBuildsSoundParts(int i) => AssertSound(CarbineFormTests.Recipe(i));

    [Theory]
    [MemberData(nameof(EndGroups))]
    public void TheRecipesEndsBuildSoundParts(int group)
    {
        foreach (var recipe in Ends.Skip(16 * group).Take(16))
        {
            AssertSound(recipe);
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void NothingFloatsAndNoFacesFight(int i) => AssertJoined(CarbineFormTests.Recipe(i));

    [Theory]
    [MemberData(nameof(EndGroups))]
    public void NothingFloatsAndNoFacesFightAtTheRecipesEnds(int group)
    {
        foreach (var recipe in Ends.Skip(16 * group).Take(16))
        {
            AssertJoined(recipe);
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheFrozenMeasuresHold(int i) => AssertMeasures(CarbineFormTests.Recipe(i));

    [Fact]
    public void TheFrozenMeasuresHoldAtTheRecipesEnds() => Assert.All(Ends, AssertMeasures);

    [Fact]
    public void TheMagazineClearsTheTriggerGuardAndTheSightClearsTheRail()
    {
        foreach (var recipe in Ends.Concat(Enumerable.Range(0, 20).Select(CarbineFormTests.Recipe)))
        {
            var parts = ByName(recipe);
            Assert.False(MeshGeometry.Meet(parts["magazine"], parts["trigger guard"]), $"the magazine meets the trigger guard: {recipe}");
            Assert.False(MeshGeometry.Meet(parts["magazine"], parts["trigger"]), $"the magazine meets the trigger: {recipe}");
            Assert.False(MeshGeometry.Meet(parts["trigger"], parts["trigger guard"]), $"the trigger meets its guard: {recipe}");
            // The tube with its wide ends keeps 3 mm of air over the rail, also when it sits 30 mm up.
            var air = parts["sight tube"].Box.Min.Y - parts["rail"].Box.Max.Y;
            Assert.True(air > 3 * Millimetre, $"the sight has {air * 1000} mm over the rail: {recipe}");
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheBarrelIsSeenThroughTheHandguard(int i)
    {
        var recipe = CarbineFormTests.Recipe(i);
        var handguard = ByName(recipe)["handguard"];
        // Looking straight at the bore axis from the side, at every millimetre of the handguard's length.
        var (min, max) = handguard.Box;
        var from = (int)MathF.Ceiling(min.X * 1000);
        var length = (int)MathF.Floor(max.X * 1000) - from;
        var open = Enumerable.Range(from, length)
            .Count(x => MeshGeometry.Crossings(handguard, new Vector3((x + 0.37f) * Millimetre, 0.0003f, 0), Vector3.UnitZ).Length == 0);
        Assert.InRange(open / (double)length, 0.6, 0.95);
        Assert.InRange((max.X - min.X) * 1000 / recipe.BarrelMm, 0.5f, 0.6f);
    }

    [Fact]
    public void NothingComesOutThroughTheHandguardAboveOrBelow()
    {
        foreach (var recipe in Ends.Concat(Enumerable.Range(0, 20).Select(CarbineFormTests.Recipe)))
        {
            var parts = ByName(recipe);
            var (min, max) = parts["handguard"].Box;
            foreach (var up in new[] { 1, -1 })
            {
                for (var x = min.X + 5 * Millimetre; x < max.X - 5 * Millimetre; x += 20 * Millimetre)
                {
                    var from = new Vector3(x, up, 0.0003f);
                    float First(string name) => MeshGeometry.Crossings(parts[name], from, -up * Vector3.UnitY).DefaultIfEmpty(2).Min();
                    Assert.True(First("handguard") < First("gas block") - Millimetre, $"the gas tube shows at {x}: {recipe}");
                    Assert.True(First("handguard") < First("barrel") - Millimetre, $"the barrel shows at {x}: {recipe}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheEjectionPortIsARealRecess(int i)
    {
        var parts = ByName(CarbineFormTests.Recipe(i));
        var bolt = parts["bolt"].Box;
        var ray = new Vector3((bolt.Min.X + bolt.Max.X) / 2, 0.0003f, 0);
        var steel = MeshGeometry.Crossings(parts["bolt"], ray, Vector3.UnitZ).Max();
        var outside = parts["upper receiver"].Box.Max.Z;
        // The bolt is the first thing met from the right, some millimetres inside the receiver's side.
        Assert.True(outside - steel > 5 * Millimetre);
        Assert.All(
            parts.Where(p => p.Key is not ("bolt" or "charging handle")),
            p => Assert.DoesNotContain(MeshGeometry.Crossings(p.Value, ray, Vector3.UnitZ), z => z > steel));
    }

    [Fact]
    public void EveryPartHasItsOwnNameAndEverySurfaceIsUsed()
    {
        var parts = CarbineTarget.Build(CarbineFormTests.Recipe(0));
        Assert.Equal(parts.Count, parts.Select(p => p.Name).Distinct().Count());
        Assert.Equal(Enum.GetValues<TargetSurface>().Length, parts.Select(p => p.Surface).Distinct().Count());
    }

    [Fact]
    public void TheSameRecipeGivesTheSameMesh()
    {
        var a = CarbineTarget.Build(CarbineFormTests.Recipe(16));
        var b = CarbineTarget.Build(CarbineFormTests.Recipe(16));
        Assert.Equal(a.Count, b.Count);
        foreach (var (first, second) in a.Zip(b))
        {
            Assert.Equal((first.Name, first.Surface), (second.Name, second.Surface));
            Assert.True(first.Mesh.Positions.SequenceEqual(second.Mesh.Positions));
            Assert.True(first.Mesh.Normals.SequenceEqual(second.Mesh.Normals));
            Assert.True(first.Mesh.Indices.SequenceEqual(second.Mesh.Indices));
        }
    }

    /// <summary>
    /// The very bits of three carbines, so that a difference between machines shows, and none comes unseen. A meant
    /// change of the form changes them.
    /// </summary>
    [Theory]
    [InlineData(2, "D51451D2CDAF9D94729F968A73C95FE6E40BE52A7D277AB9B7E651DF12DA2DB0")]
    [InlineData(6, "587E4505CB2D7B5DF5D84C74EF1775C613C31F8CACD0FA2A612D58E5AC461129")]
    [InlineData(17, "1C0D087A6A4278170F958099618601DE7E29A8B4E1F5BFB59D130E7C78077735")]
    public void TheCarbineIsTheSameToTheBit(int i, string hash)
    {
        using var sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var part in CarbineTarget.Build(CarbineFormTests.Recipe(i)))
        {
            sum.AppendData(MemoryMarshal.AsBytes(part.Mesh.Positions.AsSpan()));
            sum.AppendData(MemoryMarshal.AsBytes(part.Mesh.Normals.AsSpan()));
            sum.AppendData(MemoryMarshal.AsBytes(part.Mesh.Indices.AsSpan()));
        }

        Assert.Equal(hash, Convert.ToHexString(sum.GetHashAndReset()));
    }

    [Fact]
    public void ANullIsRefused() => Assert.Throws<ArgumentNullException>(() => CarbineTarget.Build(null!));

    private static Dictionary<string, MeshGeometry.Solid> ByName(CarbineRecipe recipe) =>
        CarbineTarget.Build(recipe).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));

    private static void AssertSound(CarbineRecipe recipe)
    {
        var parts = CarbineTarget.Build(recipe);
        foreach (var part in parts)
        {
            Assert.True(ShapeChecks.IsClosed(part.Mesh), $"{part.Name} is not closed: {recipe}");
            Assert.All(MeshGeometry.Pieces(part.Mesh), piece => Assert.True(ShapeChecks.SignedVolume(piece) > 0, $"{part.Name} has no volume: {recipe}"));
            Assert.Equal(0, MeshAssert.ZeroAreaTriangles(part.Mesh));
            Assert.All(MeshAssert.Normals(part.Mesh), n => Assert.Equal(1f, n.Length(), 1e-4f));
        }

        Assert.InRange(parts.Sum(p => p.Mesh.Indices.Length / 3), 1500, MostTriangles);
    }

    /// <summary>
    /// Every closed piece of every part can be reached from the first through pieces whose surfaces really cross or
    /// that lie inside each other; and no two pieces show a face in the same plane at the same place.
    /// </summary>
    private static void AssertJoined(CarbineRecipe recipe)
    {
        var pieces = CarbineTarget.Build(recipe)
            .SelectMany(p => MeshGeometry.Pieces(p.Mesh).Select(m => (p.Name, Solid: new MeshGeometry.Solid(m))))
            .ToArray();
        var reached = new HashSet<int> { 0 };
        var next = new Queue<int>([0]);
        while (next.TryDequeue(out var a))
        {
            for (var b = 0; b < pieces.Length; b++)
            {
                if (!reached.Contains(b) && MeshGeometry.Meet(pieces[a].Solid, pieces[b].Solid))
                {
                    reached.Add(b);
                    next.Enqueue(b);
                }
            }
        }

        var floating = Enumerable.Range(0, pieces.Length).Where(k => !reached.Contains(k)).Select(k => pieces[k].Name);
        Assert.True(reached.Count == pieces.Length, $"floating: {string.Join(", ", floating)}: {recipe}");

        var fights = new List<string>();
        for (var a = 0; a < pieces.Length; a++)
        {
            for (var b = a + 1; b < pieces.Length; b++)
            {
                if (MeshGeometry.FacesFight(pieces[a].Solid, pieces[b].Solid))
                {
                    fights.Add($"{pieces[a].Name}/{pieces[b].Name}");
                }
            }
        }

        Assert.True(fights.Count == 0, $"faces in one plane: {string.Join(", ", fights.Distinct())}: {recipe}");
    }

    private static void AssertMeasures(CarbineRecipe recipe)
    {
        var measures = CarbineMeasures.Of(recipe);
        var parts = ByName(recipe);
        var all = parts.Values.Select(p => p.Box).ToArray();
        var (min, max) = (all.Min(b => b.Min.X), all.Max(b => b.Max.X));
        Assert.Equal(-recipe.StockMm * Millimetre, min, 1e-6f);
        Assert.Equal((recipe.ReceiverMm + recipe.BarrelMm) * Millimetre, max, 1e-6f);
        Assert.Equal(measures.OverallLengthMm * Millimetre, max - min, 2e-6f);
        Assert.Equal(measures.Butt.X * Millimetre, parts["butt pad"].Box.Min.X, 1e-6f);
        Assert.InRange(measures.Butt.Y * Millimetre, parts["butt pad"].Box.Min.Y, parts["butt pad"].Box.Max.Y);
        Assert.Equal(max, parts["muzzle brake"].Box.Max.X, 1e-6f);

        // The receiver itself: from its rear face on the origin, and half its height each way.
        var upper = parts["upper receiver"].Box;
        var lower = parts["lower receiver"].Box;
        Assert.Equal(0, upper.Min.X, 1e-6f);
        Assert.Equal(recipe.ReceiverMm * Millimetre, upper.Max.X, 1e-6f);
        Assert.Equal(recipe.ReceiverHeightMm * Millimetre / 2, upper.Max.Y, 1e-6f);
        Assert.Equal(-recipe.ReceiverHeightMm * Millimetre / 2, lower.Min.Y, 1e-6f);

        // The grip hand's point is inside the grip, with at least 14 mm of it to each side and 18 mm before and behind.
        // The rays go just beside the middle, where the grip's points meet in edges.
        var hand = new Vector3(measures.GripHand.X, measures.GripHand.Y + 0.31f, 0.23f) * Millimetre;
        foreach (var (direction, least) in new[] { (Vector3.UnitZ, 14), (-Vector3.UnitZ, 14), (Vector3.UnitX, 18), (-Vector3.UnitX, 18) })
        {
            var ways = MeshGeometry.Crossings(parts["grip"], hand, direction);
            Assert.True(ways.Length == 1 && ways[0] > least * Millimetre, $"the grip hand's point is not well inside the grip: {recipe}");
        }

        // The support hand's point is on the handguard's underside: the first of it met from below.
        var below = new Vector3(measures.SupportHand.X * Millimetre, -1, 0);
        var under = MeshGeometry.Crossings(parts["handguard"], below, Vector3.UnitY).Min() - 1;
        Assert.Equal(measures.SupportHand.Y * Millimetre, under, 1 * Millimetre);

        // The tube is round about a line along the bore, and that line passes the sight line's point.
        var tube = parts["sight tube"].Box;
        Assert.Equal(measures.SightLine.Y * Millimetre, (tube.Min.Y + tube.Max.Y) / 2, 1 * Millimetre);
        Assert.Equal(0, (tube.Min.Z + tube.Max.Z) / 2, 1e-5f);
        Assert.InRange(measures.SightLine.X * Millimetre, tube.Min.X, tube.Max.X);
    }
}

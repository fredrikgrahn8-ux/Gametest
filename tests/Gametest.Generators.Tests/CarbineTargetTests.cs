using System.Numerics;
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

    /// <summary>
    /// Recipes from inside the ranges, by a seed: neither the owner's list nor the ends. The step is Knuth's, so that
    /// they are the same everywhere.
    /// </summary>
    private static readonly CarbineRecipe[] Inner = MakeInner(32);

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

    [Fact]
    public void AnInnerRecipeIsAsGood() => Assert.All(Inner, recipe =>
    {
        AssertSound(recipe);
        AssertJoined(recipe);
        AssertMeasures(recipe);
    });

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

    [Fact]
    public void TheTriggerGuardsRearEndIsInsideTheGrip()
    {
        foreach (var recipe in Ends.Concat(Enumerable.Range(0, 20).Select(CarbineFormTests.Recipe)))
        {
            var guard = CarbineTarget.Build(recipe).Single(p => p.Name == "trigger guard").Mesh;
            var faces = new MeshGeometry.Solid(guard).Triangles;
            // The guard runs forward all the way, so that only its rear end looks back.
            var end = new MeshGeometry.Solid(
                guard with { Indices = [.. guard.Indices.Chunk(3).Where((_, t) => faces[t].Normal.X < -0.9f).SelectMany(t => t)] });
            Assert.Equal(2, end.Triangles.Length);
            Assert.True(MeshGeometry.Holds(ByName(recipe)["grip"], end), $"the trigger guard's end is outside the grip: {recipe}");
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheBarrelIsSeenThroughTheHandguard(int i)
    {
        var recipe = CarbineFormTests.Recipe(i);
        var parts = ByName(recipe);
        var (handguard, spine) = (parts["handguard"], parts["spine"]);
        // Looking straight at the bore axis from the side, at every millimetre of the handguard's length.
        var (min, max) = handguard.Box;
        var from = (int)MathF.Ceiling(min.X * 1000);
        var length = (int)MathF.Floor(max.X * 1000) - from;
        var open = Enumerable.Range(from, length)
            .Select(x => new Vector3((x + 0.37f) * Millimetre, 0.0003f, 0))
            .Count(p => MeshGeometry.Crossings(handguard, p, Vector3.UnitZ).Length + MeshGeometry.Crossings(spine, p, Vector3.UnitZ).Length == 0);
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
                    Assert.True(MathF.Min(First("handguard"), First("spine")) < First("barrel") - Millimetre, $"the barrel shows at {x}: {recipe}");
                }
            }
        }
    }

    [Fact]
    public void NoLightComesThroughTheReceiversSeam()
    {
        foreach (var recipe in Ends.Concat(Enumerable.Range(0, 20).Select(CarbineFormTests.Recipe)))
        {
            var parts = CarbineTarget.Build(recipe).Select(p => new MeshGeometry.Solid(p.Mesh)).ToArray();
            // Seen straight from the side, from end to end of the seam where the halves meet and of the port's tier, and closest at the ends.
            for (var x = 0.2f; x < recipe.ReceiverMm; x += x is < 10 || x > recipe.ReceiverMm - 10 ? 0.5f : 5f)
            {
                foreach (var height in new[] { -0.21f, -0.199f, -0.19f, -0.11f, 0.02f, 0.14f })
                {
                    var from = new Vector3(x, height * recipe.ReceiverHeightMm, 1000) * Millimetre;
                    Assert.True(parts.Any(p => MeshGeometry.Crossings(p, from, -Vector3.UnitZ).Length > 0), $"light at {x} mm: {recipe}");
                }
            }
        }
    }

    [Fact]
    public void NoBarrelShowsBetweenTheReceiverAndTheHandguard()
    {
        foreach (var recipe in Ends.Concat(Enumerable.Range(0, 20).Select(CarbineFormTests.Recipe)))
        {
            var parts = ByName(recipe);
            var barrel = parts["barrel"];
            var others = parts.Where(p => p.Key != "barrel").Select(p => p.Value).ToArray();
            for (var x = recipe.ReceiverMm - 8f; x < recipe.ReceiverMm + 12; x += 1.9f)
            {
                foreach (var (way, across) in new[] { (Vector3.UnitZ, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY), (Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitY, Vector3.UnitZ) })
                {
                    foreach (var aside in new[] { -0.9f, -0.4f, 0.03f, 0.4f, 0.9f })
                    {
                        var from = new Vector3(x * Millimetre, 0, 0) + aside * recipe.BarrelDiameterTenthMm / 20000f * across + way;
                        float First(MeshGeometry.Solid part) => MeshGeometry.Crossings(part, from, -way).DefaultIfEmpty(9).Min();
                        Assert.True(others.Min(First) < First(barrel) || First(barrel) > 8, $"the barrel shows at {x} mm: {recipe}");
                    }
                }
            }
        }
    }

    [Fact]
    public void TheHandguardIsLowerInFrontThanAtTheReceiver()
    {
        foreach (var recipe in Ends.Concat(Enumerable.Range(0, 20).Select(CarbineFormTests.Recipe)))
        {
            var parts = ByName(recipe);
            float Height(float x)
            {
                Vector3 From(int up) => new(x * Millimetre, up, 0.23f * Millimetre);
                return 2 - MeshGeometry.Crossings(parts["spine"], From(1), -Vector3.UnitY).Min()
                    - MeshGeometry.Crossings(parts["handguard"], From(-1), Vector3.UnitY).Min();
            }

            // Behind the front block, and just ahead of the band on the receiver.
            var ratio = Height((parts["handguard"].Box.Max.X * 1000) - 28) / Height(recipe.ReceiverMm + 17);
            Assert.InRange(ratio, 0.85f, 0.93f);
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheLeftHandsSideHasItsControls(int i)
    {
        var recipe = CarbineFormTests.Recipe(i);
        var parts = ByName(recipe);
        var side = parts["lower receiver"].Box.Min.Z;
        // The selector's lever is on the left, not only the end of its axle: it reaches back from it, over the grip.
        var selector = parts["fire selector"].Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => p.Z < side - 0.5f * Millimetre).ToArray();
        Assert.NotEmpty(selector);
        Assert.True(selector.Max(p => p.X) - selector.Min(p => p.X) > 20 * Millimetre, $"no lever on the left: {recipe}");

        // The catch is pressed from either side.
        Assert.True(parts["magazine catch"].Box.Min.Z < parts["lower receiver"].Box.Min.Z - 1 * Millimetre);
        Assert.True(parts["magazine catch"].Box.Max.Z > parts["lower receiver"].Box.Max.Z + 1 * Millimetre);
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheMuzzleBrakesBoreGoesThroughAndNothingSticksOutOfItsRoundBody(int i)
    {
        var recipe = CarbineFormTests.Recipe(i);
        var parts = ByName(recipe);
        var brake = parts["muzzle brake"];
        // Down the bore from the muzzle, beside its middle: the first thing met is the barrel, after 35 mm or more.
        var muzzle = new Vector3(1, 1.1f * Millimetre, 0.7f * Millimetre);
        Assert.Empty(MeshGeometry.Crossings(brake, muzzle, -Vector3.UnitX));
        Assert.True(MeshGeometry.Crossings(parts["barrel"], muzzle, -Vector3.UnitX)[0] - (1 - brake.Box.Max.X) > 35 * Millimetre);
        var radii = brake.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Select(p => (p.X, Radius: MathF.Sqrt(p.Y * p.Y + p.Z * p.Z))).ToArray();
        // The body is the front ring; the straps are the longest pieces, and are the only points off its rings.
        var body = radii.Where(p => p.X > brake.Box.Max.X - 2 * Millimetre).Max(p => p.Radius);
        Assert.All(radii, p => Assert.InRange(p.Radius, 0, body + 1e-6f));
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
    /// The very bits of three carbines, so that no change of the form comes unseen; a meant one changes them. They have
    /// only been worked out on Linux x64: whether another kind of machine gives the same bits is not known.
    /// </summary>
    [Theory]
    [InlineData(2, "B0DE6B0E1F7D757E2635FAD1CD10BBCF23D2FE2A10C6CE4760612749AFFA1157")]
    [InlineData(6, "186E1BFD80D76F8C6EBAC6D8B071DFA697A17F4554F2317FA858BF2CAB18FFFA")]
    [InlineData(17, "E0F64E02435A8B1C7480729242C1596785052178B6DF997235FF69FF9ED2A448")]
    public void TheCarbineIsTheSameToTheBit(int i, string hash)
    {
        // A number that is nothing but rounding may have either sign, or be nought: it counts as nought.
        static float Snapped(float value) => MathF.Abs(value) < 1e-9f ? 0f : value;
        var parts = CarbineTarget.Build(CarbineFormTests.Recipe(i)).Select(p => p.Mesh).ToArray();
        Assert.Equal(hash, MeshAssert.Hash(new Mesh(
            [.. parts.SelectMany(m => m.Positions).Select(Snapped)],
            [.. parts.SelectMany(m => m.Normals).Select(Snapped)],
            [.. parts.SelectMany(m => m.Indices)])));
    }

    [Fact]
    public void ANullIsRefused() => Assert.Throws<ArgumentNullException>(() => CarbineTarget.Build(null!));

    private static CarbineRecipe[] MakeInner(int count)
    {
        var state = 20261222u;
        int Next(int low, int high)
        {
            state = state * 1664525 + 1013904223;
            return low + (int)((ulong)(state >> 8) * (ulong)(high - low + 1) >> 24);
        }

        return [.. Enumerable.Range(0, count).Select(i => new CarbineRecipe(
            Next(280, 440), Next(160, 260), Next(220, 300), Next(50, 80), Next(200, 280), Next(100, 250), Next(120, 240), Next(30, 70), i))];
    }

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
    /// that lie inside each other; and no two pieces show a face in the same plane at the same
    /// place where it can be seen from outside.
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

        var solids = pieces.Select(p => p.Solid).ToArray();
        var fights = new List<string>();
        for (var a = 0; a < pieces.Length; a++)
        {
            for (var b = a + 1; b < pieces.Length; b++)
            {
                if (MeshGeometry.Fights(solids[a], solids[b]).Any(f => MeshGeometry.Seen(f.Point, f.Normal, solids)))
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
        // Its top is the spine's, which is raised over the upper half's shoulders and runs from the stock to the handguard.
        var spine = parts["spine"].Box;
        Assert.Equal(recipe.ReceiverHeightMm * Millimetre / 2, spine.Max.Y, 1e-6f);
        Assert.InRange(spine.Max.Y - upper.Max.Y, 6 * Millimetre, 14 * Millimetre);
        Assert.True(spine.Min.X < -0.85f * recipe.StockMm * Millimetre && spine.Max.X > parts["handguard"].Box.Max.X - 10 * Millimetre);
        Assert.Equal(-recipe.ReceiverHeightMm * Millimetre / 2, lower.Min.Y, 1e-6f);

        // The grip hand's point is inside the grip, with at least 14 mm of it to each side and 18 mm before and behind.
        // The rays go just beside the middle, where the grip's points meet in edges.
        var hand = new Vector3(measures.GripHand.X, measures.GripHand.Y + 0.31f, 0.23f) * Millimetre;
        foreach (var (direction, least) in new[] { (Vector3.UnitZ, 14), (-Vector3.UnitZ, 14), (Vector3.UnitX, 18), (-Vector3.UnitX, 18) })
        {
            var ways = MeshGeometry.Crossings(parts["grip"], hand, direction);
            Assert.True(ways.Length == 1 && ways[0] > least * Millimetre, $"the grip hand's point is not well inside the grip: {recipe}");
        }

        var ahead = MeshGeometry.Crossings(parts["grip"], hand, Vector3.UnitX)[0];
        var behind = MeshGeometry.Crossings(parts["grip"], hand, -Vector3.UnitX)[0];
        Assert.True(MathF.Abs(ahead - behind) / 2 < 2 * Millimetre, $"the grip hand's point is not in the middle of the grip: {recipe}");
        Assert.Equal(recipe.GripAngleTenthDeg / 10.0, GripLean(parts["grip"], recipe), 1.0);

        // The magazine's foot is its length below the receiver, but for what its lean takes and its corner gives.
        var foot = -recipe.ReceiverHeightMm / 2f - parts["base plate"].Box.Min.Y * 1000;
        Assert.InRange(foot, recipe.MagazineMm * 0.97f, recipe.MagazineMm + 9f);

        // The barrel has the recipe's radius where it is bare, ahead of the handguard.
        var bare = parts["barrel"].Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => p.X > parts["handguard"].Box.Max.X).ToArray();
        Assert.NotEmpty(bare);
        Assert.All(bare, p => Assert.Equal(recipe.BarrelDiameterTenthMm / 20000f, MathF.Sqrt(p.Y * p.Y + p.Z * p.Z), 1e-6f));

        // The charging handle reaches out where a hand gets hold of it, and no further than 40 mm from the middle.
        var handle = parts["charging handle"].Box;
        Assert.InRange(MathF.Max(handle.Max.Z, -handle.Min.Z), 30 * Millimetre, 40 * Millimetre);

        // The support hand's point is on the handguard's underside: the first of it met from below.
        var below = new Vector3(measures.SupportHand.X * Millimetre, -1, 0);
        var under = MeshGeometry.Crossings(parts["handguard"], below, Vector3.UnitY).Min() - 1;
        Assert.Equal(measures.SupportHand.Y * Millimetre, under, 1 * Millimetre);

        // The tube is round about a line along the bore, and that line passes the sight line's point.
        var tube = parts["sight tube"].Box;
        Assert.Equal(measures.SightLine.Y * Millimetre, (tube.Min.Y + tube.Max.Y) / 2, 1 * Millimetre);
        Assert.Equal(0, (tube.Min.Z + tube.Max.Z) / 2, 1e-5f);
        Assert.Equal(measures.SightLine.X * Millimetre, (tube.Min.X + tube.Max.X) / 2, 1 * Millimetre);
    }

    /// <summary>The grip's lean in degrees: of the line that best fits its middles, front to rear, from 30 to 70 mm down, over its rounded foot.</summary>
    private static double GripLean(MeshGeometry.Solid grip, CarbineRecipe recipe)
    {
        var middles = Enumerable.Range(3, 5).Select(i =>
        {
            var y = (-recipe.ReceiverHeightMm / 2f - 10 * i * MathF.Cos(recipe.GripAngleTenthDeg / 10f * MathF.PI / 180) + 0.31f) * Millimetre;
            var ways = MeshGeometry.Crossings(grip, new Vector3(1, y, 0.23f * Millimetre), -Vector3.UnitX);
            Assert.Equal(2, ways.Length);
            return (X: 1 - (ways[0] + ways[1]) / 2, Y: y);
        }).ToArray();
        var (meanX, meanY) = (middles.Average(p => p.X), middles.Average(p => p.Y));
        var slope = middles.Sum(p => (p.X - meanX) * (p.Y - meanY)) / middles.Sum(p => (p.Y - meanY) * (p.Y - meanY));
        return Math.Atan(slope) * 180 / Math.PI;
    }
}

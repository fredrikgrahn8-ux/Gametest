using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineFormTests
{
    /// <summary>The 20 recipes of the roadmap's <c>recipes/carbine.tsv</c>, tab-separated, as the owner wrote them.</summary>
    internal static readonly string[] Roadmap =
    [
        "barrel-short\t28\t21\t26\t6.5\t24\t17.5\t18\t5\t1",
        "barrel-long\t44\t21\t26\t6.5\t24\t17.5\t18\t5\t2",
        "barrel-thin\t36\t16\t26\t6.5\t24\t17.5\t18\t5\t3",
        "barrel-thick\t36\t26\t26\t6.5\t24\t17.5\t18\t5\t4",
        "receiver-short\t36\t21\t22\t6.5\t24\t17.5\t18\t5\t5",
        "receiver-long\t36\t21\t30\t6.5\t24\t17.5\t18\t5\t6",
        "receiver-low\t36\t21\t26\t5\t24\t17.5\t18\t5\t7",
        "receiver-high\t36\t21\t26\t8\t24\t17.5\t18\t5\t8",
        "stock-short\t36\t21\t26\t6.5\t20\t17.5\t18\t5\t9",
        "stock-long\t36\t21\t26\t6.5\t28\t17.5\t18\t5\t10",
        "grip-upright\t36\t21\t26\t6.5\t24\t10\t18\t5\t11",
        "grip-raked\t36\t21\t26\t6.5\t24\t25\t18\t5\t12",
        "magazine-short\t36\t21\t26\t6.5\t24\t17.5\t12\t5\t13",
        "magazine-long\t36\t21\t26\t6.5\t24\t17.5\t24\t5\t14",
        "sight-low\t36\t21\t26\t6.5\t24\t17.5\t18\t3\t15",
        "sight-high\t36\t21\t26\t6.5\t24\t17.5\t18\t7\t16",
        "random-1\t34\t24.5\t24\t5\t22.5\t16.5\t17.5\t6\t17",
        "random-2\t32\t20\t29\t7.5\t26.5\t10.5\t15.5\t3.5\t18",
        "random-3\t43.5\t19\t24\t7.5\t24.5\t13\t18.5\t3.5\t19",
        "random-4\t28.5\t22\t29.5\t7\t23\t14.5\t19\t7\t20",
    ];

    private static readonly string[] Names = ["receiver", "barrel", "stock", "grip", "magazine", "sight", "sight post"];

    public static TheoryData<int> Indexes()
    {
        var data = new TheoryData<int>();
        for (var i = 0; i < Roadmap.Length; i++)
        {
            data.Add(i);
        }

        return data;
    }

    internal static CarbineRecipe Recipe(int i) => CarbineRecipeLine.Parse(Roadmap[i]).Recipe;

    private static CarbineRecipe With(CarbineRecipe r, int? barrel = null, int? diameter = null, int? grip = null, int? receiver = null, int? sight = null) =>
        new(barrel ?? r.BarrelMm, diameter ?? r.BarrelDiameterTenthMm, receiver ?? r.ReceiverMm, r.ReceiverHeightMm, r.StockMm,
            grip ?? r.GripAngleTenthDeg, r.MagazineMm, sight ?? r.SightHeightMm, r.Seed);

    private static void AssertShape(CarbineRecipe r)
    {
        var parts = CarbineForm.Build(r);
        Assert.Equal(Names, parts.Select(p => p.Name).ToArray());
        foreach (var p in parts)
        {
            Assert.True(ShapeChecks.IsClosed(p.Mesh), p.Name + " is not closed");
            Assert.True(ShapeChecks.SignedVolume(p.Mesh) > 0, p.Name + " has no volume");
        }

        var byName = parts.ToDictionary(p => p.Name, p => p.Mesh);
        const float tolerance = 0.0005f;
        foreach (var name in Names.Where(n => n is not ("receiver" or "sight")))
        {
            Assert.True(ShapeChecks.Touches(byName[name], byName["receiver"], tolerance), name + " does not touch the receiver");
        }

        Assert.True(ShapeChecks.Touches(byName["sight"], byName["sight post"], tolerance));
        var (min, max) = ShapeChecks.ExtentX(CarbineForm.Combined(parts));
        Assert.Equal(CarbineMeasures.Of(r).OverallLengthMm, (max - min) * 1000f, 1f);
        Assert.Equal(-r.StockMm / 1000f, min, 1e-4f);
        Assert.Equal((r.ReceiverMm + r.BarrelMm) / 1000f, max, 1e-4f);
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryRoadmapRecipeBuildsSevenClosedTouchingParts(int i) => AssertShape(Recipe(i));

    [Fact]
    public void TheExtremesPassTheShapeTests()
    {
        var r = Recipe(2);
        AssertShape(With(r, grip: 250));
        AssertShape(With(r, grip: 100));
        AssertShape(With(r, barrel: 280, receiver: 220, sight: 30));
        AssertShape(With(r, barrel: 440, receiver: 300, sight: 70));
        AssertShape(With(r, diameter: 260, sight: 30));
        AssertShape(With(r, diameter: 160, sight: 70));
    }

    [Fact]
    public void OnlyTheBarrelFollowsTheBarrelLength()
    {
        var r = Recipe(0);
        var a = CarbineForm.Build(r);
        var b = CarbineForm.Build(With(r, barrel: 440));
        for (var i = 0; i < a.Count; i++)
        {
            if (a[i].Name == "barrel")
            {
                Assert.False(Same(a[i].Mesh, b[i].Mesh));
            }
            else
            {
                Assert.True(Same(a[i].Mesh, b[i].Mesh), a[i].Name + " changed");
            }
        }
    }

    [Fact]
    public void TheBarrelIsATubeWithABore()
    {
        var r = Recipe(2);
        var barrel = CarbineForm.Build(r).Single(p => p.Name == "barrel").Mesh;
        var radius = r.BarrelDiameterTenthMm / 20000f;
        var solid = MathF.PI * radius * radius * r.BarrelMm / 1000f;
        var volume = ShapeChecks.SignedVolume(barrel);
        Assert.InRange(volume, solid * 0.80 * 0.9, solid * 0.84);
        var radii = Enumerable.Range(0, barrel.Positions.Length / 3)
            .Select(v => MathF.Sqrt(barrel.Positions[v * 3 + 1] * barrel.Positions[v * 3 + 1] + barrel.Positions[v * 3 + 2] * barrel.Positions[v * 3 + 2]));
        Assert.Contains(radii, x => Math.Abs(x - 0.4f * radius) < 1e-6f);
    }

    [Fact]
    public void TheGripLeansBack()
    {
        var r = Recipe(11);
        var grip = CarbineForm.Build(r).Single(p => p.Name == "grip").Mesh;
        var (min, max) = ShapeChecks.ExtentX(grip);
        var top = 0.25f * r.ReceiverMm / 1000f;
        Assert.True(min < top - 0.015f);
        Assert.Equal(top + 0.015f, max, 1e-5f);
        // 100 mm long at 25 degrees: the bottom edge sits 100 sin 25 mm behind the top edge.
        var lean = 0.1f * MathF.Sin(25f * MathF.PI / 180f);
        Assert.Equal(top - 0.015f - lean, min, 1e-5f);
        var magazine = CarbineForm.Build(r).Single(p => p.Name == "magazine").Mesh;
        Assert.True(ShapeChecks.ExtentX(magazine).Min > max);
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheFormSitsAtTheFrozenAttachmentPoints(int i)
    {
        var r = Recipe(i);
        var m = CarbineMeasures.Of(r);
        var parts = CarbineForm.Build(r).ToDictionary(p => p.Name, p => p.Mesh);
        const float mm = 1f;

        Assert.Equal(m.Butt.X, ShapeChecks.ExtentX(parts["stock"]).Min * 1000f, mm);

        // The grip's axis runs through the centres of its top and bottom edges, read from the grip's own mesh.
        var (ax, ay) = EdgeCentreMm(parts["grip"], top: true);
        var (bx, by) = EdgeCentreMm(parts["grip"], top: false);
        var cross = (bx - ax) * (m.GripHand.Y - ay) - (by - ay) * (m.GripHand.X - ax);
        var length = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        Assert.True(length > 50f, "the grip has no length");
        Assert.True(Math.Abs(cross) / length <= mm, "the grip's axis misses GripHand");

        var sight = parts["sight"];
        var maxY = Enumerable.Range(0, sight.Positions.Length / 3).Max(v => sight.Positions[v * 3 + 1]);
        Assert.Equal(m.SightLine.Y, maxY * 1000f, mm);

        var post = parts["sight post"];
        var (pmin, pmax) = ShapeChecks.ExtentX(post);
        Assert.Equal(m.SightLine.X, (pmin + pmax) / 2f * 1000f, mm);
    }

    [Fact]
    public void CombinedJoinsThePartsByOffsettingIndices()
    {
        var parts = CarbineForm.Build(Recipe(0));
        var all = CarbineForm.Combined(parts);
        Assert.Equal(parts.Sum(p => p.Mesh.Positions.Length), all.Positions.Length);
        Assert.Equal(parts.Sum(p => p.Mesh.Normals.Length), all.Normals.Length);
        Assert.Equal(parts.Sum(p => p.Mesh.Indices.Length), all.Indices.Length);
        Assert.Equal(parts.Sum(p => ShapeChecks.SignedVolume(p.Mesh)), ShapeChecks.SignedVolume(all), 1e-9);
        Assert.True(all.Indices.All(i => i >= 0 && i < all.Positions.Length / 3));
    }

    [Fact]
    public void ABuildIsRepeatable()
    {
        var a = CarbineForm.Build(Recipe(16));
        var b = CarbineForm.Build(Recipe(16));
        for (var i = 0; i < a.Count; i++)
        {
            Assert.True(Same(a[i].Mesh, b[i].Mesh));
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryListedCarbinePassesTheShapeChecksWithARim(int i)
    {
        var plain = CarbineForm.Build(Recipe(i));
        var rimmed = CarbineForm.Build(Recipe(i), CarbineStyle.Chosen, rim: 0.002f);

        Assert.Null(CarbineChecks.FirstFailure(rimmed));
        for (var part = 0; part < plain.Count; part++)
        {
            Assert.Equal(plain[part].Name, rimmed[part].Name);
            Assert.Equal(0, MeshAssert.ZeroAreaTriangles(rimmed[part].Mesh));
            // At 2 mm every extruded part has room for its rim; the turned ones stay as they are.
            Assert.Equal(plain[part].Name is "barrel" or "sight", Same(plain[part].Mesh, rimmed[part].Mesh));
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void ARimKeepsEveryPartsBoundsAndOuterPoints(int i)
    {
        var plain = CarbineForm.Build(Recipe(i));
        var rimmed = CarbineForm.Build(Recipe(i), CarbineStyle.Chosen, rim: 0.002f);
        Assert.Equal(Names, rimmed.Select(p => p.Name).ToArray());
        for (var part = 0; part < plain.Count; part++)
        {
            // The very same floats: nothing is within a tolerance here.
            var before = MeshAssert.Positions(plain[part].Mesh).ToHashSet();
            var after = MeshAssert.Positions(rimmed[part].Mesh).ToHashSet();
            Assert.Equal(before.Aggregate(Vector3.Min), after.Aggregate(Vector3.Min));
            Assert.Equal(before.Aggregate(Vector3.Max), after.Aggregate(Vector3.Max));
            Assert.True(before.IsSubsetOf(after), plain[part].Name + " has lost a point");
        }
    }

    [Fact]
    public void APartTooThinForTheRimKeepsItsPrism()
    {
        // With the sight 30 mm up its post is 10 mm high, too low for two rims of 5.5 mm.
        var r = With(Recipe(2), sight: 30);
        var plain = CarbineForm.Build(r).ToDictionary(p => p.Name, p => p.Mesh);
        var rimmed = CarbineForm.Build(r, CarbineStyle.Chosen, rim: 0.0055f).ToDictionary(p => p.Name, p => p.Mesh);

        Assert.True(Same(plain["sight post"], rimmed["sight post"]));
        Assert.False(Same(plain["stock"], rimmed["stock"]));
    }

    [Fact]
    public void ANegativeRimIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CarbineForm.Build(Recipe(0), CarbineStyle.Chosen, rim: -0.001f));

    [Fact]
    public void NullsAreRefused()
    {
        Assert.Throws<ArgumentNullException>(() => CarbineForm.Build(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineForm.Combined(null!));
    }

    /// <summary>
    /// The centre, in millimetres, of a mesh's top (greatest y) or bottom (least y) edge: the middle of the x extent
    /// of the vertices at that y.
    /// </summary>
    private static (float X, float Y) EdgeCentreMm(Mesh mesh, bool top)
    {
        var ys = Enumerable.Range(0, mesh.Positions.Length / 3).Select(v => mesh.Positions[v * 3 + 1]).ToArray();
        var y = top ? ys.Max() : ys.Min();
        var xs = Enumerable.Range(0, ys.Length)
            .Where(v => Math.Abs(ys[v] - y) < 1e-6f)
            .Select(v => mesh.Positions[v * 3])
            .ToArray();
        return ((xs.Min() + xs.Max()) / 2f * 1000f, y * 1000f);
    }

    private static bool Same(Mesh a, Mesh b) =>
        a.Positions.SequenceEqual(b.Positions) && a.Normals.SequenceEqual(b.Normals) && a.Indices.SequenceEqual(b.Indices);
}

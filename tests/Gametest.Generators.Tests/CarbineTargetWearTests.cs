using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

public class CarbineTargetWearTests
{
    private const float Millimetre = 0.001f;

    /// <summary>Which part each place is on.</summary>
    private static readonly Dictionary<string, string> PartOf = new()
    {
        ["grip hand"] = "grip",
        ["support hand"] = "handguard",
        ["cheek"] = "cheek piece",
        ["trigger"] = "trigger",
        ["fire selector"] = "fire selector",
        ["charging handle"] = "charging handle",
        ["magazine catch"] = "magazine catch",
        ["magazine hand"] = "magazine",
        ["bolt"] = "bolt",
        ["port edge"] = "upper receiver",
        ["case wedge"] = "upper receiver",
        ["magazine well"] = "magazine well",
        ["butt toe"] = "butt pad",
        ["butt heel"] = "butt pad",
        ["magazine base"] = "base plate",
        ["front block"] = "handguard",
        ["muzzle"] = "muzzle brake",
        ["rail"] = "rail",
        ["sight front"] = "sight tube",
        ["sight rear"] = "sight tube",
        ["port"] = "bolt",
        ["gas block"] = "gas block",
        ["receiver ridge"] = "upper receiver",
        ["side plate"] = "upper receiver",
        ["stock tube"] = "spine",
        ["left side"] = "upper receiver",
        ["left stock"] = "spine",
        ["left handguard"] = "handguard",
        ["right side"] = "lower receiver",
        ["butt"] = "stock hook",
        ["pins"] = "pins",
        ["sight rings"] = "sight mount",
        ["butt plate"] = "butt pad",
    };

    /// <summary>Each number of the recipe at one end of its range or the other: 256 carbines.</summary>
    private static readonly CarbineRecipe[] Ends = [.. Enumerable.Range(0, 256).Select(bits =>
    {
        int End(int bit, int low, int high) => (bits >> bit & 1) == 0 ? low : high;
        return new CarbineRecipe(
            End(0, 280, 440), End(1, 160, 260), End(2, 220, 300), End(3, 50, 80),
            End(4, 200, 280), End(5, 100, 250), End(6, 120, 240), End(7, 30, 70), seed: 1);
    })];

    public static TheoryData<int> Indexes() => CarbineFormTests.Indexes();

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryPlaceIsOnItsPart(int i) => AssertOnTheirParts(CarbineFormTests.Recipe(i));

    [Fact]
    public void EveryPlaceIsOnItsPartAtTheRecipesEnds() => Assert.All(Ends, AssertOnTheirParts);

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheHandsAreWhereTheFrozenPointsSay(int i)
    {
        var recipe = CarbineFormTests.Recipe(i);
        var measures = CarbineMeasures.Of(recipe);
        var touches = CarbineTarget.Touches(recipe);
        void On(string name, Point2 frozen, float most)
        {
            var place = touches.Single(t => t.Name == name);
            Assert.InRange(place.Distance(new Vector3(frozen.X, frozen.Y, 0) * Millimetre), 0, most * Millimetre);
            Assert.Equal(1f, place.Strength, 1e-6f);
        }

        // The support hand is a little above its point, which is on the handguard's underside.
        On("grip hand", measures.GripHand, 0.1f);
        On("support hand", measures.SupportHand, 6.1f);
    }

    [Fact]
    public void EachPlaceHasACauseARadiusAndAStrength()
    {
        foreach (var recipe in Ends)
        {
            Assert.All(CarbineTarget.WearPlaces(recipe), p =>
            {
                Assert.InRange(p.Radius, 3 * Millimetre, 90 * Millimetre);
                Assert.InRange(p.Strength, 0.1f, 1f);
                Assert.Equal(p.Cause == WearCause.MovingParts ? 1f : 0f, p.Along.Length(), 1e-6f);
            });
            Assert.All(CarbineTarget.Touches(recipe), p => Assert.Equal(WearCause.Hands, p.Cause));
            Assert.All(CarbineTarget.Slides(recipe), p => Assert.Equal(WearCause.MovingParts, p.Cause));
            Assert.All(CarbineTarget.Knocks(recipe), p => Assert.Equal(WearCause.Edges, p.Cause));
            Assert.All(CarbineTarget.Carried(recipe), p => Assert.Equal(WearCause.Handling, p.Cause));
            Assert.All(CarbineTarget.Gathers(recipe), p => Assert.Equal(WearCause.Dirt, p.Cause));
            Assert.All(CarbineTarget.Gas(recipe), p => Assert.Equal(WearCause.PowderGas, p.Cause));
        }
    }

    [Fact]
    public void ThePlacesFarFromAPartDoNotReachIt()
    {
        var recipe = CarbineFormTests.Recipe(6);
        var butt = CarbineTarget.Build(recipe).Single(p => p.Name == "butt pad").Mesh;
        Assert.Equal(["butt toe", "butt heel", "butt", "butt plate"], CarbineTarget.WearPlaces(recipe).Where(p => p.MayReach(butt)).Select(p => p.Name));
    }

    [Fact]
    public void TheDistanceIsToTheLineAndToItsEnds()
    {
        var place = new WearPlace("x", WearCause.Hands, new Vector3(1, 0, 0), new Vector3(3, 0, 0), 1, 1);
        Assert.Equal(2f, place.Distance(new Vector3(2, 2, 0)), 1e-6f);
        Assert.Equal(5f, place.Distance(new Vector3(6, 0, 4)), 1e-6f);
        var point = place with { To = place.From };
        Assert.Equal(3f, point.Distance(new Vector3(1, 0, 3)), 1e-6f);
    }

    [Fact]
    public void TheSelectorsArcIsWhereItsLeverEnds()
    {
        foreach (var recipe in Ends)
        {
            var (middle, radius) = CarbineTarget.SelectorArc(recipe);
            var selector = CarbineTarget.Build(recipe).Single(p => p.Name == "fire selector").Mesh;
            var furthest = Enumerable.Range(0, selector.Positions.Length / 3)
                .Max(i => new Vector2(selector.Positions[3 * i] - middle.X, selector.Positions[3 * i + 1] - middle.Y).Length());
            Assert.InRange(radius, furthest, furthest + 2 * Millimetre);
        }
    }

    [Fact]
    public void ANullIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.WearPlaces(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.Gas(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.Carried(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.Gathers(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.SelectorArc(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.Touches(CarbineFormTests.Recipe(0))[0].MayReach(null!));
    }

    /// <summary>A good part of the place's radius must be left where its line passes the nearest surface of its part.</summary>
    private static void AssertOnTheirParts(CarbineRecipe recipe)
    {
        var parts = CarbineTarget.Build(recipe).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        foreach (var place in CarbineTarget.WearPlaces(recipe))
        {
            // Points spread over every triangle, close enough together for the smallest radius.
            var nearest = parts[PartOf[place.Name]].Triangles
                .SelectMany(t => Enumerable.Range(0, 12 * 12)
                    .Select(k => (U: k % 12 / 11f, V: k / 12 / 11f))
                    .Where(w => w.U + w.V <= 1.001f)
                    .Select(w => t.A + w.U * (t.B - t.A) + w.V * (t.C - t.A)))
                .Min(place.Distance);
            Assert.True(nearest < 0.75f * place.Radius, $"{place.Name} is {nearest * 1000:F1} mm from its part: {recipe}");
        }
    }
}

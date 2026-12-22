using System.Numerics;
using Gametest.Logic.Things;

namespace Gametest.Generators.Tests;

public class CrateFormTests
{
    private const float Millimetre = 0.001f;

    // The two crates in the game, the smallest and the biggest there may be, and long and tall ones.
    private static readonly CrateRecipe Common = CrateRecipe.First;
    private static readonly CrateRecipe Heavy = new(900, 400, 180, 30, 900, 2);

    private static readonly CrateRecipe[] Listed =
    [
        Common, Heavy,
        new(200, 200, 150, 6, 300, 0), new(200, 200, 150, 30, 300, 0), new(1200, 1200, 1000, 30, 900, 0), new(1200, 1200, 1000, 6, 900, 0),
        new(1200, 200, 150, 30, 600, 0), new(200, 1200, 1000, 6, 600, 0), new(350, 500, 300, 12, 600, 1),
    ];

    /// <summary>The listed ones, and sixty spread evenly over all that a recipe may be.</summary>
    private static IEnumerable<CrateRecipe> Many => Listed.Concat(Enumerable.Range(1, 60).Select(i =>
    {
        int In(int low, int high, double step) => low + (int)((high - low + 1) * (i * step % 1));
        return new CrateRecipe(In(200, 1200, 0.7548776662), In(200, 1200, 0.5698402910), In(150, 1000, 0.6180339887), In(6, 30, 0.4142135624), In(300, 900, 0.7320508076), i);
    }));

    [Fact]
    public void ACrateFillsItsBoxExactly() => Assert.All(Many, recipe =>
    {
        var measures = CrateMeasures.Of(recipe);
        var (min, max) = new ThingRules(CrateForm.Build(recipe)).Box;
        var half = new Vector3(measures.WidthMm, 0, measures.DepthMm) * Millimetre / 2;
        Assert.True(Vector3.Distance(-half, min) < 1e-6f, $"{min}: {recipe}");
        Assert.True(Vector3.Distance(half + measures.HeightMm * Millimetre * Vector3.UnitY, max) < 1e-6f, $"{max}: {recipe}");
    });

    [Fact]
    public void EveryBodyIsSoundAndThereAreNotTooManyTriangles() => Assert.All(Many, recipe =>
    {
        var rules = new ThingRules(CrateForm.Build(recipe));
        ThingRules.None(rules.Unsound());
        Assert.InRange(rules.Triangles, 1, CrateForm.MostTriangles);
    });

    [Fact]
    public void NothingFloatsAndNoFacesFight() => Assert.All(Many, recipe =>
    {
        var rules = new ThingRules(CrateForm.Build(recipe));
        ThingRules.None(rules.Floating());
        ThingRules.None(rules.Fighting());
    });

    [Fact]
    public void ACrateStandsOnItsFourCornersAndCarriesAnotherOnThem() => Assert.All(Many, recipe =>
    {
        var points = CrateForm.Build(recipe).SelectMany(p => MeshAssert.Positions(p.Mesh).Select(at => (p.Name, At: at))).ToArray();
        (string Name, int X, int Z)[] Level(float height) =>
            [.. points.Where(p => MathF.Abs(p.At.Y - height * Millimetre) < 1e-6f)
                .Select(p => (p.Name, (int)MathF.Round(p.At.X * 1e5f), (int)MathF.Round(p.At.Z * 1e5f))).Distinct().Order()];
        var (feet, tops) = (Level(0), Level(recipe.HeightMm));

        // Every point of a foot is over the same point of a corner of the crate below; and there is one in each quarter.
        Assert.Empty(feet.Except(tops));
        Assert.Equal(["corners"], feet.Concat(tops).Select(f => f.Name).Distinct());
        Assert.Equal(4, feet.Select(f => (f.X > 0, f.Z > 0)).Distinct().Count());
        Assert.All(feet.GroupBy(f => (f.X > 0, f.Z > 0)), foot =>
        {
            Assert.True(foot.Max(f => f.X) - foot.Min(f => f.X) > 2000 && foot.Max(f => f.Z) - foot.Min(f => f.Z) > 2000, $"a small foot: {recipe}");
        });
    });

    [Fact]
    public void AGlovedHandGetsRoundBothGrips() => Assert.All(Many, recipe =>
    {
        var rules = new ThingRules(CrateForm.Build(recipe));
        var grips = CrateForm.Grips(recipe);
        Assert.Equal(2, grips.Count);
        Assert.True(Vector3.Dot(grips[0].Out, grips[1].Out) < -0.999f);
        foreach (var grip in grips)
        {
            Assert.True(Vector3.Distance(grip.From, grip.To) >= 0.09f, $"no room for four fingers: {recipe}");
            // The four fingers: in under the grip, up behind it, and between it and the wall over it a little air.
            for (var i = 0; i <= 8; i++)
            {
                var on = Vector3.Lerp(grip.From, grip.To, 0.07f + 0.86f * i / 8);
                Assert.True(rules.Holds(on), $"there is no grip: {recipe}");
                foreach (var (@in, up) in new[] { (0f, -16f), (0f, -32f), (15f, -30f), (32f, -30f), (32f, -15f), (32f, 0f), (18f, 0f), (44f, 0f), (0f, 15f) })
                {
                    var finger = on + (-@in * grip.Out + up * Vector3.UnitY) * Millimetre;
                    Assert.False(rules.Holds(finger), $"{@in} mm in and {up} mm up from the grip is full: {recipe}");
                }

                Assert.True(rules.Look(on + 0.1f * grip.Out - 0.028f * Vector3.UnitY, -grip.Out).Distance > 0.14f, $"the way in under the grip is shut: {recipe}");
            }
        }
    });

    [Fact]
    public void TheGripsAreAtTheEndsOfTheLongerWay()
    {
        Assert.Equal(1f, MathF.Abs(CrateForm.Grips(Common)[0].Out.X), 1e-6f);
        Assert.Equal(1f, MathF.Abs(CrateForm.Grips(new CrateRecipe(350, 500, 300, 12, 600, 1))[0].Out.Z), 1e-6f);
    }

    [Fact]
    public void TheHeavyCrateIsOfTheSameFamilyAndStouter()
    {
        var (common, heavy) = (CrateForm.Build(Common), CrateForm.Build(Heavy));
        Assert.Equal([.. common.Select(p => p.Name), "uprights"], heavy.Select(p => p.Name));
        Assert.Equal(common.Select(p => p.Treatment), heavy.Take(common.Count).Select(p => p.Treatment));
        float Post(IReadOnlyList<ThingPart> parts) => MeshGeometry.Pieces(parts.Single(p => p.Name == "corners").Mesh)
            .Select(m => new MeshGeometry.Solid(m).Box).Min(b => b.Max.X - b.Min.X);
        Assert.True(Post(heavy) > 1.2f * Post(common));
    }

    [Fact]
    public void TheSameRecipeGivesTheSameCrate()
    {
        var (one, other) = (CrateForm.Build(Heavy), CrateForm.Build(Heavy));
        Assert.Equal(one.Select(p => MeshAssert.Hash(p.Mesh)), other.Select(p => MeshAssert.Hash(p.Mesh)));
    }

    [Fact]
    public void ACrateIsWornWhereItIs() => Assert.All(Many, recipe =>
        ThingRules.None(new ThingRules(CrateForm.Build(recipe)).Misplaced(CrateForm.WearPlaces(recipe))));

    [Fact]
    public void HandsWearTheGripsAndTheGroundTheFeet()
    {
        var places = CrateForm.WearPlaces(Common);
        Assert.All(CrateForm.Grips(Common), g => Assert.Contains(places, p =>
            p.Cause == WearCause.Hands && p.Strength > 0.99f && p.Distance(g.From) < 1e-6f && p.Distance(g.To) < 1e-6f));
        Assert.Contains(places, p => p.Cause == WearCause.Dirt && p.From.Y < 1e-6f);
        Assert.Contains(places, p => p.Cause == WearCause.Edges && p.Name == "corners");
        // There is no powder in a crate.
        Assert.DoesNotContain(places, p => p.Cause == WearCause.PowderGas);
    }

    [Fact]
    public void EveryEdgeCanBeWorn() => Assert.All(Listed, recipe => Assert.All(CrateForm.Build(recipe), p =>
        Assert.InRange(WearSeams.Of(p.Mesh).Widest, 0, WearSeams.MostApart)));

    [Fact]
    public void TheLidIsAShallowCapAndTheLatchesLieFlat() => Assert.All(Many, recipe =>
    {
        var parts = CrateForm.Build(recipe).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        Assert.InRange((recipe.HeightMm * Millimetre - parts["lid"].Box.Min.Y) / (recipe.HeightMm * Millimetre), 0.01f, 0.2f);
        // No part of a latch is outside the corners, nor in one.
        Assert.False(MeshGeometry.Meet(parts["latches"], parts["corners"]), $"a latch is in a corner: {recipe}");
        var corners = parts["corners"].Box;
        Assert.True(parts["latches"].Box.Min.Z > corners.Min.Z && parts["latches"].Box.Max.X < corners.Max.X, $"a latch stands out: {recipe}");
    });

    [Fact]
    public void EachCornerOfTheLidHasASocketForTheFootAbove() => Assert.All(Many, recipe =>
    {
        var rules = new ThingRules(CrateForm.Build(recipe));
        foreach (var (x, z) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
        {
            // Somewhere within five centimetres of the corner one looks a centimetre down into it.
            var corner = new Vector3(x * recipe.WidthMm / 2f, 0, z * recipe.DepthMm / 2f) * Millimetre;
            var deepest = Enumerable.Range(0, 100).Max(i =>
            {
                var from = corner - new Vector3(x * (i / 10 * 0.004f + 0.0083f), 0, z * (i % 10 * 0.004f + 0.0083f)) + (recipe.HeightMm * Millimetre + 1) * Vector3.UnitY;
                var (distance, name) = rules.Look(from, -Vector3.UnitY);
                return name == "corners" ? distance - 1 : 0;
            });
            Assert.InRange(deepest, 0.01f, 0.02f);
        }
    });

    [Fact]
    public void OnTheGripsIsTheCoatOfWhatAHandWorks() =>
        Assert.Equal(["grips"], CrateForm.Build(Common).Where(p => p.Treatment == ThingTreatment.PaintedForHands).Select(p => p.Name));

    [Fact]
    public void ANullIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => CrateForm.Build(null!));
        Assert.Throws<ArgumentNullException>(() => CrateForm.Grips(null!));
        Assert.Throws<ArgumentNullException>(() => CrateForm.WearPlaces(null!));
    }
}

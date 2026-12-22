using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>
/// That any part goes with any other. The rules are in <see cref="CarbineRules"/> and are asked of the library as it is,
/// however many parts it has, with one more part in each slot that only the tests know of.
/// </summary>
public class CarbinePartsTests
{
    private const float Millimetre = 0.001f;

    // Of the listed recipes: the usual measures, the low receiver, the high one, and three with everything changed.
    private static readonly int[] Few = [0, 6, 7, 16, 17, 19];

    public static TheoryData<CarbineSlot> Slots() => [.. Enum.GetValues<CarbineSlot>()];

    [Fact]
    public void EveryMixKeepsTheRules()
    {
        CarbineRecipe[] recipes = [.. Few.Select(i => CarbineMixes.Listed[i])];
        var mixes = CarbineMixes.All().ToArray();
        Assert.Equal(Enum.GetValues<CarbineSlot>().Aggregate(1, (count, slot) => count * CarbineMixes.In(slot).Length), mixes.Length);
        AssertNoFaults(recipes.AsParallel().SelectMany(recipe =>
        {
            var rules = new CarbineRules(recipe);
            return mixes.Select(rules.Report);
        }));
    }

    [Fact]
    public void AMixForEveryRecipeAtTheEndsKeepsTheRules()
    {
        // Two different mixes for each, and every part comes to as many ends as any other in its slot.
        var mixes = CarbineMixes.Sample(2 * CarbineMixes.Ends.Length, 20261222);
        AssertNoFaults(CarbineMixes.Ends.Zip(mixes.Chunk(2)).AsParallel().SelectMany(pair =>
        {
            var rules = new CarbineRules(pair.First);
            return pair.Second.Select(rules.Report);
        }));
    }

    [Fact]
    public void TheListedRecipesAndInnerOnesKeepTheRulesInMixes()
    {
        CarbineRecipe[] recipes = [.. CarbineMixes.Listed, .. CarbineMixes.Inner];
        var mixes = CarbineMixes.Sample(4 * recipes.Length, 7);
        AssertNoFaults(recipes.Zip(mixes.Chunk(4)).AsParallel().SelectMany(pair =>
        {
            var rules = new CarbineRules(pair.First);
            return pair.Second.Select(rules.Report);
        }));
    }

    [Theory]
    [MemberData(nameof(Slots))]
    public void APartThatOnlyATestKnowsIsBuiltMixedAndWorn(CarbineSlot slot)
    {
        var part = CarbinePlainParts.All.Single(p => p.Slot == slot);
        Assert.DoesNotContain(part, CarbineLibrary.All);
        var recipe = CarbineMixes.Listed[0];
        var layout = new CarbineLayout(recipe);
        foreach (var example in CarbineLibrary.Examples)
        {
            var mix = example.Parts.With(part);
            Assert.Same(part, mix[slot]);
            var bodies = CarbineTarget.Build(recipe, mix).ToDictionary(p => p.Name);
            Assert.All(part.Build(layout), p => Assert.True(bodies.ContainsKey(p.Name)));
            Assert.All(example.Parts[slot].Build(layout), p => Assert.False(bodies.ContainsKey(p.Name)));

            // The other slots' parts are what they were, bit for bit, and so is their wear.
            foreach (var other in example.Parts.All.Where(p => p.Slot != slot))
            {
                Assert.All(other.Build(layout), p => Assert.Equal(MeshAssert.Hash(p.Mesh), MeshAssert.Hash(bodies[p.Name].Mesh)));
            }

            var places = CarbineTarget.WearPlaces(recipe, mix);
            Assert.All(mix.All.SelectMany(p => p.Wears(layout)), p => Assert.Contains(p, places));
            Assert.All(example.Parts[slot].Wears(layout), p => Assert.DoesNotContain(p, places));
        }
    }

    [Fact]
    public void ACarbineOfNothingButTestPartsKeepsTheRules() =>
        AssertNoFaults(CarbineMixes.Listed.Select(r => new CarbineRules(r).Report(CarbineParts.Of(CarbinePlainParts.All))));

    /// <summary>One fault at a time, so that the rules are known to see it.</summary>
    [Theory]
    [InlineData(CarbineSlot.Stock, "forward", "test stock: does not honour the frozen point butt")]
    [InlineData(CarbineSlot.Stock, "far down", "is in the way of the trigger hand")]
    [InlineData(CarbineSlot.Stock, "cut off", "test stock floats")]
    [InlineData(CarbineSlot.Handguard, "up", "does not honour the frozen point support hand")]
    [InlineData(CarbineSlot.Handguard, "cut off", "the barrel shows from below")]
    [InlineData(CarbineSlot.Handguard, "far forward", "test handguard is outside the slot's room")]
    [InlineData(CarbineSlot.Handguard, "cut off", "does not reach its joint")]
    [InlineData(CarbineSlot.Sight, "down", "test sight frame is in the way of the sight line")]
    [InlineData(CarbineSlot.Sight, "up", "test sight foot floats")]
    [InlineData(CarbineSlot.Sight, "down", "test sight foot is outside the slot's room")]
    [InlineData(CarbineSlot.Muzzle, "forward", "mm long and not")]
    [InlineData(CarbineSlot.Muzzle, "forward", "does not honour the frozen point muzzle")]
    [InlineData(CarbineSlot.Muzzle, "up", "is in the way of the bore")]
    [InlineData(CarbineSlot.Muzzle, "twice", "2 bodies are called test muzzle")]
    [InlineData(CarbineSlot.Muzzle, "twice", "test muzzle and test muzzle have faces in one plane")]
    [InlineData(CarbineSlot.Muzzle, "inside out", "test muzzle has no volume")]
    [InlineData(CarbineSlot.Muzzle, "open", "test muzzle is not closed")]
    [InlineData(CarbineSlot.Muzzle, "worn elsewhere", "the place test muzzle is not on the part")]
    [InlineData(CarbineSlot.Handguard, "worn elsewhere", "is not worn where it is held")]
    [InlineData(CarbineSlot.Handguard, "worn within", "the place test hand reaches the barrel")]
    [InlineData(CarbineSlot.Sight, "never worn", "test sight: wears nowhere")]
    [InlineData(CarbineSlot.Stock, "heavy", "triangles")]
    public void ThePartThatBreaksARuleIsTold(CarbineSlot slot, string how, string fault)
    {
        var part = CarbinePlainParts.All.Single(p => p.Slot == slot);
        CarbinePart Moved(Vector3 by) => part with { Build = m => part.Build(m).Select(b => b with { Mesh = Turned(b.Mesh, p => p + by * Millimetre) }) };
        CarbinePart Remade(Func<Mesh, Mesh> make) => part with { Build = m => part.Build(m).Select(b => b with { Mesh = make(b.Mesh) }) };
        CarbinePart Worn(Vector3 by) => part with { Wears = m => part.Wears(m).Select(w => w with { From = w.From + by * Millimetre, To = w.To + by * Millimetre }) };
        var broken = how switch
        {
            "forward" => Moved(new Vector3(9, 0, 0)),
            "far forward" => Moved(new Vector3(130, 0, 0)),
            "up" => Moved(new Vector3(0, 7, 0)),
            "far down" => Moved(new Vector3(0, -25, 0)),
            "down" => Moved(new Vector3(0, -9, 0)),
            "cut off" => Moved(new Vector3(slot == CarbineSlot.Stock ? -20 : 20, 0, 0)),
            "twice" => part with { Build = m => part.Build(m).Concat(part.Build(m)) },
            "inside out" => Remade(b => b with { Indices = [.. b.Indices.Reverse()] }),
            "open" => Remade(b => b with { Indices = b.Indices[3..] }),
            "worn elsewhere" => Worn(new Vector3(0, 0, 70)),
            "worn within" => Worn(new Vector3(0, 12, 0)),
            "never worn" => part with { Wears = _ => [] },
            // Aside, where it is not held against anything.
            "heavy" => part with { Build = m => part.Build(m).Append(new("more", Lathe.Turn([(1, 0.1f), (1.1f, 0.1f)], 1000), TargetSurface.Steel)) },
            _ => throw new ArgumentOutOfRangeException(nameof(how), how, "There is no such fault."),
        };
        var recipe = CarbineMixes.Listed[0];
        Assert.Contains(fault, new CarbineRules(recipe).Report(CarbineLibrary.Standard.With(broken)), StringComparison.Ordinal);
        Assert.Equal("", new CarbineRules(recipe).Report(CarbineLibrary.Standard.With(part)));
    }

    [Fact]
    public void TwoSlotsHaveNoRoomInCommon()
    {
        // This is why a part that keeps to its own room fits every part of the other slots.
        foreach (var recipe in CarbineMixes.Ends.Concat(CarbineMixes.Listed))
        {
            var layout = new CarbineLayout(recipe);
            var rooms = Enum.GetValues<CarbineSlot>().Select(slot => CarbineJoint.Of(slot, layout).Room).ToArray();
            for (var a = 0; a < rooms.Length; a++)
            {
                for (var b = a + 1; b < rooms.Length; b++)
                {
                    var (one, other) = (rooms[a], rooms[b]);
                    var apart = Math.Max(one.Back, other.Back) > Math.Min(one.Front, other.Front)
                        || Math.Max(one.Low, other.Low) > Math.Min(one.High, other.High)
                        || Math.Max(one.Left, other.Left) > Math.Min(one.Right, other.Right);
                    Assert.True(apart, $"slots {a} and {b} share room: {recipe}");
                }
            }
        }
    }

    [Fact]
    public void EveryPartOfTheLibraryIsInItsSlotsListUnderItsOwnName()
    {
        Assert.Equal(CarbineLibrary.All.Count, CarbineLibrary.All.Select(p => p.Name).Distinct().Count());
        Assert.Equal(CarbineLibrary.All.Count, Enum.GetValues<CarbineSlot>().Sum(slot => CarbineLibrary.In(slot).Count));
        Assert.All(Enum.GetValues<CarbineSlot>(), slot =>
        {
            Assert.NotEmpty(CarbineLibrary.In(slot));
            Assert.All(CarbineLibrary.In(slot), p => Assert.Equal(slot, p.Slot));
        });
        Assert.All(CarbineLibrary.All, p => Assert.Same(p, CarbineLibrary.Named(p.Name)));
        Assert.Throws<ArgumentException>(() => CarbineLibrary.Named("no such part"));
    }

    [Fact]
    public void AnExampleIsANamedChoiceOfTheLibrarysParts()
    {
        Assert.NotEmpty(CarbineLibrary.Examples);
        Assert.Equal(CarbineLibrary.Examples.Count, CarbineLibrary.Examples.Select(e => e.Name).Distinct().Count());
        Assert.All(CarbineLibrary.Examples, e =>
        {
            Assert.All(e.Parts.All, p => Assert.Contains(p, CarbineLibrary.All));
            Assert.NotEmpty(e.Finish);
        });
        Assert.Same(CarbineLibrary.Standard, CarbineLibrary.Examples.Single(e => e.Name == "standard").Parts);
    }

    [Fact]
    public void AChoiceHasOnePartForEachSlotInAnyOrder()
    {
        string[] names = [.. CarbineLibrary.Standard.All.Select(p => p.Name)];
        Assert.Equal(names, CarbineParts.Named(names.Reverse()).All.Select(p => p.Name));
        Assert.Equal(string.Join(", ", names), CarbineLibrary.Standard.ToString());
        Assert.Throws<ArgumentException>(() => CarbineParts.Named(names[1..]));
        Assert.Throws<ArgumentException>(() => CarbineParts.Named([.. names, names[0]]));
        Assert.Throws<ArgumentException>(() => CarbineParts.Named([names[1], .. names[1..]]));
        Assert.Throws<ArgumentNullException>(() => CarbineLibrary.Standard.With(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineParts.Of(null!));
    }

    [Fact]
    public void ASampleTakesEveryPartOfASlotAsOften()
    {
        var sample = CarbineMixes.Sample(120, 1);
        Assert.All(Enum.GetValues<CarbineSlot>(), slot =>
        {
            var count = sample.CountBy(p => p[slot]).ToDictionary();
            Assert.Equal(CarbineMixes.In(slot).Length, count.Count);
            Assert.InRange(count.Values.Max() - count.Values.Min(), 0, 1);
        });
    }

    [Fact]
    public void WhatHasNoJointIsRefused()
    {
        var layout = new CarbineLayout(CarbineMixes.Listed[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarbineJoint.Of((CarbineSlot)99, layout));
        Assert.Throws<ArgumentNullException>(() => CarbineJoint.Of(CarbineSlot.Sight, null!));
        Assert.Throws<ArgumentNullException>(() => CarbineJoint.KeptFree(null!));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.Common(null!, CarbineLibrary.Standard));
        Assert.Throws<ArgumentNullException>(() => CarbineTarget.Common(layout, null!));
    }

    private static Mesh Turned(Mesh mesh, Func<Vector3, Vector3> to) => mesh with
    {
        Positions = [.. MeshAssert.Positions(mesh).Select(to).SelectMany(p => new[] { p.X, p.Y, p.Z })],
    };

    private static void AssertNoFaults(IEnumerable<string> reports)
    {
        string[] wrong = [.. reports.Where(r => r.Length > 0)];
        Assert.True(wrong.Length == 0, $"{wrong.Length} carbines break a rule:\n{string.Join("\n", wrong.Take(12))}");
    }
}

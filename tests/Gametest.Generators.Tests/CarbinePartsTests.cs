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

    /// <summary>
    /// The hardest test, and it is not eased when there are more parts: each is put into the standard carbine and asked for every
    /// recipe, all the ends, the listed and those from inside, in which it can be there; a feed or a grip that shares another slot's room cannot in all.
    /// </summary>
    [Fact]
    public void EveryPartKeepsTheRulesInTheStandardForEveryRecipe() =>
        AssertNoFaults(CarbineMixes.Every.AsParallel().SelectMany(recipe =>
        {
            var rules = new CarbineRules(recipe);
            return CarbineMixes.Each(new CarbineFit(CarbineTarget.Frame, WeaponSize.Of(recipe))).Select(rules.Report).ToArray();
        }));

    [Fact]
    public void EveryTwoPartsKeepTheRulesTogether()
    {
        AssertNoFaults(Few.AsParallel().SelectMany(i =>
        {
            var rules = new CarbineRules(CarbineMixes.Listed[i]);
            return CarbineMixes.EveryPairThatFits(new CarbineFit(CarbineTarget.Frame, WeaponSize.Of(CarbineMixes.Listed[i]))).Select(rules.Report).ToArray();
        }));
    }

    [Fact]
    public void AMixForEveryRecipeKeepsTheRules()
    {
        // Every part comes to as many recipes as any other in its slot.
        var mixes = CarbineMixes.Sample(CarbineMixes.Every.Length, 20261222);
        AssertNoFaults(CarbineMixes.Every.Zip(mixes).AsParallel().Where(pair => new CarbineFit(CarbineTarget.Frame, WeaponSize.Of(pair.First)).WhyNot(pair.Second) is null)
            .Select(pair => new CarbineRules(pair.First).Report(pair.Second)));
    }

    [Fact]
    public void EveryTwoPartsOfDifferentSlotsAreInSomeMixOfThePairs()
    {
        var together = CarbineMixes.EveryPair().SelectMany(m => m.All.SelectMany(a => m.All.Select(b => (a.Key, b.Key)))).ToHashSet();
        var slots = Enum.GetValues<CarbineSlot>();
        Assert.All(
            from one in slots from other in slots where one != other from a in CarbineMixes.In(one) from b in CarbineMixes.In(other) select (a.Key, b.Key),
            pair => Assert.Contains(pair, together));
    }

    /// <summary>
    /// Every key that has ever been released, for a carbine that somebody has made is stored as its parts' keys. A key is added
    /// here with its part, and nothing is ever taken away or changed: a part that is not wanted any more is retired.
    /// </summary>
    private static readonly string[] Released =
    [
        "stock-hook",
        "handguard-open",
        "sight-tube",
        "muzzle-rings",
        "stock-solid",
        "handguard-ribbed",
        "sight-guarded",
        "muzzle-square",
        "stock-smooth",
        "handguard-smooth",
        "sight-visor",
        "muzzle-flush",
        "stock-wooden",
        "handguard-wooden",
        "sight-trestle",
        "muzzle-slim",
        "stock-precise",
        "handguard-free",
        "sight-telescope",
        "muzzle-chambers",
        "feed-box",
        "grip-plain",
        "feed-short",
        "feed-side",
        "feed-drum",
        "feed-rack",
        "feed-pair",
        "feed-tray",
        "feed-screw",
        "feed-strips",
        "feed-rear",
        "feed-cell",
        "grip-upright",
        "grip-cord",
        "grip-guarded",
        "grip-thumb",
    ];

    [Fact]
    public void EveryKeyEverReleasedStillGivesACarbine()
    {
        Assert.All(Released, key =>
        {
            var part = CarbineLibrary.Find(key);
            Assert.Equal(key, part.Key);
            Assert.StartsWith($"{part.Slot}-", key, StringComparison.OrdinalIgnoreCase);
            var stored = CarbineParts.Stored(key);
            Assert.Same(part, stored[part.Slot]);
            Assert.NotEmpty(CarbineTarget.Build(CarbineMixes.Listed[0], stored));
        });
        // And none is forgotten here.
        Assert.Equal(CarbineLibrary.All.Select(p => p.Key).Order(StringComparer.Ordinal), Released.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AChoiceIsStoredByKeyAndGetsTheDefaultWhereItSaysNothing()
    {
        foreach (var example in CarbineLibrary.Examples)
        {
            Assert.Equal(example.Parts.All, CarbineParts.Stored(example.Parts.Keys.Reverse()).All);
        }

        // By key: a carbine that was stored without one of them must not change when the library is put in another order.
        Assert.Equal(["stock-hook", "handguard-open", "sight-tube", "muzzle-rings", "feed-box", "grip-plain"], CarbineParts.Stored().Keys);
        Assert.Equal(Enum.GetValues<CarbineSlot>().Select(CarbineLibrary.Default), CarbineParts.Stored().All);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarbineLibrary.Default((CarbineSlot)99));
        Assert.Equal(CarbineLibrary.Default(CarbineSlot.Stock), CarbineParts.Stored(CarbineLibrary.In(CarbineSlot.Muzzle)[^1].Key)[CarbineSlot.Stock]);
        Assert.Throws<ArgumentException>(() => CarbineParts.Stored("no-such-key"));
        Assert.Throws<ArgumentException>(() => CarbineParts.Stored(Released[0], Released[0]));
        Assert.Throws<ArgumentNullException>(() => CarbineParts.Stored(null!));
    }

    [Fact]
    public void TheSlotsLimitsAndTheFramesOwnMakeUpAWholeWeapon()
    {
        // What a frame itself costs is asked of the carbine here, and of the others with the rest that is asked of them.
        Assert.All(CarbineMixes.Every, recipe => Assert.InRange(
            CarbineTarget.Common(new CarbineLayout(recipe), CarbineLibrary.Standard).Sum(p => p.Mesh.Indices.Length / 3), 0, CarbineTarget.Frame.MostOwnTriangles));
        AssertNoFaults(CarbineMixes.Listed.SelectMany(recipe => new CarbineRules(recipe).FrameFaults()));
        Assert.All(CarbineLibrary.AllFrames, frame => Assert.InRange(
            frame.MostOwnTriangles + Enum.GetValues<CarbineSlot>().Sum(slot => CarbineJoint.Of(slot, frame.Layout(frame.Range.Usual)).MostTriangles), 0, frame.MostTriangles));
    }

    [Fact]
    public void TheSocketsAreWhereTheCommonBodiesAre()
    {
        foreach (var (frame, size) in CarbineLibrary.AllFrames.Append(PlainFrame.Frame).SelectMany(frame => WeaponSizes.Some(frame).Select(size => (frame, size))))
        {
            var layout = frame.Layout(size);
            var common = frame.Build(layout, CarbineParts.Of(CarbinePlainParts.All), CarbineLibrary.AllFinishes[0]).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh).Box);
            void Same(CarbineSlot slot, string body)
            {
                var socket = CarbineJoint.Of(slot, layout).Socket;
                var (min, max) = common[body];
                Assert.Equal(socket.Back, 1000 * min.X, 0.01);
                Assert.Equal(socket.Front, 1000 * max.X, 0.01);
                Assert.Equal(socket.Low, 1000 * min.Y, 0.05);
                Assert.Equal(socket.High, 1000 * max.Y, 0.05);
                Assert.Equal(socket.Left, 1000 * min.Z, 0.05);
                Assert.Equal(socket.Right, 1000 * max.Z, 0.05);
            }

            Same(CarbineSlot.Stock, "stock band");
            Same(CarbineSlot.Handguard, "handguard band");
            Same(CarbineSlot.Sight, "rail");
            // The barrel goes on back from there, and ends where the part says; it is thicker near the receiver.
            var (socket, barrel) = (CarbineJoint.Of(CarbineSlot.Muzzle, layout).Socket, common["barrel"]);
            Assert.Equal(layout.Muzzle - CarbinePlainParts.Muzzle.BarrelBehindMuzzle, 1000 * barrel.Max.X, 0.01);
            Assert.Equal(layout.MuzzleRadius, socket.High, 1e-9);
            Assert.True(1000 * barrel.Min.X < socket.Back);
        }
    }

    /// <summary>
    /// The edges that wear are told to each triangle, which has room for four, so that some seams stay: see EdgedMeshTests. None may be
    /// wide, and those that are small may not be many: see <see cref="WearSeams"/> for both limits.
    /// </summary>
    [Fact]
    public void TheSeamsInTheWearOfALibraryPartAreNarrowAndFew() =>
        AssertNoFaults(
            from asked in CarbineLibrary.All.SelectMany(part => CarbineMixes.ShapesOf(part.Slot).Select(recipe => (Part: part, Recipe: recipe))).AsParallel()
            let fault = WearSeams.Fault(asked.Part.Build(new CarbineLayout(asked.Recipe)), WearSeams.MostOfAPart)
            where fault.Length > 0
            select $"{asked.Part.Name}: {fault}: {asked.Recipe}");

    [Fact]
    public void AWholeExampleHasFewerSeamsInItsWearThanItsWorstPartMay() =>
        AssertNoFaults(
            from asked in CarbineLibrary.Examples.SelectMany(example => Few.Select(i => (Example: example, Size: example.Frame.Range.As(CarbineMixes.Listed[i])))).AsParallel()
            let fault = WearSeams.Fault(asked.Example.Frame.Assemble(asked.Size, asked.Example.Parts), WearSeams.MostOfACarbine)
            where fault.Length > 0
            select $"{asked.Example.Name}: {fault}: {asked.Size}");

    /// <summary>
    /// Else a part changes all at once where a number passes some limit, and is another part there. Cartridges that are seen are counted: a longer magazine has more of them, and each is as the others.
    /// </summary>
    [Fact]
    public void APartIsMadeOfAsManyTrianglesWhateverTheRecipe()
    {
        string[] counted = ["rack cartridges", "rack bullets", "tray cartridges", "tray bullets"];
        static int Triangles(Mesh mesh) => mesh.Indices.Length / 3;
        Assert.All(CarbineLibrary.All, part => Assert.Single(CarbineMixes.ShapesOf(part.Slot).Select(recipe => string.Join(", ", part.Build(new CarbineLayout(recipe))
            .Select(b => $"{b.Name} {(counted.Contains(b.Name) ? string.Join('/', MeshGeometry.Pieces(b.Mesh).Select(Triangles).Distinct()) : Triangles(b.Mesh))}"))).Distinct()));
    }

    [Theory]
    [MemberData(nameof(Slots))]
    public void APartThatOnlyATestKnowsIsBuiltMixedAndWorn(CarbineSlot slot)
    {
        var part = CarbinePlainParts.All.Single(p => p.Slot == slot);
        Assert.DoesNotContain(CarbineLibrary.All, p => p.Key == part.Key || p.Name == part.Name);
        var recipe = CarbineMixes.Listed[0];
        var layout = new CarbineLayout(recipe);
        foreach (var example in CarbineLibrary.Examples)
        {
            var mix = example.Parts.With(part);
            Assert.Same(part, mix[slot]);
            var bodies = CarbineTarget.Build(recipe, mix).ToDictionary(p => p.Name);
            Assert.All(part.Build(layout), p => Assert.True(bodies.ContainsKey(p.Name)));
            // What the hand closes on is called the grip in every one.
            Assert.All(example.Parts[slot].Build(layout).Where(p => p.Name != "grip"), p => Assert.False(bodies.ContainsKey(p.Name)));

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
    [InlineData(CarbineSlot.Sight, "aside", "does not honour the frozen point sight line")]
    [InlineData(CarbineSlot.Handguard, "down a little", "does not honour the frozen point support hand")]
    [InlineData(CarbineSlot.Stock, "worn elsewhere", "is not worn where it is held")]
    [InlineData(CarbineSlot.Stock, "a little heavy", "triangles of 650")]
    [InlineData(CarbineSlot.Muzzle, "worn elsewhere", "the place test muzzle is not on the part")]
    [InlineData(CarbineSlot.Handguard, "worn elsewhere", "is not worn where it is held")]
    [InlineData(CarbineSlot.Handguard, "worn within", "the place test hand reaches the barrel")]
    [InlineData(CarbineSlot.Sight, "never worn", "test sight: wears nowhere")]
    [InlineData(CarbineSlot.Stock, "heavy", "triangles")]
    [InlineData(CarbineSlot.Sight, "walled", "stands like a wall over its body")]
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
            "aside" => Moved(new Vector3(0, 0, 40)),
            "down a little" => Moved(new Vector3(0, -1.6f, 0)),
            "a little heavy" => part with { Build = m => part.Build(m).Append(new("more", Lathe.Turn([(1, 0.1f), (1.1f, 0.1f)], 160), Treatment.TreatedSteel)) },
            "up" => Moved(new Vector3(0, 7, 0)),
            "far down" => Moved(new Vector3(0, -25, 0)),
            "down" => Moved(new Vector3(0, -9, 0)),
            "cut off" => Moved(new Vector3(slot == CarbineSlot.Stock ? -20 : 20, 0, 0)),
            "twice" => part with { Build = m => part.Build(m).Concat(part.Build(m)) },
            "inside out" => Remade(b => b with { Indices = [.. b.Indices.Reverse()] }),
            "open" => Remade(b => b with { Indices = b.Indices[3..] }),
            "worn elsewhere" => Worn(new Vector3(0, 0, 70)),
            "worn within" => Worn(new Vector3(0, 12, 0)),
            "walled" => part with
            {
                Build = m => part.Build(m).Append(new("wall", CarbinePlainParts.Box(new(m.Receiver / 2 - 60, m.Receiver / 2 + 60, m.SightAxis + 9, m.SightAxis + 79, 5, 31)), Treatment.Moulded)),
            },
            "never worn" => part with { Wears = _ => [] },
            // Aside, where it is not held against anything.
            "heavy" => part with { Build = m => part.Build(m).Append(new("more", Lathe.Turn([(1, 0.1f), (1.1f, 0.1f)], 1000), Treatment.TreatedSteel)) },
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
        foreach (var (frame, size) in CarbineLibrary.AllFrames.SelectMany(frame => WeaponSizes.All(frame).Select(size => (frame, size))))
        {
            var layout = frame.Layout(size);
            foreach (var way in Enum.GetValues<FeedWay>())
            {
                var rooms = Enum.GetValues<CarbineSlot>().ToDictionary(slot => slot, slot => CarbineJoint.Of(slot, layout, way).Rooms);
                foreach (var (a, b) in from a in rooms.Keys from b in rooms.Keys where a < b select (a, b))
                {
                    // Only a feed goes into another slot's room, and only where its way says so.
                    if ((a == CarbineSlot.Feed && CarbineJoint.SharedBy(way).Contains(b)) || (b == CarbineSlot.Feed && CarbineJoint.SharedBy(way).Contains(a)))
                    {
                        continue;
                    }

                    Assert.All(from one in rooms[a] from other in rooms[b] select (one, other), pair =>
                    {
                        var (one, other) = pair;
                        var apart = Math.Max(one.Back, other.Back) > Math.Min(one.Front, other.Front)
                            || Math.Max(one.Low, other.Low) > Math.Min(one.High, other.High)
                            || Math.Max(one.Left, other.Left) > Math.Min(one.Right, other.Right);
                        Assert.True(apart, $"{a} and {b}, {way}, share room: {size}");
                    });
                }
            }
        }
    }

    [Fact]
    public void EveryPartOfTheLibraryIsOfferedInItsSlotUnlessItIsRetired()
    {
        Assert.Equal(CarbineLibrary.All.Count, CarbineLibrary.All.Select(p => p.Name).Distinct().Count());
        Assert.Equal(CarbineLibrary.All.Count, CarbineLibrary.All.Select(p => p.Key).Distinct().Count());
        Assert.All(CarbineLibrary.All, p => Assert.Equal(!p.IsRetired, CarbineLibrary.In(p.Slot).Contains(p)));
        Assert.All(Enum.GetValues<CarbineSlot>(), slot =>
        {
            Assert.All(CarbineLibrary.In(slot), p => Assert.Equal(slot, p.Slot));
        });
        Assert.Throws<ArgumentException>(() => CarbineLibrary.Find("no-such-key"));
    }

    [Fact]
    public void APartIsMadeWithWhatItsSlotNeedsAndNothingElse()
    {
        Assert.All(CarbineMixes.In(CarbineSlot.Muzzle), p => Assert.True(p.BarrelBehindMuzzle > 0));
        var (build, wears) = (CarbinePlainParts.Sight.Build, CarbinePlainParts.Sight.Wears);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarbinePart.Sight("x", "x", build, wears, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarbinePart.Muzzle("x", "x", build, wears, 0));
        Assert.Throws<ArgumentException>(() => CarbinePart.Stock(" ", "x", build, wears));
        Assert.Throws<ArgumentException>(() => CarbinePart.Stock("x", "", build, wears));
        Assert.Throws<ArgumentNullException>(() => CarbinePart.Handguard("x", "x", null!, wears));
        Assert.Throws<ArgumentNullException>(() => CarbinePart.Handguard("x", "x", build, null!));
    }

    [Fact]
    public void ASightWhoseFootIsShorterThanTheBareRailIsTold()
    {
        var plain = CarbinePlainParts.Sight;
        var bare = CarbinePart.Sight("x", "short foot", plain.Build, plain.Wears, bareRail: 30);
        Assert.Contains("leaves the rail bare", new CarbineRules(CarbineMixes.Listed[0]).Report(CarbineLibrary.Standard.With(bare)), StringComparison.Ordinal);
    }

    /// <summary>What the eye aims by is found in the form itself, and a part cannot say that it is somewhere else.</summary>
    [Fact]
    public void ASightWhoseGlassIsBesideTheSightLineIsTold()
    {
        foreach (var recipe in new[] { CarbineMixes.Listed[0], CarbineMixes.Ends[0], CarbineMixes.Ends[^1] })
        {
            var rules = new CarbineRules(recipe);
            var foot = (float)new CarbineLayout(recipe).RailTop * Millimetre + 6 * Millimetre;
            foreach (var part in CarbineMixes.In(CarbineSlot.Sight))
            {
                // All of it that is over the foot, so that the sight still stands on the rail.
                string Moved(float up, float right) => rules.Report(CarbineLibrary.Standard.With(part with
                {
                    Build = m => part.Build(m).Select(b => b with { Mesh = Turned(b.Mesh, p => p.Y > foot ? p + new Vector3(0, up, right) * Millimetre : p) }),
                }));
                Assert.Equal("", Moved(0, 0));
                Assert.All(new[] { (2f, 0f), (-2f, 0f), (4f, 0f), (6f, 0f), (0f, 2f), (0f, -2f) }, by =>
                    Assert.Contains("does not honour the frozen point sight line", Moved(by.Item1, by.Item2), StringComparison.Ordinal));
            }
        }
    }

    [Theory]
    [InlineData(0, 0, 3, true)]
    [InlineData(0.8, 0, 3, true)]
    [InlineData(2, 0, 3, false)]
    [InlineData(-2, 0, 3, false)]
    [InlineData(0, 2, 3, false)]
    // As wide as this it is no post, but a roof that hides what is aimed at.
    [InlineData(0, 0, 14, false)]
    public void ASightMayHaveAPostWhoseTipIsOnTheSightLine(double up, double right, double wide, bool honours)
    {
        var plain = CarbinePlainParts.Sight;
        var post = CarbinePart.Sight(
            "x",
            "post sight",
            m => [new("post", CarbinePlainParts.Box(new(m.Receiver / 2 - 3, m.Receiver / 2 + 3, m.Top + 2, m.SightAxis + up, right - wide / 2, right + wide / 2)), Treatment.TreatedSteel)],
            plain.Wears,
            bareRail: 0);
        var report = new CarbineRules(CarbineMixes.Listed[0]).Report(CarbineLibrary.Standard.With(post));
        Assert.Equal(!honours, report.Contains("frozen point sight line", StringComparison.Ordinal));
    }

    [Fact]
    public void AHandguardMayHaveRibsALittleUnderWhatTheHandLiesAgainst()
    {
        var plain = CarbinePlainParts.Handguard;
        CarbinePart Ribbed(double down, string? heldBy) => CarbinePart.Handguard(
            "x",
            "ribbed",
            m =>
            {
                var (x, y) = (m.Measures.SupportHand.X, m.Measures.SupportHand.Y);
                return plain.Build(m).Append(new("test rib", CarbinePlainParts.Box(new(x - 3, x + 3, y - down, y + 8, 15)), Treatment.TreatedSteel));
            },
            plain.Wears,
            heldBy: heldBy);
        string Report(CarbinePart part) => new CarbineRules(CarbineMixes.Listed[0]).Report(CarbineLibrary.Standard.With(part));
        Assert.Equal("", Report(Ribbed(2.5, "test handguard")));
        Assert.Contains("support hand", Report(Ribbed(2.5, null)), StringComparison.Ordinal);
        Assert.Contains("support hand", Report(Ribbed(4.5, "test handguard")), StringComparison.Ordinal);
        Assert.Contains("support hand", Report(Ribbed(2.5, "no such body")), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryTreatmentIsUsedBySomething()
    {
        var used = CarbineTarget.Common(new CarbineLayout(CarbineMixes.Listed[0]), CarbineLibrary.Standard)
            .Concat(CarbineLibrary.All.SelectMany(p => p.Build(new CarbineLayout(CarbineMixes.Listed[0])))).Select(b => b.Treatment);
        Assert.Equal(Enum.GetValues<Treatment>(), used.Distinct().Order());
    }

    [Fact]
    public void AnExampleIsANamedChoiceOfTheLibrarysParts()
    {
        Assert.NotEmpty(CarbineLibrary.Examples);
        Assert.Equal(CarbineLibrary.Examples.Count, CarbineLibrary.Examples.Select(e => e.Name).Distinct().Count());
        Assert.All(CarbineLibrary.Examples, e =>
        {
            Assert.All(e.Parts.All, p => Assert.Contains(p, CarbineLibrary.All));
            Assert.Contains(e.Finish, CarbineLibrary.AllFinishes);
        });
        Assert.Same(CarbineLibrary.Standard, CarbineLibrary.Examples.Single(e => e.Name == "standard").Parts);
        // The first is as it was, and no two others have the same feed, or are the same stock over the same grip.
        Assert.Equal(["feed-box", "grip-plain"], CarbineLibrary.Standard.Keys.Skip(4));
        Assert.Distinct(CarbineLibrary.Examples.Select(e => e.Parts[CarbineSlot.Feed].Key));
        Assert.Distinct(CarbineLibrary.Examples.Select(e => (e.Parts[CarbineSlot.Stock].Key, e.Parts[CarbineSlot.Grip].Key)));
    }

    [Fact]
    public void AChoiceHasOnePartForEachSlotInAnyOrder()
    {
        var parts = CarbineLibrary.Standard.All;
        Assert.Equal(parts, CarbineParts.Of(parts.Reverse()).All);
        Assert.Equal(string.Join(", ", parts.Select(p => p.Name)), CarbineLibrary.Standard.ToString());
        Assert.Throws<ArgumentException>(() => CarbineParts.Of(parts.Skip(1)));
        Assert.Throws<ArgumentException>(() => CarbineParts.Of([.. parts, parts[0]]));
        Assert.Throws<ArgumentException>(() => CarbineParts.Of([parts[1], .. parts.Skip(1)]));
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
        Assert.Throws<ArgumentNullException>(() => CarbineJoint.KeptFree(null!, CarbineLibrary.Standard));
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

using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What is the pistol's own: that it is as large as one, is held and worked in a glove, is closed, and is built of parts of which some are the long weapons'.</summary>
public class PistolFrameTests
{
    private const float Millimetre = 0.001f;

    private static readonly WeaponFrame Pistol = CarbineLibrary.FindFrame("frame-pistol");

    private static readonly WeaponSize Usual = Pistol.Range.Usual;

    private static readonly CarbineLayout Layout = Pistol.Layout(Usual);

    private static readonly CarbineExample[] Three = [.. CarbineLibrary.ExamplesOf(Pistol)];

    private static readonly string[] New = ["sight-irons", "grip-scales", "feed-grip"];

    private static CarbineParts First => CarbineParts.FirstOf(Pistol);

    private static CarbineParts PartsOf(string name) => Three.Single(e => e.Name == name).Parts;

    private static Dictionary<string, MeshGeometry.Solid> Bodies(CarbineParts parts, WeaponSize? size = null) =>
        Pistol.Assemble(size ?? Usual, parts).ToDictionary(b => b.Name, b => new MeshGeometry.Solid(b.Mesh));

    private static int Triangles(IEnumerable<TargetPart> bodies) => bodies.Sum(b => b.Mesh.Indices.Length / 3);

    /// <summary>In millimetres from a point, that are too, along a way of length 1 to the first and the last crossing of any of the bodies; null when none is met.</summary>
    private static (float First, float Last)? Along(IEnumerable<MeshGeometry.Solid> bodies, Vector3 from, Vector3 way) =>
        bodies.SelectMany(b => MeshGeometry.Crossings(b, from * Millimetre, way)).Select(d => d / Millimetre).ToArray() is { Length: > 0 } met ? (met.Min(), met.Max()) : null;

    private static Vector3 OnGrip(CarbineLayout m, double down, double ahead = 0) => new((float)m.OnGrip(down, ahead).X, (float)m.OnGrip(down, ahead).Y, 0);

    [Theory]
    [InlineData("pistol", 145f, 165f)]
    [InlineData("pistol mended", 170f, 205f)]
    [InlineData("pistol guarded", 170f, 205f)]
    public void ItIsAsBigAsAPistolIs(string name, float least, float most)
    {
        var bodies = Bodies(PartsOf(name));
        // From the receiver's rear at the bore's height, as a weapon without a stock is measured, though the grip's foot is further back.
        var rear = Along(bodies.Values, new Vector3(-300, 0.3f, 0.2f), Vector3.UnitX)!.Value.First - 300;
        Assert.Equal(0, rear, 0.01f);
        Assert.InRange(bodies.Values.Max(b => b.Box.Max.X) / Millimetre - rear, 215, 225);
        Assert.InRange((bodies.Values.Max(b => b.Box.Max.Y) - bodies.Values.Min(b => b.Box.Min.Y)) / Millimetre, least, most);
        // But for the knob on the right, that is asked about by itself.
        var others = bodies.Where(b => b.Key != "bolt").Select(b => b.Value).ToArray();
        Assert.InRange((others.Max(b => b.Box.Max.Z) - others.Min(b => b.Box.Min.Z)) / Millimetre, 34, 47.01f);
        // And without what is put on it.
        Assert.All(Pistol.Build(Layout, PartsOf(name), CarbineLibrary.AllFinishes[0]).Where(b => b.Name != "bolt"), own =>
            Assert.True((bodies[own.Name].Box.Max.Z - bodies[own.Name].Box.Min.Z) / Millimetre <= 36, own.Name));
    }

    /// <summary>
    /// From side to side with all that there is on it, the knob too: it is the room that a sheath and a hip have to reckon with. Each limit alone would let it be wider, so it is asked as what it is.
    /// </summary>
    [Theory]
    [InlineData("pistol", 47.8f)]
    [InlineData("pistol mended", 47.8f)]
    [InlineData("pistol guarded", 53f)]
    public void SoWideItIsWithItsKnob(string name, float wide)
    {
        var bodies = Bodies(PartsOf(name)).Values;
        Assert.Equal(wide, (bodies.Max(b => b.Box.Max.Z) - bodies.Min(b => b.Box.Min.Z)) / Millimetre, 0.1f);
    }

    /// <summary>A long smooth sleeve on so short a barrel is taken for what makes a shot quieter, and that is a thing of its own: each has a muzzle that lets the gas out, or shows the barrel.</summary>
    [Fact]
    public void NoneOfThemLooksSilenced() =>
        Assert.Equal(["muzzle-slim", "muzzle-rings", "muzzle-square"], Three.Select(e => e.Parts[CarbineSlot.Muzzle].Key));

    /// <summary>It is a bar and no wire, and what it is thicker by goes outward: 40 under the body and 38 ahead of the trigger are still free in it.</summary>
    [Fact]
    public void TheGuardIsSturdy() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        var (m, guard) = (Pistol.Layout(size), new[] { Bodies(First, size)["trigger guard"] });
        var (trigger, under) = ((float)m.Places.TriggerX, (float)-m.Top);
        var below = Along(guard, new Vector3(trigger + 15, under - 100, 0.2f), Vector3.UnitY)!.Value;
        Assert.InRange(below.Last - below.First, 6.9f, 8f);
        Assert.Equal(40, 100 - below.Last, 0.1f);
        var ahead = Along(guard, new Vector3(trigger + 5, under - 15, 0.2f), Vector3.UnitX)!.Value;
        Assert.InRange(ahead.Last - ahead.First, 6.9f, 8f);
        Assert.Equal(38, ahead.First, 0.1f);
    });

    /// <summary>The magazine's catch is a button for a gloved thumb, longer than it is high and with ribs across it, so that nobody takes it for one of the screws; and it is in no scale's way.</summary>
    [Fact]
    public void TheMagazineCatchIsNoScrew() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        var m = Pistol.Layout(size);
        var own = CarbineLibrary.Find("feed-grip").Build(m).Single(b => b.Name == "magazine catch").Mesh;
        float Far(double along, double down)
        {
            var way = new Vector3((float)((along * m.Lean.Cos) - (down * m.Lean.Sin)), (float)((-along * m.Lean.Sin) - (down * m.Lean.Cos)), 0);
            return MeshAssert.Positions(own).Max(p => Vector3.Dot(p, way)) - MeshAssert.Positions(own).Min(p => Vector3.Dot(p, way));
        }

        Assert.True(Far(1, 0) > 1.7f * Far(0, 1), $"it is {Far(1, 0) / Millimetre} long and {Far(0, 1) / Millimetre} high: {size}");
        Assert.True(MeshGeometry.Pieces(own).Length >= 4, $"it has no ribs: {size}");
        var scales = new MeshGeometry.Solid(CarbineLibrary.Find("grip-scales").Build(m).Single(b => b.Name == "grip scales").Mesh);
        Assert.False(MeshGeometry.Meet(new MeshGeometry.Solid(own), scales), $"it goes into a scale: {size}");
    });

    /// <summary>Round the palm, from under the guard to where the hand ends: as thick and as deep as the carbine's own to 3 mm, and to 6 with the scales.</summary>
    [Fact]
    public void TheGripIsTheCarbines()
    {
        static (float Thick, float Deep) At(CarbineLayout m, MeshGeometry.Solid[] grip, double down)
        {
            // A little beside the middle, where edges meet.
            var (from, fore) = (OnGrip(m, down) + new Vector3(0.21f, 0.13f, 0.17f), new Vector3((float)m.Lean.Cos, (float)-m.Lean.Sin, 0));
            float Out(Vector3 way) => Along(grip, from, way)!.Value.Last;
            return (Out(Vector3.UnitZ) + Out(-Vector3.UnitZ), Out(fore) + Out(-fore));
        }

        var usual = CarbineTarget.Frame.Range.Usual;
        var carbine = CarbineTarget.Frame.Assemble(usual, CarbineLibrary.Standard).Where(b => b.Name == "grip").Select(b => new MeshGeometry.Solid(b.Mesh)).ToArray();
        foreach (var (key, within) in new[] { ("grip-plain", 3f), ("grip-scales", 6f) })
        {
            var own = CarbineLibrary.Find(key).Build(Layout).Where(b => b.Name != "grip screws").Select(b => new MeshGeometry.Solid(b.Mesh)).ToArray();
            for (var down = 36; down <= 90; down += 6)
            {
                var (asked, met) = (At(CarbineTarget.Frame.Layout(usual), carbine, down), At(Layout, own, down));
                Assert.True(MathF.Abs(asked.Thick - met.Thick) <= within && MathF.Abs(asked.Deep - met.Deep) <= within, $"{key} is {met} and not {asked}, {down} mm down");
            }
        }
    }

    [Fact]
    public void AGlovedFingerHasRoom()
    {
        foreach (var size in WeaponSizes.Some(Pistol))
        {
            var bodies = Bodies(First, size);
            var m = Pistol.Layout(size);
            var (trigger, guard) = (bodies["trigger"], bodies["trigger guard"]);
            Assert.True((trigger.Box.Max.Z - trigger.Box.Min.Z) / Millimetre >= 10, $"a thin trigger: {size}");

            // Somewhere between trigger and guard a round of 32 mm goes right through.
            var places = from x in Enumerable.Range(14, 20) from y in Enumerable.Range(15, 14) select (X: m.Places.TriggerX + x, Y: -m.Top - y);
            MeshGeometry.Solid[] near = [trigger, guard, bodies["lower half"], bodies["body bolts"], bodies["bolt"], bodies["magazine catch"]];
            var free = places.Where(p => new MeshGeometry.Solid(CarbineShapes.Round(CarbineShapes.Axis.Z, (p.X, p.Y, 0), 32, (-30, 16), (30, 16))) is var finger && !near.Any(b => MeshGeometry.Meet(finger, b)))
                .Select(p => new Vector3((float)p.X, (float)p.Y, 0.2f)).ToArray();
            Assert.True(free.Length > 0, $"no room for a finger: {size}");

            // And from there something of the weapon is met whichever way one goes: it is closed, with no more than a hand's grip's breadth to it.
            for (var degrees = 0; degrees < 360; degrees += 5)
            {
                var (sin, cos) = MathF.SinCos((degrees + 0.7f) * MathF.PI / 180);
                Assert.True(Along([trigger, guard, bodies["lower half"], bodies["grip"]], free[0], new Vector3(cos, sin, 0)) is { First: < 90 }, $"the guard is open at {degrees} degrees: {size}");
            }
        }
    }

    /// <summary>What is in front of the guard is the body's front and the barrel: nothing hangs there that is not a pistol's.</summary>
    [Fact]
    public void NothingStandsBeforeTheGuard() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        foreach (var parts in Three.Select(e => e.Parts))
        {
            var bodies = Bodies(parts, size);
            var front = bodies["trigger guard"].Box.Max.X / Millimetre;
            Assert.True(front < size.ReceiverMm - 8, $"the guard goes on to {front} mm: {size}");
            for (var x = front + 0.3f; x < size.ReceiverMm + size.BarrelMm; x += 2.5f)
            {
                for (var z = -12.3f; z < 13; z += 6.2f)
                {
                    Assert.True(Along(bodies.Values, new Vector3(x, -400, z), Vector3.UnitY) is not { } met || met.First - 400 > -45, $"something hangs {x} mm ahead: {size}");
                }
            }
        }
    });

    /// <summary>The bolt goes inside, and what draws it is its knob on the right. The body is closed with a seal that is seen all along its side, and four bolts hold it on each.</summary>
    [Fact]
    public void NothingSlidesOnTheOutside()
    {
        Assert.All(Three, e => Assert.False(e.Parts.Feeding.HasPort));
        foreach (var size in WeaponSizes.Some(Pistol))
        {
            var own = Pistol.Build(Pistol.Layout(size), First, CarbineLibrary.AllFinishes[0]).ToDictionary(b => b.Name);
            Assert.Single(own.Keys, name => name == "bolt" || name.Contains("handle", StringComparison.Ordinal) || name.Contains("slide", StringComparison.Ordinal));
            var (bolt, upper, lower, seal) = (new MeshGeometry.Solid(own["bolt"].Mesh), new MeshGeometry.Solid(own["upper half"].Mesh), new MeshGeometry.Solid(own["lower half"].Mesh), new MeshGeometry.Solid(own["seal"].Mesh));
            var side = upper.Box.Max.Z;
            Assert.InRange((bolt.Box.Max.Z - side) / Millimetre, 12, 20);
            var points = MeshAssert.Positions(own["bolt"].Mesh).ToArray();
            Assert.All(points.Where(p => p.Z < side), p => Assert.True(MeshGeometry.Inside(upper, p) || MeshGeometry.Inside(lower, p) || MeshGeometry.Inside(seal, p), $"the bolt is seen at {p / Millimetre}: {size}"));
            // What is outside is one knob, and no more: a glove's grip wide.
            var knob = points.Where(p => p.Z > side).ToArray();
            Assert.InRange((knob.Max(p => p.X) - knob.Min(p => p.X)) / Millimetre, 20, 36);
            Assert.InRange((knob.Max(p => p.Y) - knob.Min(p => p.Y)) / Millimetre, 10, 24);

            // Looked at from either side the seal is met first between the halves, but for the bolts over it and the knob.
            MeshGeometry.Solid[] others = [.. own.Values.Where(b => b.Name != "seal").Select(b => new MeshGeometry.Solid(b.Mesh))];
            foreach (var right in new[] { 1, -1 })
            {
                float To(MeshGeometry.Solid solid, float x) => Along([solid], new Vector3(x, (float)Pistol.Layout(size).Seam, right * 100), -right * Vector3.UnitZ)?.First ?? 999;
                var seen = Enumerable.Range(1, 27).Select(i => i * size.ReceiverMm / 28f).Count(x => others.All(b => To(b, x) > To(seal, x)));
                Assert.True(seen >= 22, $"the seal is seen in {seen} places of 27: {size}");
            }
            Assert.Equal(4, MeshGeometry.Pieces(own["body bolts"].Mesh).Length);
        }
    }

    /// <summary>With at least 1.5 mm of the grip round it all the way from the receiver to where the foot is rounded; and what is taken hold of comes out under the grip.</summary>
    [Fact]
    public void TheMagazineIsInTheGrip()
    {
        foreach (var size in WeaponSizes.Some(Pistol))
        {
            var m = Pistol.Layout(size);
            var box = CarbineLibrary.Find("feed-grip").Build(m).Single(b => b.Name == "magazine").Mesh;
            var down = new Vector3((float)-m.Lean.Sin, (float)-m.Lean.Cos, 0);
            var start = OnGrip(m, 0) * Millimetre;
            foreach (var key in new[] { "grip-plain", "grip-scales" })
            {
                var grip = new MeshGeometry.Solid(CarbineLibrary.Find(key).Build(m).Single(b => b.Name == "grip").Mesh);
                foreach (var corner in MeshAssert.Positions(box).Distinct().Where(p => Vector3.Dot(p - start, down) < 0.01f))
                {
                    var from = corner - Vector3.Dot(corner - start, down) * down;
                    var line = new WearPlace("a corner", WearCause.Edges, from, from + 0.092f * down, 0.01f, 1);
                    Assert.All(Enumerable.Range(0, 24), i => Assert.True(MeshGeometry.Inside(grip, Vector3.Lerp(line.From, line.To, i / 23f)), $"the magazine comes out through the {key}: {size}"));
                    Assert.True(MeshGeometry.Nearest(line, grip) >= 1.5f * Millimetre, $"{MeshGeometry.Nearest(line, grip) / Millimetre} mm of the {key} round the magazine: {size}");
                }
            }
        }

        var bodies = Bodies(First);
        Assert.InRange((bodies["grip"].Box.Min.Y - bodies["base plate"].Box.Min.Y) / Millimetre, 4, 15);
    }

    /// <summary>What stands on the rail is high enough for an eye behind a visor, and with nothing of any muzzle near the line.</summary>
    [Fact]
    public void TheSightStandsHigh() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        var m = Pistol.Layout(size);
        Assert.All(CarbineLibrary.In(Pistol, CarbineSlot.Sight).Where(sight => sight != Irons), sight => Assert.Equal(m.SightAxis, sight.SightAxis(m)));
        Assert.True(m.SightAxis >= 45, $"{m.SightAxis} mm: {size}");
        Assert.All(CarbineLibrary.In(Pistol, CarbineSlot.Muzzle), muzzle =>
            Assert.True(muzzle.Build(m).SelectMany(b => MeshAssert.Positions(b.Mesh)).Max(p => p.Y) / Millimetre < m.SightAxis - 15, $"the {muzzle.Name} is near the line of sight: {size}"));
    });

    private static CarbinePart Irons => CarbineLibrary.Find("sight-irons");

    /// <summary>With plain irons there is nothing on top: no body of the whole pistol goes 8 mm over its top, and still every muzzle is well under the line.</summary>
    [Fact]
    public void TheIronsAreLow() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        var m = Pistol.Layout(size);
        foreach (var muzzle in CarbineLibrary.In(Pistol, CarbineSlot.Muzzle))
        {
            var highest = Bodies(First.With(muzzle), size).MaxBy(b => b.Value.Box.Max.Y);
            Assert.True(highest.Value.Box.Max.Y / Millimetre < m.Top + 8, $"the {highest.Key} stands {highest.Value.Box.Max.Y / Millimetre - m.Top} mm over the body: {size}");
            var over = muzzle.Build(m).SelectMany(b => MeshAssert.Positions(b.Mesh)).Max(p => p.Y) / Millimetre;
            Assert.True(over < Irons.SightAxis(m) - 5, $"the {muzzle.Name} is near the irons' line: {size}");
        }
    });

    /// <summary>They stand in the body itself: every piece goes down in its top, and there is no rail; under a sight that stands on one there is.</summary>
    [Fact]
    public void TheIronsStandOnTheBodyItself() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        var m = Pistol.Layout(size);
        Assert.All(Irons.Build(m).SelectMany(b => MeshGeometry.Pieces(b.Mesh)), piece =>
            Assert.True(MeshAssert.Positions(piece).Min(p => p.Y) / Millimetre < m.Top - 0.5, $"something of the irons stands over the body: {size}"));
        Assert.All(CarbineLibrary.In(Pistol, CarbineSlot.Sight), sight => Assert.Equal(sight != Irons, Bodies(First.With(sight), size).ContainsKey("rail")));
    });

    /// <summary>Looking along the line, a little under it, the post is seen in the notch's middle with light on each side of it, and then the notch's own sides; over it nothing is met.</summary>
    [Fact]
    public void TheIronsAreAimedAlong() => Assert.All(WeaponSizes.Some(Pistol), size =>
    {
        var m = Pistol.Layout(size);
        var bodies = Bodies(First, size).Values;
        float? Met(double under, float right) => Along(bodies, new Vector3(-300, (float)(Irons.SightAxis(m) - under), right), Vector3.UnitX)?.First - 300;
        Assert.True(Met(1, 0.1f) > m.Receiver / 2, $"the post is not in the notch: {size}");
        foreach (var side in new[] { 1, -1 })
        {
            Assert.True(Met(1, side * 2.1f) is null, $"no light beside the post: {size}");
            Assert.True(Met(1, side * 5f) < m.Receiver / 4, $"the notch has no sides: {size}");
        }

        foreach (var right in new[] { -5f, -2.1f, 0.1f, 2.1f, 5f })
        {
            Assert.True(Met(-0.3, right) is null, $"something is over the line: {size}");
        }
    });

    /// <summary>What lifts the pistol to the eye is told where the line is, and not where a sight on a rail would have it.</summary>
    [Theory]
    [InlineData("pistol", 26)]
    [InlineData("pistol mended", 54)]
    [InlineData("pistol guarded", 54)]
    public void TheEyeIsToldWhereTheLineIs(string name, int over) =>
        Assert.Equal(new Logic.Point2(75, over), WeaponMeasures.Of(CarbineMix.Of(Three.Single(e => e.Name == name)), CarbineBench.Middle()).OfTheFrame.SightLine);

    /// <summary>They are nobody's: another short frame that leaves its top free takes them. But they are for what is held out: with a stock at the shoulder no eye comes down to them.</summary>
    [Fact]
    public void TheIronsAreForWhatIsHeldOut()
    {
        Assert.Equal("nobody can look along the plain irons with a stock at the shoulder", new CarbineFit(CarbineTarget.Frame, CarbineTarget.Frame.Range.Usual).WhyNot(CarbineLibrary.Standard.With(Irons)));
        BareFrame.AsDraft();
        var other = BareFrame.Frame with
        {
            Takes = BareFrame.Frame.Takes!.Append(Irons.Key).ToHashSet(),
            Build = (m, parts, finish) => BareFrame.Frame.Build(m, parts, finish).Where(b => b.Name != "rail"),
        };
        var held = CarbineParts.StoredOn(other, Irons.Key);
        Assert.Null(new CarbineFit(other, other.Range.Usual).WhyNot(held));
        Assert.Equal("", new CarbineRules(other, other.Range.Usual).Report(held));
    }

    public static TheoryData<int> Sizes() => [.. Enumerable.Range(0, WeaponSizes.Some(Pistol).Length)];

    /// <summary>All thirty-two, by the rules of every weapon, held in one hand.</summary>
    [Theory]
    [MemberData(nameof(Sizes))]
    public void EveryPistolThatCanBeBuiltKeepsTheRules(int place)
    {
        var size = WeaponSizes.Some(Pistol)[place];
        var (rules, fit) = (new CarbineRules(Pistol, size), new CarbineFit(Pistol, size));
        CarbineParts[] choices = [.. CarbineMixes.EveryOn(Pistol)];
        Assert.Equal(32, choices.Select(parts => string.Join(' ', parts.Keys)).Distinct().Count());
        Assert.Equal("", string.Join('\n', choices.Select(parts => fit.WhyNot(parts) ?? "").Concat(choices.Select(rules.Report)).Concat(rules.FrameFaults()).Where(fault => fault.Length > 0)));
        Assert.All(choices, parts => Assert.Same(WeaponHandling.OneHanded, fit.Held(parts)));
    }

    [Theory]
    [InlineData("pistol", 2100)]
    [InlineData("pistol mended", 2700)]
    [InlineData("pistol guarded", 2700)]
    public void ItIsLightEnough(string name, int most)
    {
        Assert.InRange(Triangles(Pistol.Assemble(Usual, PartsOf(name))), 1, most);
        foreach (var size in WeaponSizes.Some(Pistol))
        {
            var m = Pistol.Layout(size);
            foreach (var (key, part) in new[] { ("sight-irons", 220), ("grip-scales", 420), ("feed-grip", 260) })
            {
                Assert.InRange(Triangles(CarbineLibrary.Find(key).Build(m)), 1, part);
            }

            Assert.InRange(Triangles(Pistol.Build(m, PartsOf(name), CarbineLibrary.AllFinishes[0])), 1, 850);
        }
    }

    [Fact]
    public void NoPistolThatCanBeBuiltIsHeavy()
    {
        Assert.Equal((850, 4600), (Pistol.MostOwnTriangles, Pistol.MostTriangles));
        // In the longest there is most room for the rail's teeth, which are what grows.
        var most = Pistol.Range.Most;
        Assert.All(CarbineMixes.EveryOn(Pistol), parts =>
        {
            Assert.InRange(Triangles(Pistol.Build(Pistol.Layout(most), parts, CarbineLibrary.AllFinishes[0])), 1, 850);
            Assert.InRange(Triangles(Pistol.Assemble(most, parts)), 1, 4600);
        });
    }

    [Fact]
    public void TheyAreDifferentPistols()
    {
        Assert.Equal(["pistol", "pistol mended", "pistol guarded"], Three.Select(e => e.Name));
        Assert.Equal(["finish-dark-grey", "finish-sand", "finish-green"], Three.Select(e => e.Finish.Key));
        var outlines = Three.Select(e => Outline(Pistol.Assemble(Usual, e.Parts))).ToArray();
        foreach (var (one, other) in new[] { (0, 1), (0, 2), (1, 2) })
        {
            var (a, b) = (Three[one].Parts, Three[other].Parts);
            var others = Pistol.Slots.Count(slot => !a[slot].Build(Layout).Select(p => MeshAssert.Hash(p.Mesh)).SequenceEqual(b[slot].Build(Layout).Select(p => MeshAssert.Hash(p.Mesh))));
            Assert.True(others >= 2, $"{Three[one].Name} and {Three[other].Name} have other bodies in only {others} slots");
            var (either, both) = (outlines[one].Union(outlines[other]).Count(), outlines[one].Intersect(outlines[other]).Count());
            Assert.True(either - both >= 0.04 * either, $"{Three[one].Name} and {Three[other].Name} have {1 - both / (double)either:P1} of their outline by themselves");
        }
    }

    /// <summary>What is dark seen from the side, square millimetre by square millimetre.</summary>
    private static HashSet<(int X, int Y)> Outline(IEnumerable<TargetPart> bodies)
    {
        var dark = new HashSet<(int, int)>();
        foreach (var t in bodies.SelectMany(b => new MeshGeometry.Solid(b.Mesh).Triangles))
        {
            var (a, b, c) = (t.A / Millimetre, t.B / Millimetre, t.C / Millimetre);
            float Side(Vector3 p, Vector3 q, float x, float y) => (q.X - p.X) * (y - p.Y) - (q.Y - p.Y) * (x - p.X);
            for (var x = (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X))); x <= MathF.Max(a.X, MathF.Max(b.X, c.X)); x++)
            {
                for (var y = (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y))); y <= MathF.Max(a.Y, MathF.Max(b.Y, c.Y)); y++)
                {
                    var (one, two, three) = (Side(a, b, x + 0.5f, y + 0.5f), Side(b, c, x + 0.5f, y + 0.5f), Side(c, a, x + 0.5f, y + 0.5f));
                    if ((one >= 0 && two >= 0 && three >= 0) || (one <= 0 && two <= 0 && three <= 0))
                    {
                        dark.Add((x, y));
                    }
                }
            }
        }

        return dark;
    }

    /// <summary>The frame is one and the same in all three. Only its barrel ends where the muzzle's part says, and under a sight that stands on one it has a rail, with teeth where the sight's foot leaves room for them.</summary>
    [Fact]
    public void TheyShareWhatTheyShare()
    {
        string[][] own = [.. Three.Select(e => Pistol.Build(Layout, e.Parts, e.Finish).Where(b => b.Name is not ("barrel" or "rail")).Select(b => $"{b.Name} {MeshAssert.Hash(b.Mesh)}").ToArray())];
        Assert.True(own[0].Length >= 9);
        Assert.All(own, bodies => Assert.Equal(own[0], bodies));
        Assert.All(Three, e => Assert.Equal(Three[0].Parts[CarbineSlot.Feed], e.Parts[CarbineSlot.Feed]));
        Assert.Equal(PartsOf("pistol")[CarbineSlot.Grip], PartsOf("pistol guarded")[CarbineSlot.Grip]);
        // And what they have of the long weapons' is those parts themselves.
        Assert.Equal(8, Pistol.Takes!.Count(CarbineLibrary.All.Select(p => p.Key).Contains));
        Assert.Equal(New.Order(StringComparer.Ordinal), Pistol.Takes!.Except(CarbineLibrary.All.Select(p => p.Key)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ItWearsWhereItIsHeldAndSheathed() => Assert.All(Three, e =>
    {
        var (m, places) = (Layout, Pistol.WornPlaces(Usual, e.Parts));
        void Worn(string what, WearCause cause, Vector3 at, float within) => Assert.True(
            places.Any(w => w.Cause == cause && w.Strength >= 0.5f && w.Distance(at * Millimetre) < within * Millimetre), $"the {e.Name} is not worn by {cause} at {what}");
        Worn("the grip", WearCause.Hands, new Vector3(m.Measures.GripHand.X, m.Measures.GripHand.Y, 0), 6);
        Worn("the knob", WearCause.Hands, KnobMiddle(e), 6);
        // A square brake is knocked on its lower edge.
        Worn("the muzzle", WearCause.Edges, new Vector3((float)m.Muzzle, 0, 0), 20);
        Worn("the muzzle", WearCause.PowderGas, new Vector3((float)m.Muzzle, 0, 0), 6);
        foreach (var z in new[] { -13f, 13f })
        {
            Worn("the front's edges", WearCause.Edges, new Vector3((float)m.Receiver - 3, 2, z), 8);
        }
    });

    private static Vector3 KnobMiddle(CarbineExample of)
    {
        var points = MeshAssert.Positions(Pistol.Assemble(Usual, of.Parts).Single(b => b.Name == "bolt").Mesh).ToArray();
        var outer = points.Where(p => p.Z > points.Max(q => q.Z) - 0.001f).ToArray();
        return (outer.Aggregate(Vector3.Min) + outer.Aggregate(Vector3.Max)) / 2 / Millimetre;
    }

    /// <summary>Before the owner has said yes to its look none of it is released: it is found by its name and its key, and is in none of the lists.</summary>
    [Fact]
    public void AllOfItIsADraft()
    {
        Assert.Contains(Pistol, CarbineLibrary.DraftFrames);
        Assert.DoesNotContain(Pistol, CarbineLibrary.AllFrames);
        Assert.Equal(New.Order(StringComparer.Ordinal), CarbineLibrary.DraftParts.Select(p => p.Key).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(CarbineLibrary.All, CarbineLibrary.DraftParts.Contains);
        Assert.Equal(Three, CarbineLibrary.DraftExamples);
        Assert.DoesNotContain(CarbineLibrary.Examples, Three.Contains);
        Assert.Equal("pistol mended: frame-pistol, sight-trestle, muzzle-rings, feed-grip, grip-scales, finish-sand", new CarbineLine(CarbineMix.Of(Three[1]), CarbineBench.Middle(), null, null).Write());
        Assert.Same(Three[0], CarbineLine.Read("pistol").Mix.Example);
    }
}

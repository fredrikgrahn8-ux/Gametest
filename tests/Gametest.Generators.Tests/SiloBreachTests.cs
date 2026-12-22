using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>What somebody with a torch and a crowbar has done to the silo, and what one sees of it.</summary>
public class SiloBreachTests
{
    // Where a standing player's eyes are, and the front's face.
    private const float Eye = 1.65f;
    private const float Front = 1.272f;

    // What the torch burns away is narrower than this, and nothing that has no cause is wider.
    private const float Kerf = 0.012f;

    private static readonly SiloLock[] Locks = [SiloLock.Shut, SiloLock.Open, SiloLock.Broken];

    private static readonly string[] Lips = ["cut edge", "torn edge"];

    // Where one stands who looks in: so far from the silo's middle, and to the side.
    private static readonly float[] Away = [1.75f, 2.2f, 3f, 5f];
    private static readonly float[] Aside = [-0.7f, 0f, 0.7f];

    private static readonly ThingRules Broken = new(SiloForm.Build(SiloState.LockBroken));

    // What goes up with the vessel, and all that is on the pieces that were cut out.
    private static readonly string[] Lifted = ["vessel", "skirt", "vessel seams", "gauge frames", "hopper"];
    private static readonly string[] Pieces = ["cut plates", "cut plates' edges", "hatch", "hatch hinges", "hatch handle", "lock boss", "boss keyway"];

    private static readonly string[] Holding = ["yokes", "yoke claws", "yoke rods", "yoke links", "yoke toes", "rod guides"];
    private static readonly string[] Ends = ["bar ends"];
    private static readonly string[] Lying = ["front bolts", "frozen beads"];

    private static SiloState[] States => [.. SiloFormTests.States];

    public static TheoryData<int> Fronts() => [0, 1];

    public static TheoryData<int> Indexes() => SiloFormTests.Indexes();

    /// <summary>The pieces are what is missing: put back, they fill the hole but for what the torch burnt away, and lie in it and not over each other.</summary>
    [Theory]
    [MemberData(nameof(Fronts))]
    public void ThePiecesFitTheHoleTheyCameFrom(int front)
    {
        var hole = OnFront(SiloForm.CutHoles[front]);
        var pieces = PiecesOf(front).Select(p => OnFront(p.Home)).ToArray();
        Assert.Equal(2, pieces.Length);
        // The burnt width along the hole's edge and between the pieces, and no more.
        var burnt = Area(hole) - pieces.Sum(Area);
        Assert.InRange(burnt / Area(hole), 0.01f, 0.035f);
        Assert.All(pieces.SelectMany(p => p), p => Assert.True(IsIn(hole, p), $"a piece reaches out of its hole at {p}"));
        Assert.All(pieces[0], p => Assert.False(IsIn(pieces[1], p), $"the pieces lie over each other at {p}"));
        // Every point of the hole's edge has its like on a piece.
        Assert.All(hole, h => Assert.InRange(pieces.SelectMany(p => p).Min(p => Vector2.Distance(p, h)), 0.001f, Kerf));
    }

    /// <summary>The pieces that lie about are those: as big as before, but for a corner that the crowbar has bent; and the numbers are the forms' own.</summary>
    [Fact]
    public void ThePiecesAreAsBigWhereTheyLieAsTheyWereInTheFront()
    {
        var bent = 0;
        foreach (var piece in SiloForm.CutPieces)
        {
            foreach (var (a, b) in Enumerable.Range(0, piece.Home.Length).SelectMany(a => Enumerable.Range(0, a).Select(b => (a, b))))
            {
                var (before, now) = (Vector3.Distance(piece.Home[a], piece.Home[b]), Vector3.Distance(piece.Now[a], piece.Now[b]));
                bent += MathF.Abs(before - now) > 1e-4f ? 1 : 0;
                Assert.InRange(before - now, -1e-4f, 0.06f);
            }

            Assert.InRange(piece.Now.Max(p => p.Y) - piece.Now.Min(p => p.Y), 0.8f, 1.15f);
        }

        Assert.InRange(bent, 1, 1000);
        var edges = MeshAssert.Positions(Part(SiloState.CasingOpen, "cut plates' edges")).ToArray();
        Assert.All(SiloForm.CutPieces.SelectMany(p => p.Now), p => Assert.Contains(edges, e => Vector3.Distance(e, p) < 0.0031f));
        var lips = Lips.SelectMany(n => MeshAssert.Positions(Part(SiloState.CasingOpen, n))).ToArray();
        Assert.All(SiloForm.CutHoles.SelectMany(h => h), p => Assert.Contains(lips, e => Vector2.Distance(new(e.Y, e.Z), new(p.Y, p.Z)) < 1e-4f));
    }

    /// <summary>A hand that is in a hurry draws no rectangle: each side wanders, some of the way is a spur where the torch was lit again, and the two fronts differ.</summary>
    [Theory]
    [MemberData(nameof(Fronts))]
    public void TheCutWanders(int front)
    {
        var hole = OnFront(SiloForm.CutHoles[front]);
        var middle = hole.Aggregate((a, b) => a + b) / hole.Length;
        foreach (var way in new[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY })
        {
            // Of the points on that side, away from the corners.
            var side = hole.Where(p => Vector2.Dot(Vector2.Normalize(p - middle), way) > 0.8f).Select(p => Vector2.Dot(p - middle, way)).ToArray();
            Assert.InRange(side.Max() - side.Min(), 0.02f, 0.12f);
        }

        var turns = Enumerable.Range(0, hole.Length).Select(i =>
        {
            var (a, b) = (hole[i] - hole[(i + hole.Length - 1) % hole.Length], hole[(i + 1) % hole.Length] - hole[i]);
            return MathF.Atan2(a.X * b.Y - a.Y * b.X, Vector2.Dot(a, b)) * 180 / MathF.PI;
        }).ToArray();
        // The corners go one way; a wandering line goes both, and a spur is sharp.
        Assert.InRange(turns.Count(t => t < -4), 10, hole.Length);
        Assert.InRange(turns.Count(t => MathF.Abs(t) > 60), 4, 12);
        Assert.All(hole.Zip(OnFront(SiloForm.CutHoles[1 - front])), p => Assert.True(Vector2.Distance(p.First, p.Second) is > 1e-5f and < 0.012f));
    }

    /// <summary>One corner of the hole has been torn and stands out from the front; the rest of its edge is as good as flat, and one sees how thick the plate is.</summary>
    [Fact]
    public void WhereItWasTornItIsBentOut()
    {
        var torn = MeshGeometry.Pieces(Part(SiloState.CasingOpen, "torn edge")).Select(m => new MeshGeometry.Solid(m).Box).ToArray();
        Assert.Equal(2, torn.Count(b => Out(b) > Front + 0.045f));
        Assert.InRange(torn.Max(Out), Front, Front + 0.09f);
        var cut = MeshGeometry.Pieces(Part(SiloState.CasingOpen, "cut edge")).Select(m => new MeshGeometry.Solid(m).Box).ToArray();
        // At its ends a burnt stretch goes over into a torn one.
        Assert.All(cut, b => Assert.InRange(Out(b), Front, Front + 0.045f));
        Assert.All(cut, b => Assert.InRange(b.Max.X - b.Min.X, 0.02f, 0.07f));

        static float Out((Vector3 Min, Vector3 Max) b) => MathF.Max(MathF.Abs(b.Min.X), MathF.Abs(b.Max.X));
    }

    [Fact]
    public void WhatRanFromTheCutHangsUnderIt()
    {
        var beads = MeshGeometry.Pieces(Part(SiloState.CasingOpen, "frozen beads")).Select(m => new MeshGeometry.Solid(m).Box).ToArray();
        var lying = beads.Where(b => b.Min.Y < 0.92f).ToArray();
        Assert.InRange(lying.Length, 2, 12);
        Assert.InRange(beads.Length - lying.Length, 12, 40);
        Assert.All(beads.Except(lying), b => Assert.True(b.Max.Y - b.Min.Y > 1.2f * (b.Max.Z - b.Min.Z), "what has run is longer than it is wide"));
        // Points of the cut, a centimetre or two apart.
        var cut = SiloForm.CutHoles.SelectMany(h => Enumerable.Range(0, 20 * h.Length).Select(i => Vector3.Lerp(h[i / 20], h[(i / 20 + 1) % h.Length], i % 20 / 20f))).ToArray();
        Assert.All(beads.Except(lying), b => Assert.Contains(cut, p => MathF.Abs(p.Z - (b.Min.Z + b.Max.Z) / 2) < 0.03f && p.Y > b.Min.Y && p.Y - b.Max.Y < 0.01f));
    }

    /// <summary>On each side one piece has a corner in the sand, and the other is off the ground and holds to the front by what was not cut.</summary>
    [Fact]
    public void OnePieceIsOnTheGroundAndOneHangs()
    {
        var parts = SiloForm.Build(SiloState.CasingOpen).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        var hinges = MeshGeometry.Pieces(Part(SiloState.CasingOpen, "cut hinges")).Select(m => new MeshGeometry.Solid(m)).ToArray();
        Assert.Equal(2, hinges.Length);
        foreach (var piece in MeshGeometry.Pieces(Part(SiloState.CasingOpen, "cut plates' edges")).Select(m => new MeshGeometry.Solid(m)))
        {
            var isDown = piece.Box.Min.Y < 0.04f;
            Assert.Equal(isDown, MeshGeometry.Meet(piece, parts["thrown sand"]));
            Assert.Equal(!isDown, hinges.Any(h => MeshGeometry.Meet(h, piece) && MeshGeometry.Meet(h, parts["front plates"])));
            Assert.True(isDown || piece.Box.Min.Y > 0.95f);
        }

        Assert.Equal(2, MeshGeometry.Pieces(Part(SiloState.CasingOpen, "cut plates' edges")).Count(m => new MeshGeometry.Solid(m).Box.Min.Y < 0.04f));
    }

    /// <summary>
    /// The yoke says how the lock is: level across the vessel with its claws on the ring, level and down at the casing, or with one end up and one down.
    /// </summary>
    [Fact]
    public void TheYokeFollowsTheLock()
    {
        var (shut, open, broken) = (Yoke(SiloState.CasingOpen), Yoke(SiloState.LockOpen), Yoke(SiloState.LockBroken));
        Assert.Equal(Yoke(SiloState.Closed), shut);
        Assert.InRange(shut.Max.Y - shut.Min.Y, 0.1f, 0.2f);
        Assert.InRange(shut.Min.Y - open.Min.Y, 0.7f, 0.9f);
        Assert.Equal(shut.Max.Y - shut.Min.Y, open.Max.Y - open.Min.Y, 1e-4f);
        Assert.InRange(broken.Max.Y - broken.Min.Y, 0.75f, 1f);
        Assert.InRange(shut.Max.Z - shut.Min.Z, 1.5f, 1.7f);

        static (Vector3 Min, Vector3 Max) Yoke(SiloState state) =>
            MeshGeometry.Pieces(Part(state, "yokes")).Select(m => new MeshGeometry.Solid(m).Box).Single(b => b.Min.X > 0);
    }

    /// <summary>
    /// While the lock is shut each claw has the ring under its tip, a hair from it, and none goes into the vessel: neither when that is held nor when it has been turned out on its rails, which may be
    /// done first. Else no claw is over it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheClawsHoldTheRingWhileTheLockIsShut(int i)
    {
        if (States[i].Vessel == SiloVessel.Gone)
        {
            return;
        }

        var vessel = new MeshGeometry.Solid(Part(States[i], "vessel"));
        var claws = MeshGeometry.Pieces(Part(States[i], "yoke claws")).Select(m => new MeshGeometry.Solid(m)).ToArray();
        Assert.Equal(4, claws.Length);
        Assert.All(claws, c =>
        {
            Assert.False(MeshGeometry.Meet(c, vessel));
            // Under so many square centimetres of it there is the ring.
            var over = 0;
            for (var x = c.Box.Min.X; x < c.Box.Max.X; x += 0.005f)
            {
                for (var z = c.Box.Min.Z; z < c.Box.Max.Z; z += 0.005f)
                {
                    var foot = MeshGeometry.Crossings(c, new Vector3(x, 3.4f, z), Vector3.UnitY);
                    over += foot.Length > 0 && MeshGeometry.Crossings(vessel, new Vector3(x, 3.4f + foot[0], z), -Vector3.UnitY) is [var gap, ..] && gap < 0.004f ? 1 : 0;
                }
            }

            Assert.Equal(States[i].Lock == SiloLock.Shut, over * 0.25f > 5);
            Assert.True(over == 0 || States[i].Lock == SiloLock.Shut);
        });
    }

    /// <summary>The yoke is on its rods in every state, at both its ends, also when it has come down askew.</summary>
    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheYokeIsOnBothItsRods(int i)
    {
        var rods = MeshGeometry.Pieces(Part(States[i], "yoke rods")).Select(m => new MeshGeometry.Solid(m)).ToArray();
        Assert.Equal(4, rods.Length);
        foreach (var yoke in MeshGeometry.Pieces(Part(States[i], "yokes")).Select(m => new MeshGeometry.Solid(m)))
        {
            var on = rods.Where(r => MeshGeometry.Meet(r, yoke)).Select(r => r.Box).ToArray();
            Assert.Equal(2, on.Length);
            Assert.True(MathF.Abs(on[0].Min.Z + on[0].Max.Z - on[1].Min.Z - on[1].Max.Z) / 2 > 1.2f, "they are at its two ends");
        }
    }

    /// <summary>When the lock has been opened the freed vessel goes straight up past the yoke. What a broken one still blocks has to be forced aside.</summary>
    [Fact]
    public void AnOpenedYokeIsOutOfTheVesselsWayUp()
    {
        var parts = SiloForm.Build(SiloState.VesselFree).ToDictionary(p => p.Name, p => p.Mesh);
        var held = Holding.Select(n => (Name: n, Solid: new MeshGeometry.Solid(parts[n]))).ToArray();
        // Seen from above: over no point of what is lifted is there any of it.
        ThingRules.None(
            from name in Lifted
            from t in new MeshGeometry.Solid(parts[name]).Triangles
            from p in new[] { t.A, t.B, t.C, (t.A + t.B) / 2, (t.B + t.C) / 2, (t.C + t.A) / 2, (t.A + t.B + t.C) / 3 }.Concat(Enumerable.Range(1, 9).SelectMany(k => new[] { Vector3.Lerp(t.A, t.B, k / 10f), Vector3.Lerp(t.B, t.C, k / 10f), Vector3.Lerp(t.C, t.A, k / 10f) })).ToArray()
            from h in held
            where MeshGeometry.Crossings(h.Solid, p, Vector3.UnitY).Length > 0
            select $"the {name} at {p} meets the {h.Name} on its way up");
    }

    /// <summary>
    /// The rods stand on something in every state: on the lock's toes, or on the beam when those are drawn aside or gone. A toe that has been drawn aside is clear of the rod.
    /// </summary>
    [Fact]
    public void TheRodsStandOnTheLocksToesOrOnTheBeam()
    {
        foreach (var how in Locks)
        {
            var state = new SiloState(true, how, SiloVessel.Held);
            var (toes, frame) = (new MeshGeometry.Solid(Part(state, "yoke toes")), new MeshGeometry.Solid(Part(state, "frame")));
            var rods = MeshGeometry.Pieces(Part(state, "yoke rods")).Select(m => new MeshGeometry.Solid(m)).ToArray();
            Assert.Equal(4, rods.Length);
            Assert.Equal(how switch { SiloLock.Shut => 4, SiloLock.Open => 0, _ => 2 }, rods.Count(r => MeshGeometry.Meet(r, toes)));
            Assert.Equal(how switch { SiloLock.Shut => 4, SiloLock.Open => 0, _ => 2 }, rods.Count(r => r.Box.Min.Y > 1.69f));
            Assert.Equal(how switch { SiloLock.Shut => 0, SiloLock.Open => 4, _ => 2 }, rods.Count(r => MeshGeometry.Meet(r, frame) && r.Box.Min.Y < 0.901f));
        }
    }

    /// <summary>One sees how the lever moves the yoke: a link from it to the toe under the left rod, whole while the lever is, and torn off from it when it is broken.</summary>
    [Fact]
    public void ALinkGoesFromTheLeverToTheRodsToe()
    {
        foreach (var how in Locks)
        {
            var state = new SiloState(true, how, SiloVessel.Held);
            var (toes, lever, box) = (new MeshGeometry.Solid(Part(state, "yoke toes")), new MeshGeometry.Solid(Part(state, "lock bar")), new MeshGeometry.Solid(Part(state, "lock box")));
            var links = MeshGeometry.Pieces(Part(state, "yoke links")).Select(m => new MeshGeometry.Solid(m)).ToArray();
            Assert.Equal(how == SiloLock.Broken ? 0 : 2, links.Count(l => MeshGeometry.Meet(l, lever) && MeshGeometry.Meet(l, toes)));
            Assert.Equal(how == SiloLock.Broken ? 2 : 4, links.Count(l => MeshGeometry.Meet(l, toes)));
            Assert.True(links.Count(l => MeshGeometry.Meet(l, box)) >= 2);
            // And it is seen by one who stands before the hole.
            var rules = new ThingRules(SiloForm.Build(state));
            var seen = rules.Picture(new Vector3(-3.2f, Eye, -0.4f), 0.55f, 2.2f, 0.01f).Count(n => n == "yoke links");
            Assert.InRange(seen, 60, 2000);
        }
    }

    /// <summary>The flaps that are turned over hang against their stops, and do not hang in them.</summary>
    [Fact]
    public void TheTurnedFlapsRestAgainstTheirStops()
    {
        var (flaps, stops) = (new MeshGeometry.Solid(Part(SiloState.VesselFree, "grille")), new MeshGeometry.Solid(Part(SiloState.VesselFree, "flap stops")));
        Assert.InRange(stops.Box.Max.X - flaps.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => p.X > 0).Min(p => p.X), 0, 0.004f);
        Assert.True(MeshGeometry.Meet(flaps, stops));
    }

    /// <summary>
    /// Neither piece goes through anything that was there before it, whether it lies or hangs; nor does the bar that fell go into a bolt or into slag that has lain down after it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Indexes))]
    public void WhatWasCutOutGoesThroughNothing(int i)
    {
        if (!States[i].IsCut)
        {
            return;
        }

        var rules = new ThingRules(SiloForm.Build(States[i]));
        // They touch the beam, the post and the sand, which is asked of what lies loose; and hang by their strap.
        ThingRules.None(rules.Meeting(Pieces, "cut hinges", "frame", "thrown sand", "drifted sand"));
        if (States[i].Lock == SiloLock.Broken)
        {
            ThingRules.None(rules.Meeting(Ends, "lock bar"));
            ThingRules.None(rules.Meeting(Lying, "front plates", "cut edge", "torn edge", "frame", "cut plates", "cut plates' edges").Where(f => f.Contains("lock bar", StringComparison.Ordinal)));
        }
    }

    /// <summary>A bar that has been broken is no shorter bar: its end is uneven, and bright steel stands out of the coat.</summary>
    [Fact]
    public void TheBrokenBarIsShearedAndLiesOnItsBroadSide()
    {
        var bars = MeshGeometry.Pieces(Part(SiloState.LockBroken, "lock bar")).Select(m => new MeshGeometry.Solid(m).Box).Where(b => b.Min.Y < 0.95f).ToArray();
        Assert.Equal(2, bars.Length);
        Assert.All(bars, b => Assert.InRange(b.Max.Y - b.Min.Y, 0.07f, 0.09f));
        Assert.All(bars, b => Assert.InRange(b.Max.Z - b.Min.Z, 0.45f, 0.56f));
        var ends = MeshGeometry.Pieces(Part(SiloState.LockBroken, "bar ends")).Select(m => new MeshGeometry.Solid(m).Box).ToArray();
        Assert.Equal(4, ends.Length);
        Assert.All(ends, e => Assert.InRange(e.Max.Z - e.Min.Z, 0.05f, 0.18f));
    }

    /// <summary>
    /// One who stands before a hole and looks in and down sees the hopper, a floor and a wall behind them, and never the ground under the silo or beyond it.
    /// </summary>
    [Theory]
    [InlineData(SiloVessel.Held)]
    [InlineData(SiloVessel.Free)]
    [InlineData(SiloVessel.Gone)]
    public void NoSandIsSeenThroughTheFloor(SiloVessel vessel)
    {
        var rules = new ThingRules(SiloForm.Build(new SiloState(true, SiloLock.Open, vessel)));
        var ground = new List<string>();
        foreach (var way in new[] { 1, -1 })
        {
            foreach (var eye in from away in Away from aside in Aside select new Vector3(way * away, Eye, aside))
            {
                for (var u = -0.42f; u <= 0.42f; u += 0.06f)
                {
                    // Over the wall, when nothing stands between, one looks out through the other hole: only what is looked down at is asked for then.
                    for (var v = 1.18f; v < (vessel == SiloVessel.Gone ? 1.32f : 1.46f); v += 0.04f)
                    {
                        // Whatever is met before the front's own plane is before the hole and not in it.
                        var through = new Vector3(way * Front, v, u);
                        var (distance, name) = rules.Look(through, Vector3.Normalize(through - eye));
                        if (name.Length == 0 || name is "drifted sand" || through.Y + Vector3.Normalize(through - eye).Y * distance < 0.85f)
                        {
                            ground.Add($"{name} {distance:F2} m beyond {through} from {eye}");
                        }
                    }
                }
            }
        }

        ThingRules.None(ground);
    }

    /// <summary>Through the hole one sees what the vessel holds, whatever the lock is like.</summary>
    [Fact]
    public void TheOreIsSeenFromTheHole()
    {
        foreach (var how in Locks)
        {
            var state = new SiloState(true, how, SiloVessel.Held);
            foreach (var box in MeshGeometry.Pieces(Part(state, "ore")).Select(m => new MeshGeometry.Solid(m).Box))
            {
                var at = (box.Min + box.Max) / 2;
                var eye = new Vector3(MathF.Sign(at.X) * 2.6f, Eye, 0);
                Assert.Equal("ore", new ThingRules(SiloForm.Build(state)).Look(eye, Vector3.Normalize(at - eye)).Name);
            }
        }
    }

    /// <summary>The feet are bedded in: over most of each there is sand, and at its outer corner one sees that it is there.</summary>
    [Fact]
    public void SandHasBlownOverTheFeet()
    {
        foreach (var (x, z) in new[] { (1, 1), (-1, 1), (-1, -1), (1, -1) })
        {
            var under = (from u in Enumerable.Range(0, 12) from v in Enumerable.Range(0, 12) select new Vector3(x * (1.13f + 0.03f * u), 0.6f, z * (1.13f + 0.03f * v)))
                .Select(p => Broken.Look(p, -Vector3.UnitY)).Where(h => h.Name is "drifted sand" or "thrown sand" or "feet").Select(h => h.Name).ToArray();
            Assert.InRange(under.Count(n => n.EndsWith("sand", StringComparison.Ordinal)) / (float)under.Length, 0.45f, 0.99f);
        }

        var heaps = new MeshGeometry.Solid(Part(SiloState.LockBroken, "drifted sand")).Box;
        Assert.True(heaps.Min.Y > -1e-6f && heaps.Max.Y < 0.25f);
    }

    private static CutPiece[] PiecesOf(int front) => [.. SiloForm.CutPieces.Skip(2 * front).Take(2)];

    private static Mesh Part(SiloState state, string name) => SiloForm.Build(state).Single(p => p.Name == name).Mesh;

    // As one sees it who stands before it: to the right and up.
    private static Vector2[] OnFront(Vector3[] points) => [.. points.Select(p => new Vector2(p.X > 0 ? -p.Z : p.Z, p.Y))];

    private static float Area(Vector2[] outline) =>
        Enumerable.Range(0, outline.Length).Sum(i => outline[i].X * outline[(i + 1) % outline.Length].Y - outline[(i + 1) % outline.Length].X * outline[i].Y) / 2;

    private static bool IsIn(Vector2[] outline, Vector2 p) => Enumerable.Range(0, outline.Length).Count(i =>
    {
        var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
        return a.Y > p.Y != b.Y > p.Y && p.X < a.X + (p.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X);
    }) % 2 == 1;
}

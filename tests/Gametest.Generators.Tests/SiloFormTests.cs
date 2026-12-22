using System.Numerics;

namespace Gametest.Generators.Tests;

public class SiloFormTests
{
    // From the rules: a hand reaches the silo from here, in metres from its middle.
    private const float Reach = 3.5f;

    // Where a standing player's eyes are.
    private const float Eye = 1.65f;

    private static readonly Vector3[] Worked = [Vector3.UnitX, -Vector3.UnitX];

    // What a closed front shows, what a freed vessel must be clear of, and what no job touches.
    private static readonly string[] Front = ["front plates", "hatch", "hatch handle", "lock boss", "keyway"];
    private static readonly string[] Held = ["clamps", "casing", "shoulder", "casing ribs", "frame", "grille", "ladder", "feed pipe", "rail brackets", "lock bar"];
    private static readonly string[] Shell = ["casing", "shoulder", "front plates"];
    private static readonly string[] Inside = ["rails", "clamps", "lock box", "lock hub", "lock cover", "lock works", "lock tumblers", "lock bar", "bar ends", "vessel"];
    private static readonly string[] Untouched = ["feet", "frame", "anchor bolts", "casing", "shoulder", "casing ribs", "casing bolts", "ladder", "rungs", "feed pipe"];

    private static readonly Dictionary<SiloState, ThingRules> Built = [];

    /// <summary>Every state that the job can be in, those with names first.</summary>
    private static SiloState[] States =>
        [.. SiloState.Named.Select(n => n.State).Concat(
            from how in Enum.GetValues<SiloLock>()
            from vessel in Enum.GetValues<SiloVessel>()
            where how != SiloLock.Shut || vessel != SiloVessel.Gone
            select new SiloState(true, how, vessel)).Distinct()];

    public static TheoryData<int> Indexes() => [.. Enumerable.Range(0, States.Length)];

    [Fact]
    public void TheStatesFollowTheJobsOrder()
    {
        Assert.Throws<ArgumentException>(() => new SiloState(false, SiloLock.Open, SiloVessel.Held));
        Assert.Throws<ArgumentException>(() => new SiloState(false, SiloLock.Shut, SiloVessel.Free));
        Assert.Throws<ArgumentException>(() => new SiloState(true, SiloLock.Shut, SiloVessel.Gone));
        // The vessel may be freed before the lock is opened.
        Assert.Equal(SiloVessel.Free, new SiloState(true, SiloLock.Shut, SiloVessel.Free).Vessel);
        Assert.Equal(9, States.Length);
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void ItFillsItsBoxExactlyInEveryState(int i)
    {
        var (min, max) = Rules(States[i]).Box;
        Assert.True(Vector3.Distance(new Vector3(-1.5f, 0, -1.5f), min) < 2e-6f, $"{min}");
        Assert.True(Vector3.Distance(new Vector3(1.5f, 6, 1.5f), max) < 2e-6f, $"{max}");
        Assert.Equal((3000, 3000, 6000), (SiloForm.WidthMm, SiloForm.DepthMm, SiloForm.HeightMm));
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryBodyIsSoundAndThereAreNotTooManyTriangles(int i)
    {
        ThingRules.None(Rules(States[i]).Unsound());
        Assert.InRange(Rules(States[i]).Triangles, 1, SiloForm.MostTriangles);
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void NothingFloatsAndNoFacesFight(int i)
    {
        ThingRules.None(Rules(States[i]).Floating().Concat(Rules(States[i]).Fighting()));
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void ItIsWornWhereItIs(int i) => ThingRules.None(Rules(States[i]).Misplaced(SiloForm.WearPlaces(States[i])));

    [Fact]
    public void TheHatchAndItsLockAreInReachOnBothWorkedSides()
    {
        foreach (var way in Worked)
        {
            foreach (var name in new[] { "hatch handle", "lock boss" })
            {
                var at = Middle(SiloState.Closed, name, way);
                Assert.InRange(at.Y, 0.9f, 1.75f);
                // An arm's length from one who stands within reach, half a metre from the box, and nothing is in the way.
                Assert.InRange(Vector3.Distance(at, 2 * way + 1.4f * Vector3.UnitY), 0, 0.95f);
                Assert.Contains(Seen(SiloState.Closed, 2.6f * way + Eye * Vector3.UnitY, at), new[] { name, "keyway" });
            }
        }

        Assert.True(2.6f < Reach);
    }

    [Fact]
    public void TheClosedCasingHidesTheLockAndTheClamps()
    {
        foreach (var way in Worked)
        {
            foreach (var name in new[] { "lock bar", "lock box", "clamps", "rails" })
            {
                var at = Middle(SiloState.CasingOpen, name, way);
                Assert.Contains(Seen(SiloState.Closed, 2.6f * way + Eye * Vector3.UnitY, at), Front);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void NothingInsideStandsOutThroughTheCasing(int i)
    {
        var parts = SiloForm.Build(States[i]).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        string[] inside = [.. Inside.Where(parts.ContainsKey)];
        ThingRules.None(
            from name in inside
            from around in Shell
            where MeshGeometry.Meet(parts[name], parts[around])
            select $"the {name} goes through the {around}");
    }

    [Fact]
    public void TheCutCasingBaresThem()
    {
        foreach (var way in Worked)
        {
            foreach (var name in new[] { "lock cover", "clamps" })
            {
                var at = Middle(SiloState.CasingOpen, name, way);
                Assert.Contains(Seen(SiloState.CasingOpen, 2.6f * way + Eye * Vector3.UnitY, at), new[] { name, "keyway" });
            }

            // The bar is across the opening, from side to side of it.
            var right = Vector3.Cross(Vector3.UnitY, way);
            foreach (var u in new[] { -0.4f, -0.2f, 0f, 0.1f })
            {
                Assert.Equal("lock bar", Seen(SiloState.CasingOpen, 2.6f * way + Eye * Vector3.UnitY, 1.224f * way + u * right + 1.29f * Vector3.UnitY));
            }
        }
    }

    [Fact]
    public void AnOpenedLockLeavesTheWayClear()
    {
        foreach (var state in new[] { SiloState.LockOpen, SiloState.LockBroken })
        {
            foreach (var way in Worked)
            {
                var right = Vector3.Cross(Vector3.UnitY, way);
                Assert.NotEqual("lock bar", Seen(state, 2.6f * way + Eye * Vector3.UnitY, 1.224f * way + 0.03f * right + 1.29f * Vector3.UnitY));
            }
        }

        // The one stands up; of the other there are two pieces on either side, neither of which is still across.
        Assert.Equal(2, Pieces(SiloState.LockOpen, "lock bar").Length);
        Assert.All(Pieces(SiloState.LockOpen, "lock bar"), p => Assert.True(p.Max.Y - p.Min.Y > 4 * (p.Max.Z - p.Min.Z)));
        Assert.Equal(4, Pieces(SiloState.LockBroken, "lock bar").Length);
        Assert.All(Pieces(SiloState.LockBroken, "lock bar"), p => Assert.True(p.Max.Z - p.Min.Z < 0.5f));
    }

    [Fact]
    public void TheFreedVesselIsTurnedOutAHandsBreadthAndClearOfAllThatHeldIt()
    {
        var (held, free) = (Middle(SiloState.LockOpen, "vessel"), Middle(SiloState.VesselFree, "vessel"));
        Assert.InRange(Vector3.Distance(held, free), 0.07f, 0.11f);
        Assert.Equal(held.Y, free.Y, 1e-5f);

        var parts = SiloForm.Build(SiloState.VesselFree).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        ThingRules.None(Held.Where(name => MeshGeometry.Meet(parts["vessel"], parts[name])).Select(name => $"the free vessel meets the {name}"));
        var before = SiloForm.Build(SiloState.LockOpen).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        Assert.True(Claws(before["clamps"]) < 0.95f && Claws(parts["clamps"]) > 0.99f, "the claws are over the flange, and then not");

        // How near the middle the clamps come.
        static float Claws(MeshGeometry.Solid clamps) =>
            clamps.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => p.X > 0).Min(p => new Vector2(p.X, 0).Length());
    }

    [Fact]
    public void TheLugsAreBareFromAboveOnlyWhenTheVesselIsFree()
    {
        var lugs = Pieces(SiloState.VesselFree, "lugs").Where(b => b.Max.Y > 5.6f).ToArray();
        Assert.Equal(2, lugs.Length);
        foreach (var lug in lugs)
        {
            // A hook comes from above on a chain, over all of the lug's width.
            for (var i = 0; i <= 20; i++)
            {
                var from = Vector3.Lerp(lug.Min, lug.Max, i / 20f) with { Y = 8 };
                Assert.True(Rules(SiloState.VesselFree).Look(from, -Vector3.UnitY).Distance > 2.2f);
            }
        }

        // Under the grille there is no such way: a bar is over every 30 centimetres, and a lug is wider with its hook.
        Assert.Contains("grille", SiloForm.Build(SiloState.Closed).Select(p => p.Name));
        for (var z = -0.7f; z < 0.7f; z += 0.29f)
        {
            Assert.Contains(Enumerable.Range(0, 30), i => Rules(SiloState.Closed).Look(new Vector3(0.12f, 8, z + 0.01f * i), -Vector3.UnitY).Name == "grille");
        }
    }

    [Fact]
    public void TheEmptyCradleIsSeenThrough()
    {
        // In through the one opening and out through the other.
        var from = new Vector3(3, 1.9f, -0.1f);
        Assert.True(Rules(SiloState.VesselGone).Look(from, -Vector3.UnitX).Distance > 90);
        Assert.InRange(Rules(SiloState.LockOpen).Look(from, -Vector3.UnitX).Distance, 1.5f, 2.2f);
        Assert.DoesNotContain(SiloForm.Build(SiloState.VesselGone), p => p.Name is "vessel" or "lugs" or "gate" or "vessel seams" or "skirt");
    }

    /// <summary>
    /// From ten metres and a standing man's height, each state in the job's order shows another picture than the one before: at least 1200 square
    /// centimetres of it are of something else, which is a bar as thick as a leg and as long as an arm.
    /// </summary>
    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(-1f, 0f)]
    [InlineData(0.8f, 0.6f)]
    [InlineData(-0.8f, -0.6f)]
    public void EachStateIsToldFromTheOneBeforeAtTenMetres(float x, float z)
    {
        var eye = 10 * new Vector3(x, 0, z) + Eye * Vector3.UnitY;
        var right = new Vector3(z, 0, -x);
        const float step = 0.06f;
        string[] Picture(SiloState state)
        {
            var treatment = SiloForm.Build(state).ToDictionary(p => p.Name, p => p.Treatment.ToString());
            treatment[""] = "";
            var picture = new List<string>();
            for (var up = 0.03f; up < 6; up += step)
            {
                for (var u = -1.95f; u < 2; u += step)
                {
                    picture.Add(treatment[Rules(state).Look(eye, Vector3.Normalize(u * right + up * Vector3.UnitY - eye)).Name]);
                }
            }

            return [.. picture];
        }

        var pictures = SiloState.Named.Select(n => (n.Name, Seen: Picture(n.State))).ToArray();
        // A broken lock and an opened one are the same step in the job, and are told apart only from near.
        foreach (var (before, after) in new[] { ("closed", "casing-open"), ("casing-open", "lock-open"), ("casing-open", "lock-broken"), ("lock-open", "vessel-free"), ("lock-broken", "vessel-free"), ("vessel-free", "vessel-gone") })
        {
            var differs = pictures.Single(p => p.Name == before).Seen.Zip(pictures.Single(p => p.Name == after).Seen).Count(p => p.First != p.Second) * step * step;
            Assert.True(differs > 0.12f, $"{before} and {after} differ in {differs * 10000:F0} square centimetres only");
        }
    }

    [Fact]
    public void ALadderReachesFromTheGroundToTheGrille()
    {
        var rungs = Pieces(SiloState.Closed, "rungs").OrderBy(b => b.Min.Y).ToArray();
        Assert.InRange(rungs[0].Min.Y, 0.2f, 0.5f);
        Assert.InRange(rungs[^1].Max.Y, 5.2f, 6f);
        Assert.All(rungs.Zip(rungs.Skip(1)), p => Assert.InRange(p.Second.Min.Y - p.First.Min.Y, 0.25f, 0.31f));
        // Room for a foot on each.
        Assert.All(rungs, r => Assert.InRange(Rules(SiloState.Closed).Look(new Vector3(0.05f, r.Max.Y + 0.05f, 1.45f), -Vector3.UnitZ).Distance, 0.15f, 99));
    }

    [Fact]
    public void TheSameStateGivesTheSameSilo() => Assert.Equal(
        SiloForm.Build(SiloState.LockBroken).Select(p => MeshAssert.Hash(p.Mesh)), SiloForm.Build(SiloState.LockBroken).Select(p => MeshAssert.Hash(p.Mesh)));

    [Fact]
    public void TheJobMovesOnlyWhatItIsDoneOn()
    {
        var closed = SiloForm.Build(SiloState.Closed).ToDictionary(p => p.Name, p => MeshAssert.Hash(p.Mesh));
        foreach (var state in States)
        {
            var parts = SiloForm.Build(state).ToDictionary(p => p.Name, p => MeshAssert.Hash(p.Mesh));
            Assert.All(Untouched, name => Assert.Equal(closed[name], parts[name]));
        }
    }

    [Fact]
    public void WearHasACauseWhereTheStoryIs()
    {
        var places = SiloForm.WearPlaces(SiloState.Closed);
        Assert.Equal(18, places.Count(p => p.Name == "rungs" && p.Cause == WearCause.Hands));
        Assert.Contains(places, p => p.Name == "hatch" && p.Cause == WearCause.Edges);
        Assert.Equal(4, places.Count(p => p.Name == "feet" && p.Cause == WearCause.Dirt));
        // Streaks run down.
        Assert.All(places.Where(p => p.Name == "casing" && p.Radius < 0.05f), p => Assert.True(p.From.Y - p.To.Y > 0.2f));
        // A scratch and a hand are as big on a silo as on a crate.
        Assert.All(places.Where(p => p.Cause is WearCause.Hands or WearCause.MovingParts), p => Assert.InRange(p.Radius, 0.01f, 0.1f));
        Assert.DoesNotContain(places, p => p.Cause == WearCause.PowderGas);
        // What is behind the casing is worn, but there is nothing to wear until it is bare.
        Assert.DoesNotContain(places, p => p.Name == "lock bar");
        Assert.Contains(SiloForm.WearPlaces(SiloState.CasingOpen), p => p.Name == "lock bar");
    }

    [Fact]
    public void EveryEdgeCanBeWorn() => Assert.All(SiloForm.Build(SiloState.LockBroken), p =>
        Assert.InRange(WearSeams.Of(p.Mesh).Widest, 0, WearSeams.MostApart));

    [Fact]
    public void ANullIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => SiloForm.Build(null!));
        Assert.Throws<ArgumentNullException>(() => SiloForm.WearPlaces(null!));
    }

    private static ThingRules Rules(SiloState state)
    {
        lock (Built)
        {
            return Built.TryGetValue(state, out var rules) ? rules : Built[state] = new ThingRules(SiloForm.Build(state));
        }
    }

    private static (Vector3 Min, Vector3 Max)[] Pieces(SiloState state, string name) =>
        [.. MeshGeometry.Pieces(SiloForm.Build(state).Single(p => p.Name == name).Mesh).Select(m => new MeshGeometry.Solid(m).Box)];

    /// <summary>The middle of a body, or of the biggest of its pieces on one side.</summary>
    private static Vector3 Middle(SiloState state, string name, Vector3 side = default)
    {
        var box = Pieces(state, name).Where(b => side == default || Vector3.Dot(b.Min + b.Max, side) > 0).MaxBy(b => (b.Max - b.Min).Length());
        return (box.Min + box.Max) / 2;
    }

    /// <summary>What an eye sees that looks at a point.</summary>
    private static string Seen(SiloState state, Vector3 eye, Vector3 at) => Rules(state).Look(eye, Vector3.Normalize(at - eye)).Name;
}

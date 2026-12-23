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
    private static readonly string[] Front = ["front plates", "hatch", "hatch handle", "lock boss", "boss keyway"];
    private static readonly string[] Held = ["clamps", "casing", "shoulder", "casing ribs", "frame", "grille", "ladder", "feed pipe", "rail brackets", "lock bar", "yokes", "yoke claws", "yoke rods", "flap stops", "roof plates"];
    private static readonly string[] Shell = ["casing", "shoulder", "front plates"];
    private static readonly string[] Inside = ["rails", "clamps", "lock box", "lock hub", "lock cover", "lock works", "lock tumblers", "lock bar", "bar ends", "vessel", "hopper", "ore", "gauge frames"];
    private static readonly string[] Near = ["cut edge", "torn edge", "lock keepers"];
    private static readonly string[] WithThem = ["cut plates", "cut hinges", "hatch", "hatch hinges", "hatch handle", "bar ends", "lock boss", "boss keyway"];
    private static readonly string[] Bare = ["lock keepers", "lock box", "lock hub", "lock cover", "lock bar", "bar ends", "lock tumblers"];
    private static readonly string[] Untouched = ["feet", "frame", "casing", "shoulder", "casing ribs", "casing bolts", "ladder", "rungs", "feed pipe", "hose cap", "rod guides", "drifted sand", "casing's inside"];

    private static readonly Dictionary<SiloState, ThingRules> Built = [];

    /// <summary>Every state that the job can be in, those with names first.</summary>
    internal static SiloState[] States =>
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
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloState(true, (SiloLock)7, SiloVessel.Held));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SiloState(true, SiloLock.Open, (SiloVessel)9));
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
                Assert.Contains(Seen(SiloState.Closed, 2.6f * way + Eye * Vector3.UnitY, at), new[] { name, "boss keyway" });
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
            foreach (var u in new[] { -0.4f, -0.2f, 0f, 0.05f })
            {
                Assert.Equal("lock bar", Seen(SiloState.CasingOpen, 2.6f * way + Eye * Vector3.UnitY, 1.224f * way + u * right + 1.315f * Vector3.UnitY));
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
                Assert.NotEqual("lock bar", Seen(state, 2.6f * way + Eye * Vector3.UnitY, 1.224f * way + 0.03f * right + 1.315f * Vector3.UnitY));
            }
        }

        // The one stands up in front of the casing, drawn out of its keeper; of the other a stub is left, and the rest has fallen out.
        Assert.Equal(2, Pieces(SiloState.LockOpen, "lock bar").Length);
        Assert.All(Pieces(SiloState.LockOpen, "lock bar"), p => Assert.True(p.Max.Y > 1.9f && MathF.Min(MathF.Abs(p.Min.X), MathF.Abs(p.Max.X)) > 1.27f));
        Assert.Equal(4, Pieces(SiloState.LockBroken, "lock bar").Length);
        Assert.Equal(2, Pieces(SiloState.LockBroken, "lock bar").Count(p => p.Min.Y < 0.92f));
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
        var from = new Vector3(3, 1.95f, -0.1f);
        Assert.True(Rules(SiloState.VesselGone).Look(from, -Vector3.UnitX).Distance > 90);
        Assert.InRange(Rules(SiloState.LockOpen).Look(from, -Vector3.UnitX).Distance, 1.5f, 2.2f);
        Assert.DoesNotContain(SiloForm.Build(SiloState.VesselGone), p => p.Name is "vessel" or "lugs" or "gate" or "vessel seams" or "skirt");
    }

    /// <summary>
    /// From ten metres and a standing man's height, no two of all the states show the same picture to one who is on a side that is worked on, up to 60 degrees to
    /// the left or the right of straight ahead: at least half a square metre of it is of something else, a tenth of all that is seen of the silo. It is the yoke that does it, which
    /// stands across the vessel, lies on the casing or hangs askew.
    /// </summary>
    [Theory]
    [InlineData(-60)]
    [InlineData(-45)]
    [InlineData(-30)]
    [InlineData(-15)]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(60)]
    public void NoTwoStatesLookAlikeAtTenMetresFromAWorkedSide(int degrees) => Assert.All(Worked, way => ThingRules.None(
        Alike(way.X * new Vector2(MathF.Cos(degrees * MathF.PI / 180), MathF.Sin(degrees * MathF.PI / 180)), 0.5f)));

    /// <summary>
    /// From the north and the south, which are the hatches' own blind sides, one sees less of it, but still which state it is: the yokes stand out on either side.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void NorDoTheyFromTheOtherSides(int z) => ThingRules.None(Alike(new Vector2(0, z), 0.12f));

    private static string Pair(SiloState one, SiloState other) => $"{one} and {other}";

    /// <summary>The pairs of states whose pictures differ in less than so many square metres, seen from ten metres that way.</summary>
    private static IEnumerable<string> Alike(Vector2 from, float least)
    {
        const float step = 0.02f;
        var eye = 10 * new Vector3(from.X, 0, from.Y) + Eye * Vector3.UnitY;
        var pictures = States.Select(s =>
        {
            var treatments = SiloForm.Build(s).ToDictionary(p => p.Name, p => p.Treatment.ToString());
            treatments[""] = "";
            return (State: s, Seen: Rules(s).Picture(eye, 2.2f, 6.6f, step).Select(n => treatments[n]).ToArray());
        }).ToArray();
        for (var a = 0; a < pictures.Length; a++)
        {
            for (var b = a + 1; b < pictures.Length; b++)
            {
                if (pictures[a].Seen.Zip(pictures[b].Seen).Count(p => p.First != p.Second) * step * step < least)
                {
                    yield return Pair(pictures[a].State, pictures[b].State);
                }
            }
        }
    }

    /// <summary>What the job has left loose lies as such things lie: the bigger of the two pieces that were cut out, and a broken lock's bar.</summary>
    [Theory]
    [MemberData(nameof(Indexes))]
    public void WhatIsLooseRestsInTwoPlacesAndGoesThroughNothing(int i) => ThingRules.None(Rules(States[i]).Unsupported((name, box) =>
        (name == "cut plates' edges" && box.Min.Y < 0.5f) || (name == "lock bar" && box.Min.Y < 1.1f), WithThem));

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheLockIsClearOfTheCutEdgeAndTheBarOfItsKeeper(int i)
    {
        // The bar that has fallen out rests on the cut edge: that is asked of what lies loose.
        var pieces = SiloForm.Build(States[i]).SelectMany(p => MeshGeometry.Pieces(p.Mesh).Select(m => (p.Name, Solid: new MeshGeometry.Solid(m))))
            .Where(p => p.Name is not ("lock bar" or "bar ends") || p.Solid.Box.Min.Y > 1.15f).ToArray();
        ThingRules.None(
            from one in pieces where Bare.Contains(one.Name)
            from other in pieces where Near.Contains(other.Name) && one.Name != other.Name && MeshGeometry.Meet(one.Solid, other.Solid)
            select $"the {one.Name} goes through the {other.Name}");
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheClampsAreClearOfTheLocksPosts(int i)
    {
        var parts = SiloForm.Build(States[i]).ToDictionary(p => p.Name, p => new MeshGeometry.Solid(p.Mesh));
        Assert.Equal(States[i].IsCut, parts.ContainsKey("clamps"));
        Assert.False(States[i].IsCut && MeshGeometry.Meet(parts["clamps"], parts["lock posts"]));
    }

    /// <summary>What has been cut out carries all that was on the front: the hatch on the one piece, the outer lock on the other, with its bolt still out.</summary>
    [Theory]
    [MemberData(nameof(Indexes))]
    public void TheOuterLockIsOnTheFrontOrOnThePieceThatWasCutOutOfIt(int i)
    {
        var parts = SiloForm.Build(States[i]).ToDictionary(p => p.Name, p => p.Mesh);
        var plates = MeshGeometry.Pieces(parts[States[i].IsCut ? "cut plates" : "front plates"]).Select(m => new MeshGeometry.Solid(m)).ToArray();
        var bosses = MeshGeometry.Pieces(parts["lock boss"]).Select(m => new MeshGeometry.Solid(m)).ToArray();
        // On a piece that is out one sees the lock's inner half too.
        Assert.Equal(States[i].IsCut ? 6 : 4, bosses.Length);
        Assert.Equal(2, bosses.Count(b => b.Box.Max.Y - b.Box.Min.Y > 0.21f && plates.Any(p => MeshGeometry.Meet(b, p))));
        Assert.Equal(2, MeshGeometry.Pieces(parts["boss keyway"]).Length);
    }

    /// <summary>The pipe ends in its half of a coupling, and the vessel has the other half: they part when it is moved.</summary>
    [Theory]
    [MemberData(nameof(Indexes))]
    public void ThePipeEndsInACoupling(int i)
    {
        var end = Pieces(States[i], "feed pipe").Where(b => b.Min.Y > 4 && b.Max.Y < 4.5f && b.Max.X - b.Min.X > 0.3f).MaxBy(b => b.Max.Z);
        Assert.InRange(end.Max.X - end.Min.X, 0.32f, 0.35f);
        var parts = SiloForm.Build(States[i]).ToDictionary(p => p.Name, p => p.Mesh);
        Assert.Equal(States[i].Vessel != SiloVessel.Gone, parts.TryGetValue("coupling", out var other));
        if (other is not null && States[i].Vessel == SiloVessel.Held)
        {
            Assert.InRange(new MeshGeometry.Solid(other).Box.Min.Z - end.Max.Z, 0.0001f, 0.02f);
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

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryEdgeCanBeWorn(int i) => Assert.All(SiloForm.Build(States[i]).Where(p => p.Treatment is not (ThingTreatment.Sand or ThingTreatment.TornSteel)), p =>
        Assert.InRange(WearSeams.Of(p.Mesh).Widest, 0, WearSeams.MostApart));

    /// <summary>A body may be bent and torn, but not go through itself: then what the client works out of its inside fails, and nothing is shown.</summary>
    [Fact]
    public void NoBodyGoesThroughItself()
    {
        // Most bodies are the same in all states, and are asked once.
        foreach (var part in States.SelectMany(SiloForm.Build).DistinctBy(p => MeshAssert.Hash(p.Mesh)))
        {
            foreach (var piece in MeshGeometry.Pieces(part.Mesh))
            {
                // By itself, or the cells would be for all of the body.
                var alone = new Mesh([.. piece.Indices.SelectMany(n => piece.Positions.AsSpan(3 * n, 3).ToArray())], [.. piece.Indices.SelectMany(n => piece.Normals.AsSpan(3 * n, 3).ToArray())], [.. Enumerable.Range(0, piece.Indices.Length)]);
                var (min, max) = new MeshGeometry.Solid(alone).Box;
                var cell = MathF.Max(0.002f, Vector3.Distance(min, max) / 130);
                var fails = Record.Exception(() => CavityVolume.Of([alone], cell, 1.01f * cell));
                Assert.True(fails is null, $"{part.Name}: {fails?.Message}");
            }
        }
    }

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

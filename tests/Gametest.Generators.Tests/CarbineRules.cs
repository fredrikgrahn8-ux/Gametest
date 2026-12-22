using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>
/// The rules of the carbine's form, asked of any choice of parts for one recipe. They know of no part by name.
/// </summary>
/// <remarks>
/// What has been worked out for one choice is kept for the next: a part is judged by itself once, and two bodies are held
/// against each other once, however many choices they are in. So the time grows with the parts and hardly with the choices.
/// </remarks>
internal sealed class CarbineRules
{
    public const int MostTriangles = 4500;

    private const float Millimetre = 0.001f;

    // From this body the others are reached. It is in every carbine.
    private const string First = "upper receiver";

    private readonly CarbineRecipe recipe;
    private readonly CarbineLayout layout;
    private readonly List<Piece> pieces = [];
    private readonly Dictionary<string, Body> bodies = [];
    private readonly Dictionary<(int, int), Pair> pairs = [];
    private readonly Dictionary<CarbinePart, string[]> judged = [];

    public CarbineRules(CarbineRecipe recipe)
    {
        this.recipe = recipe;
        layout = new CarbineLayout(recipe);
    }

    /// <summary>What is wrong with the carbine of these parts: nothing, if it is as it should be.</summary>
    public string[] Faults(CarbineParts parts)
    {
        var common = CarbineTarget.Common(layout, parts).Select(Known).ToArray();
        var own = parts.All.SelectMany(p => p.Build(layout)).Select(Known).ToArray();
        Body[] all = [.. common, .. own];
        return
        [
            .. parts.All.SelectMany(Judged),
            .. common.SelectMany(b => b.Faults),
            .. Whole(all),
            .. Measures(all, common.Single(b => b.Name == "spine")),
            .. Joined([.. all.SelectMany(b => b.Pieces)]),
        ];
    }

    /// <summary>The same as one text, with the recipe and the parts; empty when there is nothing wrong.</summary>
    public string Report(CarbineParts parts)
    {
        var faults = Faults(parts);
        return faults.Length == 0 ? "" : $"{parts}: {string.Join("; ", faults.Distinct())}: {recipe}";
    }

    private static IEnumerable<string> Whole(Body[] all)
    {
        foreach (var name in all.CountBy(b => b.Name).Where(n => n.Value > 1))
        {
            yield return $"{name.Value} bodies are called {name.Key}";
        }

        var triangles = all.Sum(b => b.Solid.Triangles.Length);
        if (triangles > MostTriangles)
        {
            yield return $"{triangles} triangles";
        }
    }

    private IEnumerable<string> Measures(Body[] all, Body spine)
    {
        var measures = CarbineMeasures.Of(recipe);
        var (min, max) = (all.Min(b => b.Solid.Box.Min.X), all.Max(b => b.Solid.Box.Max.X));
        if (MathF.Abs(max - min - measures.OverallLengthMm * Millimetre) > 2e-6f)
        {
            yield return $"it is {(max - min) * 1000} mm long and not {measures.OverallLengthMm}";
        }

        if (MathF.Abs(spine.Solid.Box.Max.Y - recipe.ReceiverHeightMm / 2f * Millimetre) > 1e-6f)
        {
            yield return "the spine's top is not the receiver's";
        }
    }

    /// <summary>
    /// Every closed piece can be reached from the first through pieces whose surfaces really cross or that lie inside
    /// each other; and no two show a face in the same plane at the same place where it can be seen from outside.
    /// </summary>
    private IEnumerable<string> Joined(int[] all)
    {
        var reached = new HashSet<int> { all.First(k => pieces[k].Name == First) };
        var next = new Queue<int>(reached);
        while (next.TryDequeue(out var a))
        {
            foreach (var b in all.Where(b => !reached.Contains(b) && Between(a, b).Meet))
            {
                reached.Add(b);
                next.Enqueue(b);
            }
        }

        foreach (var floating in all.Where(k => !reached.Contains(k)))
        {
            yield return $"{pieces[floating].Name} floats";
        }

        MeshGeometry.Solid[]? solids = null;
        for (var a = 0; a < all.Length; a++)
        {
            for (var b = a + 1; b < all.Length; b++)
            {
                var fights = Between(all[a], all[b]).Fights;
                if (fights.Length > 0
                    && fights.Any(f => MeshGeometry.Seen(f.Point, f.Normal, solids ??= [.. all.Select(k => pieces[k].Solid)])))
                {
                    yield return $"{pieces[all[a]].Name} and {pieces[all[b]].Name} have faces in one plane";
                }
            }
        }
    }

    private Pair Between(int a, int b)
    {
        var key = (Math.Min(a, b), Math.Max(a, b));
        if (!pairs.TryGetValue(key, out var pair))
        {
            var (one, other) = (pieces[key.Item1].Solid, pieces[key.Item2].Solid);
            pairs[key] = pair = new Pair(MeshGeometry.Meet(one, other), [.. MeshGeometry.Fights(one, other)]);
        }

        return pair;
    }

    /// <summary>What is wrong with a part whatever it is put together with: with its joint, its surfaces and its wear.</summary>
    private string[] Judged(CarbinePart part)
    {
        if (!judged.TryGetValue(part, out var faults))
        {
            faults = [.. Judge(part).Select(f => $"{part.Name}: {f}")];
            judged[part] = faults;
        }

        return faults;
    }

    private IEnumerable<string> Judge(CarbinePart part)
    {
        var joint = CarbineJoint.Of(part.Slot, layout);
        var own = part.Build(layout).Select(Known).ToArray();
        var around = CarbineTarget.Common(layout, CarbineLibrary.Standard.With(part)).Select(Known).ToArray();
        // Those that a part may lengthen, and which it then answers for.
        var common = around.Where(b => b.Name is "spine" or "barrel").ToArray();
        var socket = new MeshGeometry.Solid(CarbinePlainParts.Box(joint.Socket));
        if (!part.Spine(layout).Any() && !own.Any(b => MeshGeometry.Meet(b.Solid, socket)))
        {
            yield return "does not reach its joint";
        }

        foreach (var body in own)
        {
            foreach (var fault in body.Faults)
            {
                yield return fault;
            }

            if (!Within(body.Solid.Box, joint.Room))
            {
                yield return $"{body.Name} is outside the slot's room";
            }
        }

        if (part.Spine(layout).Any(s => s.X * Millimetre is var x && (x < joint.Room.Back * Millimetre || x > joint.Room.Front * Millimetre)))
        {
            yield return "leads the spine out of the slot's room";
        }

        foreach (var space in CarbineJoint.KeptFree(layout))
        {
            var room = new MeshGeometry.Solid(CarbinePlainParts.Box(space.Box));
            Body[] near = [.. own.Concat(common).Where(b => MeshGeometry.Meet(b.Solid, room))];
            foreach (var body in space.IsLookedThrough ? InTheView(near, space.Box) : near)
            {
                yield return $"{body.Name} is in the way of {space.Name}";
            }
        }

        if (!Honours(part.Slot, joint.Frozen, [.. own.Select(b => b.Solid)]))
        {
            yield return $"does not honour the frozen point {joint.Frozen.Name}";
        }

        var wears = part.Wears(layout).ToArray();
        if (wears.Length == 0)
        {
            yield return "wears nowhere";
        }

        foreach (var place in wears)
        {
            if (WearFault(place, [.. own.Concat(common).Select(b => b.Solid)], common.Single(b => b.Name == "barrel").Solid) is { } fault)
            {
                yield return $"the place {place.Name} {fault}";
            }
        }

        if (part.Slot == CarbineSlot.Handguard)
        {
            foreach (var fault in Covered(own, around))
            {
                yield return fault;
            }
        }

        // A handguard is held and a stock has a cheek on it.
        var hand = new Vector3((float)joint.Frozen.X, (float)joint.Frozen.Y, 0) * Millimetre;
        var hands = wears.Where(w => w.Cause == WearCause.Hands).ToArray();
        if ((part.Slot == CarbineSlot.Handguard && !hands.Any(w => w.Strength > 0.99f && w.Distance(hand) < 6.1f * Millimetre))
            || (part.Slot == CarbineSlot.Stock && hands.Length == 0))
        {
            yield return "is not worn where it is held";
        }
    }

    /// <summary>
    /// The barrel is seen from neither above nor below, from the receiver to the handguard's front end, and is bare for a
    /// stretch ahead of that, with the recipe's radius.
    /// </summary>
    private IEnumerable<string> Covered(Body[] handguard, Body[] common)
    {
        var barrel = common.Single(b => b.Name == "barrel").Solid;
        MeshGeometry.Solid[] others = [.. handguard.Concat(common).Select(b => b.Solid).Where(b => b != barrel)];
        var front = handguard.Max(b => b.Solid.Box.Max.X);
        foreach (var up in new[] { 1f, -1f })
        {
            for (var x = (recipe.ReceiverMm + 0.7f) * Millimetre; x < front - Millimetre; x += 5 * Millimetre)
            {
                var from = new Vector3(x, up, 0.0003f);
                float Nearest(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, from, -up * Vector3.UnitY).DefaultIfEmpty(9).Min();
                if (others.Min(Nearest) > Nearest(barrel) - Millimetre)
                {
                    yield return $"the barrel shows from {(up > 0 ? "above" : "below")}";
                    break;
                }
            }
        }

        // All its points but the one in the middle of its end.
        var bare = barrel.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => p.X > front)
            .Select(p => MathF.Sqrt(p.Y * p.Y + p.Z * p.Z)).Where(radius => radius > 1e-6f).ToArray();
        if (bare.Length == 0 || bare.Any(radius => MathF.Abs(radius - recipe.BarrelDiameterTenthMm / 20000f) > 1e-6f))
        {
            yield return "the barrel is not bare and round ahead of the handguard";
        }
    }

    /// <summary>
    /// What is met first by looking along a space, from either end, and is not glass. What is inside the glass, or between
    /// two lenses that are one body, is not seen.
    /// </summary>
    private static IEnumerable<Body> InTheView(Body[] near, CarbineBox box)
    {
        for (var i = 0; near.Length > 0 && i < 25; i++)
        {
            var y = (float)(box.Low + (box.High - box.Low) * (i / 5 + 0.13) / 4.3);
            var z = (float)(box.Left + (box.Right - box.Left) * (i % 5 + 0.17) / 4.3);
            foreach (var (from, way) in new[] { (box.Back - 1, Vector3.UnitX), (box.Front + 1, -Vector3.UnitX) })
            {
                float Way(Body body) => MeshGeometry.Crossings(body.Solid, new Vector3((float)from, y, z) * Millimetre, way).DefaultIfEmpty(9).Min();
                if (near.MinBy(Way) is { } first && Way(first) < 9 && first.Surface != TargetSurface.Glass)
                {
                    yield return first;
                }
            }
        }
    }

    private static bool Within((Vector3 Min, Vector3 Max) box, CarbineBox room)
    {
        const float slack = 1e-6f;
        return box.Min.X > room.Back * Millimetre - slack && box.Max.X < room.Front * Millimetre + slack
            && box.Min.Y > room.Low * Millimetre - slack && box.Max.Y < room.High * Millimetre + slack
            && box.Min.Z > room.Left * Millimetre - slack && box.Max.Z < room.Right * Millimetre + slack;
    }

    /// <summary>Whether the part is where its frozen point says, along the way that <see cref="CarbineJoint"/> tells for the slot.</summary>
    private static bool Honours(CarbineSlot slot, CarbinePoint frozen, MeshGeometry.Solid[] own)
    {
        var (x, y, within) = ((float)frozen.X * Millimetre, (float)frozen.Y * Millimetre, (float)frozen.Within * Millimetre);
        var (min, max) = (own.Select(s => s.Box.Min).Aggregate(Vector3.Min), own.Select(s => s.Box.Max).Aggregate(Vector3.Max));
        float Way(Vector3 from, Vector3 way) => own.Min(s => MeshGeometry.Crossings(s, from, way).DefaultIfEmpty(9).Min());
        return slot switch
        {
            CarbineSlot.Stock => MathF.Abs(min.X - x) < within && MathF.Abs(Way(new Vector3(x - 1, y + 0.0003f, 0.0002f), Vector3.UnitX) - 1) < within,
            CarbineSlot.Handguard => MathF.Abs(Way(new Vector3(x, y - 1, 0.0002f), Vector3.UnitY) - 1) < within,
            CarbineSlot.Sight => min.X < x + within && max.X > x - within && min.Y < y + within && max.Y > y - within,
            CarbineSlot.Muzzle => MathF.Abs(max.X - x) < within,
            _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "No rule says how the slot's frozen point is honoured."),
        };
    }

    /// <summary>
    /// Where a place is nearest what it is on there must be at least 0.6 left of its strength; and no hand reaches the
    /// barrel, which is hot and inside the handguard.
    /// </summary>
    private static string? WearFault(WearPlace place, MeshGeometry.Solid[] on, MeshGeometry.Solid barrel)
    {
        if (!(place.Radius is >= 0.003f and <= 0.09f && place.Strength is >= 0.1f and <= 1f
            && MathF.Abs(place.Along.Length() - (place.Cause == WearCause.MovingParts ? 1 : 0)) < 1e-6f))
        {
            return "has a radius, a strength or a way that is not as it should be";
        }

        if (place.Cause == WearCause.Hands && MeshGeometry.Nearest(place, barrel) < place.Radius)
        {
            return "reaches the barrel";
        }

        var near = Math.Min(on.Min(s => MeshGeometry.Nearest(place, s)) / place.Radius, 1);
        return (1 - near * near) * (1 - near * near) >= 0.6f ? null : "is not on the part";
    }

    private Body Known(TargetPart part)
    {
        // By the form itself: what is common to two choices is built twice and is the same.
        var key = $"{part.Name} {part.Surface} {MeshAssert.Hash(part.Mesh)}";
        if (!bodies.TryGetValue(key, out var body))
        {
            var first = pieces.Count;
            var closed = MeshGeometry.Pieces(part.Mesh);
            pieces.AddRange(closed.Select(m => new Piece(part.Name, new MeshGeometry.Solid(m))));
            bodies[key] = body = new Body(
                part.Name, part.Surface, new MeshGeometry.Solid(part.Mesh), [.. Enumerable.Range(first, closed.Length)], [.. Unsound(part, closed)]);
        }

        return body;
    }

    private static IEnumerable<string> Unsound(TargetPart part, Mesh[] closed)
    {
        if (!ShapeChecks.IsClosed(part.Mesh))
        {
            yield return $"{part.Name} is not closed";
        }

        if (closed.Any(m => !(ShapeChecks.SignedVolume(m) > 0)))
        {
            yield return $"{part.Name} has no volume";
        }

        if (MeshAssert.ZeroAreaTriangles(part.Mesh) > 0)
        {
            yield return $"{part.Name} has triangles without area";
        }

        if (MeshAssert.Normals(part.Mesh).Any(n => !(MathF.Abs(n.Length() - 1) < 1e-4f)))
        {
            yield return $"{part.Name} has normals that are not of length one";
        }
    }

    private sealed record Body(string Name, TargetSurface Surface, MeshGeometry.Solid Solid, int[] Pieces, string[] Faults);

    private sealed record Piece(string Name, MeshGeometry.Solid Solid);

    private sealed record Pair(bool Meet, (Vector3 Point, Vector3 Normal)[] Fights);
}

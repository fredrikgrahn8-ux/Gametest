using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>
/// The rules of a weapon's form, asked of any choice of parts on one frame in one size. They know of no part and of no frame by name.
/// </summary>
/// <remarks>
/// What has been worked out for one choice is kept for the next: a part is judged by itself once for each size, and two
/// bodies are held against each other once. So a further choice of parts that are known costs little, some milliseconds, and
/// a further part costs what it takes to judge it and to hold it against what it is put with. But the choices are too
/// many to ask them all, twenty parts in each of six slots are 64 million: <see cref="CarbineMixes"/> says which are asked. They are asked of choices that can be
/// (<see cref="CarbineFit"/>), and find for themselves, by another way of reckoning, what a feed or a grip has in its way.
/// </remarks>
internal sealed class CarbineRules
{
    private const float Millimetre = 0.001f;

    // From this body the others are reached. It is in every weapon.
    private const string First = "spine";

    private readonly WeaponFrame frame;
    private readonly WeaponSize size;
    private readonly CarbineLayout layout;
    private readonly CarbineParts first;
    private readonly List<Piece> pieces = [];
    private readonly Dictionary<string, Body> bodies = [];
    private readonly Dictionary<(int, int), Pair> pairs = [];
    private readonly Dictionary<string, Body[]> commons = [];
    private readonly Dictionary<CarbinePart, Body[]> owns = [];
    private readonly Dictionary<CarbinePart, string[]> judged = [];
    private readonly Dictionary<CarbinePart, (Body Body, MeshGeometry.Solid[] Places)[]> ways = [];
    private readonly Dictionary<(CarbinePart Feed, Body Other), string> passed = [];
    private readonly Dictionary<(CarbinePart? Stock, CarbinePart Feed, CarbinePart Grip), string[]> held = [];
    private readonly MeshGeometry.Solid[] still;

    /// <summary>The rules for the carbine of a recipe.</summary>
    public CarbineRules(CarbineRecipe recipe)
        : this(CarbineTarget.Frame, WeaponSize.Of(recipe))
    {
    }

    public CarbineRules(WeaponFrame frame, WeaponSize size)
    {
        (this.frame, this.size) = (frame, size);
        layout = frame.Layout(size);
        // The standard's parts, on whatever has all the slots.
        first = CarbineParts.FirstOf(frame);
        // What the frame has whatever the parts are.
        still = [.. CarbineMixes.In(frame, CarbineSlot.Feed).Select(feed => (IEnumerable<Body>)Common(first.With(feed))).Aggregate((all, some) => all.Intersect(some))
            .Where(b => b.Name is not ("spine" or "barrel" or "rail")).Select(b => b.Solid)];
    }

    /// <summary>What is wrong with the carbine of these parts: nothing, if it is as it should be.</summary>
    public string[] Faults(CarbineParts parts)
    {
        var common = Common(parts);
        var own = parts.All.SelectMany(Own).ToArray();
        Body[] all = [.. common, .. own];
        return
        [
            .. parts.All.SelectMany(Judged),
            .. common.SelectMany(b => b.Faults),
            .. Whole(all),
            .. Measures(all, common),
            .. TakenOut(parts, common),
            .. Held(parts),
            .. Joined([.. all.SelectMany(b => b.Pieces)]),
        ];
    }

    /// <summary>The same as one text, with the size and the parts; empty when there is nothing wrong.</summary>
    public string Report(CarbineParts parts)
    {
        var faults = Faults(parts);
        return faults.Length == 0 ? "" : $"{frame.Name} of {parts}: {string.Join("; ", faults.Distinct())}: {size}";
    }

    private Body[] Own(CarbinePart part)
    {
        if (!owns.TryGetValue(part, out var own))
        {
            owns[part] = own = [.. part.Build(layout).Select(Known)];
        }

        return own;
    }

    /// <summary>The common bodies, built once for each way that parts can change them: see <see cref="WeaponFrame.Build"/>.</summary>
    private Body[] Common(CarbineParts parts)
    {
        var key = string.Join(' ', parts.All.SelectMany(p => p.Spine(layout)))
            + $" {parts[CarbineSlot.Sight].BareRail:R} {parts[CarbineSlot.Sight].LowLine:R} {parts[CarbineSlot.Muzzle].BarrelBehindMuzzle:R} {parts.Feeding.Well} {parts.Feeding.HasPort}";
        if (!commons.TryGetValue(key, out var common))
        {
            commons[key] = common = [.. frame.Build(layout, parts, CarbineLibrary.AllFinishes[0]).Select(Known)];
        }

        return common;
    }

    /// <summary>
    /// What is wrong with the frame itself, with the standard's parts and as it gives way for each sort of feed: with what it costs and where it wears. It is asked once for a size, and not with
    /// every choice of parts. Where the standard's sight does without a rail it is asked with one too, and with the sight that covers the least of it.
    /// </summary>
    public string[] FrameFaults() => [.. CarbineMixes.In(frame, CarbineSlot.Feed).DistinctBy(f => (f.Feeding!.Well, f.Feeding.HasPort, f.Feeding.Cases))
        .SelectMany(feed => Railed().Prepend(first[CarbineSlot.Sight]).SelectMany(sight => JudgeFrame(first.With(feed).With(sight))).Select(f => $"{frame.Name} for the {feed.Name}: {f}: {size}"))];

    private IEnumerable<CarbinePart> Railed() => first[CarbineSlot.Sight].LowLine is null ? [] : CarbineMixes.In(frame, CarbineSlot.Sight).Where(s => s.LowLine is null).OrderBy(s => s.BareRail).Take(1);

    private IEnumerable<string> JudgeFrame(CarbineParts parts)
    {
        var own = Common(parts);
        foreach (var slot in Enum.GetValues<CarbineSlot>().Where(slot => layout.Has(slot) != frame.Slots.Contains(slot)))
        {
            yield return $"says one thing of its {slot} and its layout another";
        }

        if (Triangles(own) > frame.MostOwnTriangles)
        {
            yield return $"costs {Triangles(own)} triangles of {frame.MostOwnTriangles}";
        }

        foreach (var space in frame.KeptFree(layout, parts).Where(s => !s.IsLookedThrough))
        {
            var room = new MeshGeometry.Solid(CarbinePlainParts.Box(space.Box));
            foreach (var body in own.Where(b => !space.Holds.Contains(b.Name) && MeshGeometry.Meet(b.Solid, room)))
            {
                yield return $"{body.Name} is in the way of {space.Name}";
            }
        }

        MeshGeometry.Solid[] on = [.. own.Select(b => b.Solid)];
        foreach (var place in frame.Wears(layout, parts))
        {
            if (WearFault(place, on, own.Single(b => b.Name == "barrel").Solid) is { } fault)
            {
                yield return $"the place {place.Name} {fault}";
            }
        }
    }

    private static int Triangles(IEnumerable<Body> of) => of.Sum(b => b.Solid.Triangles.Length);

    private IEnumerable<string> Whole(Body[] all)
    {
        foreach (var name in all.CountBy(b => b.Name).Where(n => n.Value > 1))
        {
            yield return $"{name.Value} bodies are called {name.Key}";
        }

        var triangles = Triangles(all);
        if (triangles > frame.MostTriangles)
        {
            yield return $"{triangles} triangles";
        }
    }

    private IEnumerable<string> Measures(Body[] all, Body[] common)
    {
        var measures = layout.Measures;
        var spine = common.Single(b => b.Name == "spine");
        var (min, max) = (all.Min(b => b.Solid.Box.Min.X), all.Max(b => b.Solid.Box.Max.X));
        if (!frame.Slots.Contains(CarbineSlot.Stock))
        {
            // Then the length goes from the receiver's rear, though a grip that leans may go behind that: and there, at the bore's height, is what a stock's butt is else asked for.
            var way = common.Min(b => MeshGeometry.Crossings(b.Solid, new Vector3(-1, 0.0003f, 0.0002f), Vector3.UnitX).DefaultIfEmpty(9).Min());
            min = measures.Butt.X * Millimetre;
            if (MathF.Abs(way - 1 - min) > 1e-5f)
            {
                yield return $"the receiver's rear is at {(way - 1) * 1000:F1} mm and not {measures.Butt.X}";
            }
        }

        if (MathF.Abs(max - min - measures.OverallLengthMm * Millimetre) > 2e-6f)
        {
            yield return $"it is {(max - min) * 1000} mm long and not {measures.OverallLengthMm}";
        }

        if (MathF.Abs(spine.Solid.Box.Max.Y - size.ReceiverHeightMm / 2f * Millimetre) > 1e-6f)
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
            // What is hidden already by the bodies that never change is hidden in every carbine, and is not asked about again.
            pairs[key] = pair = new Pair(
                MeshGeometry.Meet(one, other),
                [.. MeshGeometry.Fights(one, other).Where(f => MeshGeometry.Seen(f.Point, f.Normal, [.. still, one, other]))]);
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
        var joint = CarbineJoint.Of(part, layout);
        CarbineBox[] rooms = [.. joint.Rooms, .. part.Shares.SelectMany(slot => CarbineJoint.Of(slot, layout).Rooms)];
        var own = Own(part);
        var around = Common(first.With(part));
        // Those that a part may lengthen, and which it then answers for.
        var common = around.Where(b => b.Name is "spine" or "barrel").ToArray();
        // A rail that the standard does without is the frame's own cost: see FrameFaults.
        var standard = Common(first);
        var grown = Triangles(around.Where(b => b.Name != "rail" || standard.Any(s => s.Name == "rail"))) - Triangles(standard);
        var cost = Triangles(own) + Math.Max(0, grown);
        if (cost > joint.MostTriangles)
        {
            yield return $"costs {cost} triangles of {joint.MostTriangles}";
        }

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

            if (!body.Solid.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).All(p => rooms.Any(room => Within((p, p), room))))
            {
                yield return $"{body.Name} is outside the slot's room";
            }
        }

        if (part.Spine(layout).Any(s => s.X * Millimetre is var x && (x < joint.Rooms.Min(r => r.Back) * Millimetre || x > joint.Rooms.Max(r => r.Front) * Millimetre)))
        {
            yield return "leads the spine out of the slot's room";
        }

        // The hand is round what goes up in the grip as it is round that.
        foreach (var space in frame.KeptFree(layout, first.With(part)).Where(s => s.For != part.Slot && !(IsInTheGrip(part) && s.For == CarbineSlot.Grip)))
        {
            var room = new MeshGeometry.Solid(CarbinePlainParts.Box(space.Box));
            Body[] near = [.. own.Concat(common).Where(b => !space.Holds.Contains(b.Name) && MeshGeometry.Meet(b.Solid, room))];
            foreach (var body in space.IsLookedThrough ? InTheView(near, space.Box) : near)
            {
                yield return $"{body.Name} is in the way of {space.Name}";
            }
        }

        if (joint.Frozen is not null && !Honours(part, joint.Frozen, own))
        {
            yield return $"does not honour the frozen point {joint.Frozen.Name}";
        }

        if (part.Slot == CarbineSlot.Sight && StandsLikeAWall(own))
        {
            yield return "stands like a wall over its body";
        }

        if (part.Slot == CarbineSlot.Sight && !CoversTheRail(part.BareRail, own))
        {
            yield return "leaves the rail bare where its foot is not";
        }

        if (Bands.TryGetValue(part.Slot, out var name) && PokesOut(around.Single(b => b.Name == name).Solid, [.. own.Concat(common).Select(b => b.Solid)]))
        {
            yield return $"pokes out through the {name}";
        }

        var wears = part.Wears(layout).ToArray();
        if (wears.Length == 0)
        {
            yield return "wears nowhere";
        }

        // The spine is a part's own as far as the part has lengthened it.
        MeshGeometry.Solid[] on = [.. own.Select(b => b.Solid)];
        if (part.Spine(layout).Any())
        {
            on = [.. on, new MeshGeometry.Solid(common.Single(b => b.Name == "spine").Solid.Triangles
                .Where(t => t.Box.Min.X > joint.Rooms.Min(r => r.Back) * Millimetre - 1e-6f && t.Box.Max.X < joint.Rooms.Max(r => r.Front) * Millimetre + 1e-6f))];
        }

        foreach (var place in wears)
        {
            if (WearFault(place, on, common.Single(b => b.Name == "barrel").Solid) is { } fault)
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

        // A handguard and a grip are held and a stock has a cheek on top of it.
        var hand = new Vector3((float)(joint.Frozen?.X ?? 0), (float)(joint.Frozen?.Y ?? 0), 0) * Millimetre;
        var cheek = part.Slot == CarbineSlot.Stock ? new Vector3((float)layout.CheekX, (float)layout.Top, 0) * Millimetre : default;
        var hands = wears.Where(w => w.Cause == WearCause.Hands).ToArray();
        if ((part.Slot is CarbineSlot.Handguard or CarbineSlot.Grip && !hands.Any(w => w.Strength > 0.99f && w.Distance(hand) < 6.1f * Millimetre))
            || (part.Slot == CarbineSlot.Stock && !hands.Any(w => w.Strength > 0.5f && w.Distance(cheek) < 12 * Millimetre)))
        {
            yield return "is not worn where it is held";
        }
    }

    private static bool IsInTheGrip(CarbinePart part) => part.Feeding?.Way == FeedWay.InGrip;

    // What the parts of these slots begin inside.
    private static readonly Dictionary<CarbineSlot, string> Bands = new() { [CarbineSlot.Stock] = "stock band", [CarbineSlot.Handguard] = "handguard band" };

    /// <summary>
    /// Whether something comes out through the side of what it is to be inside: looking in from all round at the middle of its length, one of the others is met first.
    /// </summary>
    public static bool PokesOut(MeshGeometry.Solid outer, MeshGeometry.Solid[] inner)
    {
        const int ways = 20;
        var (min, max) = outer.Box;
        var middle = (min + max) / 2;
        return Enumerable.Range(0, ways).Any(i =>
        {
            var (sin, cos) = MathF.SinCos(2 * MathF.PI * (i + 0.37f) / ways);
            var way = new Vector3(0, sin, cos);
            float First(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, middle + way, -way) is [var first, ..] ? first : 9;
            var surface = First(outer);
            return inner.Any(solid => First(solid) < surface - 1e-5f);
        });
    }

    /// <summary>
    /// The barrel is seen from neither above nor below, from the receiver to the handguard's front end, and is bare for a
    /// stretch ahead of that, with the radius that the layout tells.
    /// </summary>
    private IEnumerable<string> Covered(Body[] handguard, Body[] common)
    {
        var barrel = common.Single(b => b.Name == "barrel").Solid;
        MeshGeometry.Solid[] others = [.. handguard.Concat(common).Select(b => b.Solid).Where(b => b != barrel)];
        var front = handguard.Max(b => b.Solid.Box.Max.X);
        foreach (var up in new[] { 1f, -1f })
        {
            for (var x = (size.ReceiverMm + 0.7f) * Millimetre; x < front - Millimetre; x += 5 * Millimetre)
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
            .Select(p => (Radius: MathF.Sqrt(p.Y * p.Y + p.Z * p.Z), Asked: (float)layout.BarrelRadiusAt(p.X * 1000.0) * Millimetre)).Where(p => p.Radius > 1e-6f).ToArray();
        if (bare.Length == 0 || bare.Any(p => MathF.Abs(p.Radius - p.Asked) > 1e-6f))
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
                if (near.MinBy(Way) is { } first && Way(first) < 9 && first.Treatment != Treatment.Glass)
                {
                    yield return first;
                }
            }
        }
    }

    private static bool Within((Vector3 Min, Vector3 Max) box, CarbineBox room)
    {
        // As much as there is between the rooms of two slots, for what goes from the one to the other.
        const float slack = 1.1e-5f;
        return box.Min.X > room.Back * Millimetre - slack && box.Max.X < room.Front * Millimetre + slack
            && box.Min.Y > room.Low * Millimetre - slack && box.Max.Y < room.High * Millimetre + slack
            && box.Min.Z > room.Left * Millimetre - slack && box.Max.Z < room.Right * Millimetre + slack;
    }

    /// <summary>Whether the part is where its frozen point says, along the way that <see cref="CarbineJoint"/> tells for the slot.</summary>
    private static bool Honours(CarbinePart part, CarbinePoint frozen, Body[] own)
    {
        var (x, y, within) = ((float)frozen.X * Millimetre, (float)frozen.Y * Millimetre, (float)frozen.Within * Millimetre);
        var (min, max) = (own.Select(b => b.Solid.Box.Min).Aggregate(Vector3.Min), own.Select(b => b.Solid.Box.Max).Aggregate(Vector3.Max));
        static float Way(IEnumerable<Body> of, Vector3 from, Vector3 way) =>
            of.Min(b => MeshGeometry.Crossings(b.Solid, from, way).DefaultIfEmpty(9).Min());
        var under = new Vector3(x, y - 1, 0.0002f);
        return part.Slot switch
        {
            CarbineSlot.Stock => MathF.Abs(min.X - x) < within && MathF.Abs(Way(own, new Vector3(x - 1, y + 0.0003f, 0.0002f), Vector3.UnitX) - 1) < within,
            CarbineSlot.Handguard => own.Where(b => part.HeldBy is null || b.Name == part.HeldBy).ToArray() is { Length: > 0 } held
                && MathF.Abs(Way(held, under, Vector3.UnitY) - 1) < within
                && Lowest(own, x) > y - within - (float)CarbineJoint.BelowTheHand * Millimetre - 1e-6f,
            CarbineSlot.Sight => AimsAlong(y, within, own),
            CarbineSlot.Muzzle => MathF.Abs(max.X - x) < within,
            CarbineSlot.Grip => own.SingleOrDefault(b => b.Name == "grip") is { } grip && IsRound(grip.Solid, new Vector3(x, y, 0), within),
            _ => throw new ArgumentOutOfRangeException(nameof(part), part.Slot, "No rule says how the slot's frozen point is honoured."),
        };
    }

    /// <summary>Whether a hand's point is in the middle of a grip, with as much of it to each side as a hand takes hold of.</summary>
    private static bool IsRound(MeshGeometry.Solid grip, Vector3 point, float within)
    {
        // Just beside the middle, where the points of what is round meet in edges.
        var from = point + new Vector3(0, 0.31f, 0.23f) * Millimetre;
        float Way(Vector3 way) => MeshGeometry.Crossings(grip, from, way) is [var side] ? side : 0;
        var (ahead, behind) = (Way(Vector3.UnitX), Way(-Vector3.UnitX));
        return Math.Min(Way(Vector3.UnitZ), Way(-Vector3.UnitZ)) > 12 * Millimetre && Math.Min(ahead, behind) > 18 * Millimetre && MathF.Abs(ahead - behind) / 2 < within;
    }

    /// <summary>
    /// What a hand meets when it takes the feed out. What moves passes nothing but what it sits in and what stays of the feed itself, and at the end not that either.
    /// </summary>
    private IEnumerable<string> TakenOut(CarbineParts parts, Body[] common)
    {
        var (feed, feeding) = (parts[CarbineSlot.Feed], parts.Feeding);
        if (!ways.TryGetValue(feed, out var moving))
        {
            var removal = feeding.Removal(layout);
            var places = removal.Places().ToArray();
            ways[feed] = moving = [.. Own(feed).Where(b => feeding.Moves.Contains(b.Name)).Select(b => (b, places.Select(to => new MeshGeometry.Solid(
                b.Solid.Triangles.Select(t => new MeshGeometry.Triangle(to(t.A), to(t.B), to(t.C))))).ToArray()))];
        }

        if (moving.Length != feeding.Moves.Count)
        {
            yield return $"{feed.Name}: it names bodies to take out that it does not have";
        }

        foreach (var other in common.Concat(parts.All.SelectMany(p => p == feed ? Own(p).Where(b => !feeding.Moves.Contains(b.Name)) : Own(p))))
        {
            if (!passed.TryGetValue((feed, other), out var fault))
            {
                var isSeat = frame.FeedSitsIn.Contains(other.Name) || Own(feed).Contains(other)
                    || ((feeding.Way == FeedWay.BehindGrip || (IsInTheGrip(feed) && Own(parts[CarbineSlot.Grip]).Contains(other))) && moving.Any(m => MeshGeometry.Meet(m.Places[0], other.Solid)));
                passed[(feed, other)] = fault = moving.Any(m => m.Places.Skip(isSeat ? m.Places.Length - 1 : 0).Any(at => MeshGeometry.Meet(at, other.Solid))) ? $"{other.Name} is in the way of taking out the {feed.Name}" : "";
            }

            if (fault.Length > 0)
            {
                yield return fault;
            }
        }

        if (IsInTheGrip(feed) && StandsOutOfTheGrip([.. moving.Select(m => m.Places[0])], Own(parts[CarbineSlot.Grip]).Single(b => b.Name == "grip").Solid) is { } at)
        {
            yield return at == NotInIt ? $"the {feed.Name} is not in the grip" : $"the {feed.Name} is wider than the grip {at} mm down";
        }

        foreach (var space in frame.KeptFree(layout, parts).Where(s => (s.For is { } slot && !(IsInTheGrip(feed) && slot == CarbineSlot.Grip)) || s.IsLookedThrough))
        {
            var room = new MeshGeometry.Solid(CarbinePlainParts.Box(space.Box));
            if (moving.Any(m => m.Places.Any(at => MeshGeometry.Meet(at, room))))
            {
                yield return $"{space.Name} is in the way of taking out the {feed.Name}";
            }
        }
    }

    private const int NotInIt = 0;

    /// <summary>How far down a grip something in it comes out through its side, looking outward from the grip's axis all round; null when it does nowhere. Close to the foot, which may be round, it is not asked;
    /// but where the axis is not in the grip even close under the receiver, it is <see cref="NotInIt"/>.</summary>
    private int? StandsOutOfTheGrip(MeshGeometry.Solid[] inside, MeshGeometry.Solid grip)
    {
        const int ways = 24;
        var (sin, cos) = ((float)layout.Lean.Sin, (float)layout.Lean.Cos);
        for (var down = 3; ; down += 6)
        {
            // A little beside the middle, where edges meet.
            var from = new Vector3((float)(layout.Places.GripX - down * sin), (float)(-layout.Top - down * cos), 0.13f) * Millimetre;
            if (!MeshGeometry.Inside(grip, from - 12 * Millimetre * new Vector3(sin, cos, 0)))
            {
                return down == 3 ? NotInIt : null;
            }

            for (var i = 0; i < ways; i++)
            {
                var (aside, ahead) = MathF.SinCos(2 * MathF.PI * (i + 0.37f) / ways);
                var way = new Vector3(ahead * cos, -ahead * sin, aside);
                float Out(MeshGeometry.Solid solid) => MeshGeometry.Crossings(solid, from, way).DefaultIfEmpty(0).Max();
                if (inside.Max(Out) > Out(grip))
                {
                    return down;
                }
            }
        }
    }

    /// <summary>What of a stock, a feed or a grip is where the arms and the hand at the handguard are; and of what is taken out, where the arm at the grip is.</summary>
    private string[] Held(CarbineParts parts)
    {
        var key = (Stock: parts.Has(CarbineSlot.Stock) ? parts[CarbineSlot.Stock] : null, Feed: parts[CarbineSlot.Feed], Grip: parts[CarbineSlot.Grip]);
        if (!held.TryGetValue(key, out var faults))
        {
            var moving = ways[key.Feed];
            var beside = Own(key.Feed).Concat(Own(key.Grip).Where(b => b.Name != "grip")).ToArray();
            var hold = new CarbineFit(frame, size).Held(parts);
            // The stock is asked about the arm that it passes at rest, and no more.
            (ArmRoom Arm, Body[] Beside)[] asked = [.. hold.ArmRooms(layout).Select(arm => (arm, beside)), .. hold.RoomsBesideTheStock(layout).Select(arm => (arm, key.Stock is { } stock ? Own(stock) : []))];
            held[key] = faults = [.. asked.SelectMany(a =>
            {
                var arm = a.Arm;
                // A hair thinner than the library's own, so that two ways of reckoning do not differ about what only touches.
                var across = (float)arm.Radius * 1.998f * Millimetre;
                var rod = new MeshGeometry.Solid(Sweep.Along([arm.From * Millimetre, arm.To * Millimetre], Profiles.Ellipse(across, across, 16), 40f));
                return a.Beside.Where(b => MeshGeometry.Meet(b.Solid, rod)).Select(b => $"{arm.Name} is in the way of {b.Name}")
                    .Concat(arm.StaysAtTheGrip && moving.Any(m => m.Places.Any(at => MeshGeometry.Meet(at, rod))) ? [$"{arm.Name} is in the way of taking out the {key.Feed.Name}"] : []);
            })];
        }

        return faults;
    }

    /// <summary>The lowest that a handguard reaches within a hand's breadth of the point.</summary>
    private static float Lowest(Body[] own, float x) => own.SelectMany(b => b.Solid.Triangles)
        .SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => MathF.Abs(p.X - x) < 45 * Millimetre).Select(p => p.Y).DefaultIfEmpty(0).Min();

    /// <summary>
    /// Whether what the eye aims by is on the sight line, as the form itself shows it and not as the part says. Looking forward along
    /// the line the eye meets either glass, and then its middle is meant, or a post, and then the middle of its tip.
    /// </summary>
    private static bool AimsAlong(float height, float within, Body[] own)
    {
        // Just beside the middle, where there may be an edge.
        const float beside = 0.0002f;
        const float widestPost = 8 * Millimetre;
        var back = own.Min(b => b.Solid.Box.Min.X) - 1;
        // It is looked at up and down in the middle, and to the sides at the line or a little under it, and only what is there is asked.
        var near = own.Select(b => (b.Treatment, Triangles: b.Solid.Triangles
                .Where(t => (t.Box.Min.Z <= beside && t.Box.Max.Z >= beside) || (t.Box.Min.Y <= height && t.Box.Max.Y >= height - within)).ToArray()))
            .Where(b => b.Triangles.Length > 0).Select(b => (b.Treatment, Solid: new MeshGeometry.Solid(b.Triangles))).ToArray();
        Treatment? Met(float up, float right)
        {
            var from = new Vector3(back, height + up, beside + right);
            var (first, met) = (9f, default(Treatment?));
            foreach (var (treatment, solid) in near)
            {
                if (MeshGeometry.Crossings(solid, from, Vector3.UnitX) is [var way, ..] && way < first)
                {
                    (first, met) = (way, treatment);
                }
            }

            return met;
        }

        bool Glass(float up, float right) => Met(up, right) is Treatment.Glass;
        bool Metal(float up, float right) => Met(up, right) is { } met and not Treatment.Glass;

        // How far what is asked for goes on from the line: in whole millimetres first, and then closer.
        static float Reach(Func<float, bool> holds)
        {
            var step = 1;
            while (step < 60 && holds(step * Millimetre))
            {
                step++;
            }

            var (low, high) = ((step - 1) * Millimetre, step * Millimetre);
            for (var i = 0; i < 5; i++)
            {
                var middle = (low + high) / 2;
                (low, high) = holds(middle) ? (middle, high) : (low, middle);
            }

            return (low + high) / 2;
        }

        static bool Even(float one, float other, float within) => MathF.Abs(one - other) / 2 <= within;

        if (Glass(0, 0))
        {
            return Even(Reach(d => Glass(d, 0)), Reach(d => Glass(-d, 0)), within) && Even(Reach(d => Glass(0, d)), Reach(d => Glass(0, -d)), within);
        }

        var (right, left) = (Reach(d => Metal(-within, d)), Reach(d => Metal(-within, -d)));
        return Metal(-within, 0) && !Metal(within, 0) && right + left <= widestPost && Even(right, left, within);
    }

    /// <summary>Whether a point is inside any of a body's pieces, which may be inside each other.</summary>
    private bool Holds(Body body, Vector3 point) => body.Pieces.Any(k => MeshGeometry.Inside(pieces[k].Solid, point));

    /// <summary>Whether more is behind each other along the bore, over a sight's body, than what folds up may be: see <see cref="CarbineJoint"/>.</summary>
    private bool StandsLikeAWall(Body[] own)
    {
        var over = (float)(layout.SightAxis + CarbineJoint.SightBody);
        var high = own.Where(b => b.Solid.Box.Max.Y > over * Millimetre).ToArray();
        for (var up = 0.7f; high.Length > 0 && up < CarbineJoint.OverTheSight - CarbineJoint.SightBody; up += 5)
        {
            for (var z = -33.3f; z < 34; z += 4)
            {
                var from = new Vector3(-1, (over + up) * Millimetre, z * Millimetre);
                // In at one crossing and out at the next.
                var solid = high.Sum(b => MeshGeometry.Crossings(b.Solid, from, Vector3.UnitX).Chunk(2).Sum(way => way.Length == 2 ? way[1] - way[0] : 0));
                if (solid > CarbineJoint.ThinOverTheSight * Millimetre)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether the sight's foot is over all of the rail that has no teeth for it, down past where their tops were.</summary>
    private bool CoversTheRail(double bare, Body[] own)
    {
        for (var x = 1 - bare; x < bare; x += 4)
        {
            foreach (var z in new[] { -9f, 0.1f, 9f })
            {
                var point = new Vector3((float)(layout.Receiver / 2 + x), (float)layout.RailTop - 0.5f, z) * Millimetre;
                if (!own.Any(b => Holds(b, point)))
                {
                    return false;
                }
            }
        }

        return true;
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
        var key = $"{part.Name} {part.Treatment} {MeshAssert.Hash(part.Mesh)}";
        if (!bodies.TryGetValue(key, out var body))
        {
            var first = pieces.Count;
            var closed = MeshGeometry.Pieces(part.Mesh);
            pieces.AddRange(closed.Select(m => new Piece(part.Name, new MeshGeometry.Solid(m))));
            bodies[key] = body = new Body(
                part.Name, part.Treatment, new MeshGeometry.Solid(part.Mesh), [.. Enumerable.Range(first, closed.Length)], [.. Unsound(part, closed)]);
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

    private sealed record Body(string Name, Treatment Treatment, MeshGeometry.Solid Solid, int[] Pieces, string[] Faults);

    private sealed record Piece(string Name, MeshGeometry.Solid Solid);

    private sealed record Pair(bool Meet, (Vector3 Point, Vector3 Normal)[] Fights);
}

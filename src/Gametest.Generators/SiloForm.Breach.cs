using System.Numerics;
using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>
/// One of the pieces that the torch has cut out of the silo's front: the points round it where it was, and the same points where it is now, in metres.
/// </summary>
/// <param name="Name">Which one it is.</param>
/// <param name="Home">Its outline in the front, counter-clockwise seen from outside.</param>
/// <param name="Now">The same points on the piece where it has come to rest.</param>
public sealed record CutPiece(string Name, Vector3[] Home, Vector3[] Now);

/// <content>
/// The hole in the front, cut with a torch by somebody in a hurry who stood on the ground, and what has become of the plate that was in it. The cut
/// wanders. Where the torch was lit again it leaves a spur, and where two cuts cross they run on a little. In the upper left corner the plate was prised
/// out before it was cut through, and has torn; and on the right it is not cut off at all, but bent round and hangs. So the bigger piece, with the hatch, has fallen on the
/// ground, and the narrow one with the outer lock is still on the silo.
/// </content>
public static partial class SiloForm
{
    // What the torch has burnt away: so much narrower is a piece than its hole, on every side.
    private const double Kerf = 5;

    // The plate's thickness.
    private const double CutThick = 24;

    // Where the narrow piece still hangs, by the hole's side.
    private const double HangsAt = 1868;

    /// <summary>What there is at a point of the cut.</summary>
    private enum CutKind
    {
        /// <summary>The torch went on.</summary>
        Cut,

        /// <summary>It was not cut there but torn, and is bent out.</summary>
        Torn,
    }

    // The way of the torch, counter-clockwise seen from outside, from the middle of the right side. In the hole's lower half it keeps to the front's face, where the lock is
    // widest; over that it takes the shorter way. Each point: right, up, what it is, and how far the plate is bent out there.
    private static readonly (double U, double V, CutKind Kind, double Bent)[] TorchWay =
    [
        (479, 1330, CutKind.Cut, 0), (473, 1452, CutKind.Cut, 0), (456, 1500, CutKind.Cut, 0), (431, 1511, CutKind.Cut, 0), (453, 1533, CutKind.Cut, 0), (444, 1700, CutKind.Cut, 0),
        (420, 1806, CutKind.Torn, 12), (428, 1868, CutKind.Torn, 16), (417, 1930, CutKind.Torn, 9), (366, 2030, CutKind.Cut, 0),
        (177, 2050, CutKind.Cut, 0), (160, 2052, CutKind.Cut, 0), (-8, 2038, CutKind.Cut, 0), (-20, 2012, CutKind.Cut, 0), (-44, 2023, CutKind.Cut, 0),
        (-150, 2047, CutKind.Cut, 0), (-334, 2054, CutKind.Cut, 0), (-366, 2064, CutKind.Torn, 14), (-396, 2022, CutKind.Torn, 42), (-428, 2032, CutKind.Torn, 36), (-432, 1978, CutKind.Torn, 58),
        (-460, 1962, CutKind.Torn, 44), (-441, 1912, CutKind.Torn, 50), (-438, 1850, CutKind.Torn, 8), (-452, 1740, CutKind.Cut, 0), (-443, 1640, CutKind.Cut, 0),
        (-424, 1588, CutKind.Cut, 0), (-461, 1566, CutKind.Cut, 0), (-478, 1452, CutKind.Cut, 0), (-471, 1320, CutKind.Cut, 0), (-480, 1196, CutKind.Cut, 0), (-446, 1151, CutKind.Cut, 0),
        (-364, 1127, CutKind.Cut, 0), (-250, 1141, CutKind.Cut, 0), (-74, 1128, CutKind.Cut, 0), (-60, 1155, CutKind.Cut, 0), (-41, 1129, CutKind.Cut, 0), (62, 1119, CutKind.Cut, 0),
        (165, 1126, CutKind.Cut, 0), (290, 1140, CutKind.Cut, 0), (452, 1149, CutKind.Cut, 0), (482, 1186, CutKind.Cut, 0),
    ];

    // The cut between the two pieces, from the hole's lower edge up, and the hole's points that it goes between.
    private static readonly (double U, double V)[] SeamWay = [(170, 1246), (157, 1372), (171, 1396), (160, 1604), (173, 1800), (163, 1962)];
    private const int SeamTop = 10;
    private const int SeamFoot = 38;

    // Where a cut has run on past the corner: from that point of the hole, and how far to the right and up.
    private static readonly (int From, double Right, double Up)[] RunOns = [(9, 26, 62)];

    // The bigger piece's corner that the crowbar was under: its fold is between these of the hole's points, and the corner is bent so far out.
    private const int FoldFrom = 16;
    private const int FoldTo = 23;
    private const double FoldDegrees = 24;

    /// <summary>The hole in one of the two fronts and the two pieces from it, right and up on the front. No hand cuts the same twice.</summary>
    private sealed record Breach((double U, double V)[] Hole, (double U, double V)[] Outwards, (double U, double V)[] Hatch, (double U, double V)[] Strip, (int From, int To) Fold);

    /// <summary>The two holes, worked out when the first is asked for: they need the numbers of the class's other files.</summary>
    private static class Cuts
    {
        internal static readonly Breach[] Both = [.. Enumerable.Range(0, Worked.Length).Select(NewBreach)];

        internal static readonly CutPiece[] Pieces =
        [
            .. Fronts().SelectMany((s, i) => new[]
            {
                Piece("with the hatch", s, HatchPiece(s), Both[i].Hatch, Both[i].Fold), Piece("with the outer lock", s, StripPiece(s), Both[i].Strip, null),
            }),
        ];

        internal static readonly Vector3[][] Holes = [.. Fronts().Select((s, i) => s.On(Both[i].Hole, FrontOut).Select(Metres).ToArray())];
    }

    private static Breach NewBreach(int seed)
    {
        (double U, double V)[] hole = [.. TorchWay.Select((p, i) => (p.U + 8 * (Chance(2 * i, seed) - 0.5), p.V + 9 * (Chance(2 * i + 1, seed) - 0.5)))];
        // Out of the hole, by the way that the cut goes there on the whole, so that a spur does not turn it.
        (double U, double V)[] outwards = [.. hole.Select((_, i) =>
        {
            var (a, b) = (hole[(i + hole.Length - 2) % hole.Length], hole[(i + 2) % hole.Length]);
            var length = Math.Sqrt((b.U - a.U) * (b.U - a.U) + (b.V - a.V) * (b.V - a.V));
            return ((b.V - a.V) / length, (a.U - b.U) / length);
        })];
        int[] hatch = [.. Enumerable.Range(SeamTop + 1, SeamFoot - SeamTop)];
        int[] strip = [.. Enumerable.Range(SeamFoot, hole.Length - SeamFoot).Concat(Enumerable.Range(0, SeamTop + 1))];
        (double U, double V) In(int i) => (hole[i].U - Kerf * outwards[i].U, hole[i].V - Kerf * outwards[i].V);
        var seam = SeamWay.Select((p, i) => (U: p.U + 6 * (Chance(200 + i, seed) - 0.5), p.V)).ToArray();
        return new Breach(
            hole, outwards,
            [.. hatch.Select(i => i == SeamFoot ? (hole[i].U - Kerf / 2, hole[i].V + Kerf) : In(i)), .. seam.Select(p => (p.U - Kerf / 2, p.V))],
            [.. strip.Select(i => i == SeamFoot ? (hole[i].U + Kerf / 2, hole[i].V + Kerf) : In(i)), .. seam.Reverse().Select(p => (p.U + Kerf / 2, p.V))],
            (FoldFrom - SeamTop - 1, FoldTo - SeamTop - 1));
    }

    // Near numbers have nothing to do with each other: PCG's step and output, as in WearNoise.
    private static double Chance(int number, int seed)
    {
        var state = (uint)(number + 1009 * seed) * 747796405u + 2891336453u;
        var word = ((state >> (int)((state >> 28) + 4)) ^ state) * 277803737u;
        return (((word >> 22) ^ word) >> 8) / 16777216.0;
    }

    /// <summary>The pieces that were cut out of both fronts, where they were and where they are.</summary>
    public static IReadOnlyList<CutPiece> CutPieces => Cuts.Pieces;

    /// <summary>The holes they are from, a point for each point of the cut, on the front's face, in metres.</summary>
    public static IReadOnlyList<Vector3[]> CutHoles => Cuts.Holes;

    private static CutPiece Piece(string name, Side front, Side now, (double U, double V)[] outline, (int From, int To)? fold) => new(
        name, [.. front.On(outline, FrontOut).Select(Metres)], [.. outline.Select((_, i) => Metres(OnPiece(now, outline, fold, i, 0)))]);

    // Where the pieces are, each as a side on which a point of the front is where it was: right, up, and out from the front's face.
    // The one with the hatch stands on a corner in the sand, leaning against the beam and the post.
    private static Side HatchPiece(Side front) => front.Moved(-737, 56, 281).Tipped(-3.3).Turned(13).Moved(-HatchAt, -FaceLow);

    // The one with the lock is bent right round on what was not cut, and hangs there with its back to one who stands before it.
    private static Side StripPiece(Side front) => front.Moved(508, HangsAt - 6, FrontOut + 50).Swung(-153).Turned(0.8).Moved(-430, -HangsAt);

    /// <summary>A point of a piece's outline, so far out from its face. What is beyond the fold is bent out.</summary>
    private static Vec OnPiece(Side now, (double U, double V)[] outline, (int From, int To)? fold, int i, double @out)
    {
        var (u, v) = outline[i];
        if (fold is not { } bent || i <= bent.From || i >= bent.To)
        {
            return now.At(u, v, @out);
        }

        var (a, b) = (outline[bent.From], outline[bent.To]);
        var length = Math.Sqrt((b.U - a.U) * (b.U - a.U) + (b.V - a.V) * (b.V - a.V));
        var along = ((b.U - a.U) / length, (b.V - a.V) / length);
        // How far beyond the fold it is.
        var past = (u - a.U) * along.Item2 - (v - a.V) * along.Item1;
        var (sin, cos) = Math.SinCos(FoldDegrees * Math.PI / 180);
        var less = past * (cos - 1) - @out * sin;
        return now.At(u + less * along.Item2, v - less * along.Item1, @out * cos + past * sin);
    }

    /// <summary>The pieces with their burnt edges and what was on them, and what the narrow ones hang by.</summary>
    private static IEnumerable<ThingPart> CutOut(Side[] sides)
    {
        var pieces = sides.SelectMany((s, i) => new[]
        {
            (Now: HatchPiece(s), Outline: Cuts.Both[i].Hatch, Fold: ((int From, int To)?)Cuts.Both[i].Fold), (Now: StripPiece(s), Outline: Cuts.Both[i].Strip, Fold: null),
        }).ToArray();
        Mesh Sheet((Side Now, (double U, double V)[] Outline, (int From, int To)? Fold) p, double inset, double from, double to)
        {
            if (inset <= 0)
            {
                return Slab(p.Outline, i => OnPiece(p.Now, p.Outline, p.Fold, i, to), i => OnPiece(p.Now, p.Outline, p.Fold, i, from), p.Fold is { } f ? [f] : []);
            }

            // The coat and the inside have given way in a simpler line than the cut's own.
            var whole = Narrower(p.Outline, inset);
            int[] kept = [.. Enumerable.Range(0, whole.Length).Where(i => IsKept(whole, i, p.Fold))];
            var outline = kept.Select(i => whole[i]).ToArray();
            (int From, int To)? fold = p.Fold is { } g ? (Array.IndexOf(kept, g.From), Array.IndexOf(kept, g.To)) : null;
            return Slab(outline, i => OnPiece(p.Now, outline, fold, i, to), i => OnPiece(p.Now, outline, fold, i, from), fold is { } h ? [h] : []);
        }

        yield return new("cut plates", CarbineShapes.Join(pieces.Select(p => Sheet(p, 9, -10, 0))), ThingTreatment.PaintedCasing);
        // The plate itself, bare behind and burnt round its edge.
        yield return new("cut plates' edges", CarbineShapes.Join(pieces.Select(p => Sheet(p, 0, -CutThick, -3))), ThingTreatment.BurntSteel);
        yield return new("cut hinges", CarbineShapes.Join(sides.Select(Hinge)), ThingTreatment.PaintedCasing);
        foreach (var part in Hatch(HatchPlates(true)).Concat(Boss(Bosses(true), true)))
        {
            yield return part;
        }
    }

    /// <summary>Whether a point of a simpler outline is kept: the ends of the fold, and what turns the line by more than some millimetres inwards.</summary>
    private static bool IsKept((double U, double V)[] outline, int i, (int From, int To)? fold)
    {
        var (a, p, b) = (outline[(i + outline.Length - 1) % outline.Length], outline[i], outline[(i + 1) % outline.Length]);
        var length = Math.Sqrt((b.U - a.U) * (b.U - a.U) + (b.V - a.V) * (b.V - a.V));
        var proud = ((p.U - a.U) * (b.V - a.V) - (p.V - a.V) * (b.U - a.U)) / length;
        return (fold is { } f && (i == f.From || i == f.To)) || Math.Abs(proud) > 14;
    }

    /// <summary>What was not cut and still holds the narrow piece: a strap of the plate itself, bent right round.</summary>
    private static Mesh Hinge(Side front)
    {
        var piece = StripPiece(front);
        const double half = 46;
        // From under the front's face out through the hole's side, round, and into the piece.
        (Vec At, Vec Out)[] way =
        [
            (front.At(446, HangsAt + 2, FrontOut - 9), (front.Out + front.Right * 0.2).Unit()),
            (front.At(399, HangsAt, FrontOut + 18), front.Right),
            (front.At(404, HangsAt - 2, FrontOut + 44), (front.Right * 0.7 + front.Out * -1).Unit()),
            (piece.At(396, HangsAt, -11), piece.Out),
            (piece.At(366, HangsAt, -11), piece.Out),
        ];
        // Drawn thinner and narrower where it is bent hardest.
        double[] wide = [1.1, 0.8, 0.84, 1, 1.15];
        return Tube([.. way.Select((w, i) => new[] { (1, 1), (-1, 1), (-1, -1), (1, -1) }
            .Select(c => w.At + Up * (half * wide[i] * c.Item1 + 7 * (Chance(300 + 2 * i, c.Item1 + 1) - 0.5)) + w.Out * (c.Item2 * (i is 1 or 2 ? 7 : 9))).ToArray())]);
    }

    /// <summary>The front's face round the hole; and its edge, burnt where it was cut and bright where it was torn; and what has run from it.</summary>
    private static IEnumerable<ThingPart> HoleEdges(Side[] sides)
    {
        var (burnt, torn, beads) = (new List<Mesh>(), new List<Mesh>(), new List<Mesh>());
        for (var k = 0; k < sides.Length; k++)
        {
            var side = sides[k];
            var (hole, outwards, coat) = (Cuts.Both[k].Hole, Cuts.Both[k].Outwards, CoatEnds(k));
            Vec[] Section(int i)
            {
                var bent = TorchWay[i].Bent;
                var crest = TorchWay[i].Kind == CutKind.Torn ? 1.5 : 2.5 + 5.5 * Chance(400 + i, k);
                return [side.At(coat[i].At.U + 4 * outwards[i].U, coat[i].At.V + 4 * outwards[i].V, FrontOut - 3 + 0.86 * bent), AtHole(k, side, i, 0, FrontOut + crest + bent), AtHole(k, side, i, 2 + 2 * Chance(500 + i, k), FrontOut - CutThick + 3 * Chance(600 + i, k) + 0.8 * bent)];
            }

            // Along the cut in stretches: a torn point ends the burnt stretch before it, and the other way round.
            var start = Enumerable.Range(0, hole.Length).First(i => IsTorn(i) && !IsTorn(i + hole.Length - 1));
            for (var from = 0; from < hole.Length;)
            {
                var to = from;
                while (to < hole.Length && IsTorn(start + to) == IsTorn(start + from))
                {
                    to++;
                }

                // A burnt stretch reaches from torn point to torn point.
                var (first, last) = IsTorn(start + from) ? (from, to - 1) : (from - 1, to);
                (IsTorn(start + from) ? torn : burnt).Add(Tube([.. Enumerable.Range(first, last - first + 1).Select(i => Section((start + i + hole.Length) % hole.Length))]));
                from = to;
            }

            beads.AddRange(Beads(k, side));
        }

        yield return new("cut edge", CarbineShapes.Join(burnt), ThingTreatment.BurntSteel);
        yield return new("torn edge", CarbineShapes.Join(torn), ThingTreatment.TornSteel);
        yield return new("cuts run on", CarbineShapes.Join(sides.SelectMany((s, k) => RunOns.Select((r, i) => RunOn(s, k, r, i)))), ThingTreatment.Shade);
        yield return new("frozen beads", CarbineShapes.Join(beads), ThingTreatment.BurntSteel);

        bool IsTorn(int i) => TorchWay[i % TorchWay.Length].Kind == CutKind.Torn;
    }

    /// <summary>The end of a cut that goes on past the hole's corner: so narrow that only its darkness is seen.</summary>
    private static Mesh RunOn(Side side, int breach, (int From, double Right, double Up) way, int number)
    {
        var (u, v) = Cuts.Both[breach].Hole[way.From];
        var length = Math.Sqrt(way.Right * way.Right + way.Up * way.Up);
        var (du, dv) = (way.Right / length, way.Up / length);
        const double wide = 3.2;
        // From within the hole, a little bent, to a point.
        (double U, double V)[] outline =
        [
            (u + wide * dv, v - wide * du), (u + 0.6 * way.Right + 1.7 * wide * dv, v + 0.6 * way.Up - 1.7 * wide * du), (u + way.Right * (0.9 + 0.3 * Chance(900 + number, breach)), v + way.Up),
            (u + 0.6 * way.Right, v + 0.6 * way.Up), (u - wide * dv, v + wide * du),
        ];
        return Slab(outline, i => side.At(outline[i].U, outline[i].V, FrontOut + (i is 0 or 4 ? 3.5 : 0.8)), i => side.At(outline[i].U, outline[i].V, FrontOut - 12));
    }

    /// <summary>How wide the melted lip is at a point of the cut.</summary>
    private static double LipWide(int breach, int i) => TorchWay[i].Kind == CutKind.Torn ? 7 + 6 * Chance(700 + i, breach) : 8 + 6 * Chance(700 + i, breach);

    /// <summary>
    /// Where the coat ends, by the points of the cut, right and up: a little outside the cut, in a simpler line than its own. That passes the spurs by, and what turns it by a few
    /// millimetres only; those points are on it but are none of its corners.
    /// </summary>
    private static ((double U, double V) At, bool IsCorner)[] CoatEnds(int breach)
    {
        var (hole, outwards) = (Cuts.Both[breach].Hole, Cuts.Both[breach].Outwards);
        var count = hole.Length;
        var line = hole.Select((p, i) => (U: p.U + (LipWide(breach, i) - 4) * outwards[i].U, V: p.V + (LipWide(breach, i) - 4) * outwards[i].V)).ToArray();
        bool[] corner = [.. Enumerable.Repeat(true, count)];
        for (var i = 0; i < count; i++)
        {
            // It is passed by if the coat then still ends outside the cut everywhere between the corners beside it.
            var (from, to) = Beside(i);
            corner[i] = TorchWay[i].Kind == CutKind.Torn || Enumerable.Range(from + 1, to - from - 1).Any(k => Proud(k % count, from % count, to % count) is > 2.5 or (< -7 and > -14));
        }

        return [.. line.Select((p, i) =>
        {
            if (corner[i])
            {
                return (p, true);
            }

            var (a, b) = Beside(i);
            var (from, to) = (line[a % count], line[b % count]);
            var (du, dv) = (to.U - from.U, to.V - from.V);
            var along = ((p.U - from.U) * du + (p.V - from.V) * dv) / (du * du + dv * dv);
            return ((from.U + along * du, from.V + along * dv), false);
        })];

        // The corners before and after a point.
        (int From, int To) Beside(int i)
        {
            var (from, to) = (i + count - 1, i + count + 1);
            while (!corner[from % count])
            {
                from--;
            }

            while (!corner[to % count])
            {
                to++;
            }

            return (from, to);
        }

        // How far a point stands out of the hole from the line between two others; a spur stands into it.
        double Proud(int i, int from, int to)
        {
            var (a, p, b) = (line[from], line[i], line[to]);
            return ((p.U - a.U) * (b.V - a.V) - (p.V - a.V) * (b.U - a.U)) / Math.Sqrt((b.U - a.U) * (b.U - a.U) + (b.V - a.V) * (b.V - a.V));
        }
    }

    private static Vec AtHole(int breach, Side side, int i, double away, double @out)
    {
        var ((u, v), (du, dv)) = (Cuts.Both[breach].Hole[i], Cuts.Both[breach].Outwards[i]);
        return side.At(u + away * du, v + away * dv, @out);
    }

    /// <summary>The face of the front that is left: from its own edge in to the lip, which lies over it.</summary>
    private static Mesh Face(Side side, int breach)
    {
        var hole = Cuts.Both[breach].Hole;
        var edge = FrontFace;
        var middle = (FaceLow + FaceHigh) / 2;
        // Each point goes straight out from the middle to the face's edge, and the ones nearest its corners go there.
        var outer = hole.Select(p =>
        {
            for (var j = 0; ; j++)
            {
                var (a, b) = (edge[j], edge[(j + 1) % edge.Length]);
                var (du, dv, eu, ev) = (p.U, p.V - middle, b.U - a.U, b.V - a.V);
                var across = du * ev - dv * eu;
                var way = (a.U * ev - (a.V - middle) * eu) / across;
                var along = (a.U * dv - (a.V - middle) * du) / across;
                if (way > 0 && along is >= -1e-9 and < 1)
                {
                    return (U: du * way, V: middle + dv * way);
                }
            }
        }).ToArray();
        foreach (var corner in edge)
        {
            outer[Enumerable.Range(0, outer.Length).MinBy(i => Math.Abs(outer[i].U - corner.U) + Math.Abs(outer[i].V - corner.V))] = corner;
        }

        var coat = CoatEnds(breach);
        int[] corners = [.. Enumerable.Range(0, hole.Length).Where(i => coat[i].IsCorner || Array.IndexOf(edge, outer[i]) >= 0)];
        return Collar(
            [.. corners.Select(i => side.At(outer[i].U, outer[i].V, FrontOut))],
            [.. corners.Select(i => side.At(coat[i].At.U, coat[i].At.V, FrontOut + 0.9 * TorchWay[i].Bent))],
            [.. corners.Select(i => side.At(coat[i].At.U + 3 * Cuts.Both[breach].Outwards[i].U, coat[i].At.V + 3 * Cuts.Both[breach].Outwards[i].V, FrontOut - 16 + 0.8 * TorchWay[i].Bent))]);
    }

    /// <summary>
    /// Metal that ran from the cut and froze: short thick runs down the front under the lower edge, drops that hang inside the upper one, and what has spattered on the beam under it.
    /// </summary>
    private static IEnumerable<Mesh> Beads(int breach, Side side)
    {
        var hole = Cuts.Both[breach].Hole;
        // Each: the point of the cut, how far on towards the next, how long and how thick. Most are where the torch stood still, by its spurs and corners.
        foreach (var (i, on, down, thick) in new[] { (32, 0.1, 62, 9), (34, 0.05, 48, 8), (35, 0.2, 84, 12), (38, 0.7, 70, 10) })
        {
            // They ran down the lip and on down the slope of the front, which goes in 117 mm while it goes down 68, and lie on it.
            var (at, _, across) = Run(i, on, down, 800);
            var foot = Math.Max(20, down * (0.8 + 0.5 * Chance(800 + i, breach)) - (at.V - FaceLow)) * 0.5;
            yield return Drop(4, thick, side.At(at.U, at.V + 5, FrontOut + 1), side.At((at.U + across) / 2, FaceLow + 2, FrontOut + 1.5), side.At(across, FaceLow - foot, FrontOut - 1.72 * foot + 0.3 * thick));
        }

        foreach (var (i, on, down, thick) in new[] { (32, 0.42, 21, 6), (36, 0.12, 24, 7), (39, 0.86, 22, 7) })
        {
            var (at, foot, across) = Run(i, on, down, 800);
            yield return Drop(side.At(at.U, at.V + 5, FrontOut + 1), side.At(across, foot, FrontOut + 3), thick);
        }

        // Inside the upper edge there is nothing for it to run down on.
        foreach (var (i, on, down, thick) in new[] { (12, 0.75, 22, 6), (13, 0.5, 52, 9) })
        {
            var (at, foot, across) = Run(i, on, down, 840);
            yield return Drop(side.At(at.U, at.V + 6, FrontOut - CutThick + 8), side.At(across, foot, FrontOut - CutThick + 4), thick);
        }

        ((double U, double V) At, double Foot, double Across) Run(int i, double on, double down, int number)
        {
            var at = Between(hole[i], hole[(i + 1) % hole.Length], on);
            return (at, at.V - down * (0.8 + 0.5 * Chance(number + i, breach)), at.U + 5 * (Chance(number + 20 + i, breach) - 0.5));
        }

        // Splashes that froze on the beam under it, to the right of where a lever may fall.
        for (var i = 0; i < 3; i++)
        {
            var at = side.At(60 + 140 * i + 60 * Chance(860 + i, breach), BaseHigh, 50 + 110 * Chance(870 + i, breach));
            yield return Rivet(Side.Level(at, side.Right), 0, 0, 11 + 17 * Chance(880 + i, breach), 5 + 5 * Chance(890 + i, breach));
        }
    }

    private static (double U, double V) Between((double U, double V) a, (double U, double V) b, double way) => (a.U + (b.U - a.U) * way, a.V + (b.V - a.V) * way);

    /// <summary>An outline with every point moved so far in, where a spur lets it.</summary>
    private static (double U, double V)[] Narrower((double U, double V)[] outline, double by) =>
        [.. outline.Select((p, i) =>
        {
            var (a, b) = (outline[(i + outline.Length - 1) % outline.Length], outline[(i + 1) % outline.Length]);
            static (double U, double V) Inwards((double U, double V) from, (double U, double V) to)
            {
                var (du, dv) = (to.U - from.U, to.V - from.V);
                var length = Math.Sqrt(du * du + dv * dv);
                return (-dv / length, du / length);
            }

            var (m, n) = (Inwards(a, p), Inwards(p, b));
            // At a sharp point no further than half as much again.
            var way = by / Math.Max(1 + m.U * n.U + m.V * n.V, 0.9);
            return (p.U + (m.U + n.U) * way, p.V + (m.V + n.V) * way);
        })];
}

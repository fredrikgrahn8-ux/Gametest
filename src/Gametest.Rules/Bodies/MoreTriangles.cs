using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>A form that bones hold. What it does not have of normals, tangents, places in the picture or colours is an empty list; of everything else there is one for each point.</summary>
/// <param name="Bones">Four for each point.</param>
/// <param name="Holds">How much each of those bones holds it, together 1.</param>
/// <param name="Triangles">Three points each.</param>
/// <param name="Shapes">The shapes that it has beside its own, each with a value for every point. They are only ever averaged, so it is all the same whether they are places or ways from the form's own.</param>
public sealed record SkinnedForm(Vector3[] At, Vector3[] Normals, Vector4[] Tangents, Vector2[] Uvs, Vector4[] Colours, int[] Bones, float[] Holds, int[] Triangles, IReadOnlyList<Vector3[]> Shapes);

/// <summary>
/// Stand-ins for forms that are not made yet, so that it can be measured what their triangles cost: a form that is there already, with its edges halved. It looks the same, for every new point lies in the middle of an edge.
/// </summary>
public static class MoreTriangles
{
    /// <summary>
    /// The same form with more triangles: the longest edge is halved first, on all the triangles that meet at it, also where a seam goes along it. Of edges as long as each other the one whose points come first in the form is taken,
    /// so the same form always gives the same. It has as many triangles as are asked for, or one less: where two meet at every edge there is no halving that gives one. (Only a form where more than two meet at each of its edges can
    /// lack more.)
    /// </summary>
    /// <param name="triangles">How many it shall have; no fewer than it has.</param>
    public static SkinnedForm Of(SkinnedForm form, int triangles)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(triangles, form.Triangles.Length / 3);
        if (form.Bones.Length != form.At.Length * Halved.BonesEach || form.Holds.Length != form.Bones.Length)
        {
            throw new ArgumentException($"four bones hold each point, but {form.At.Length} points have {form.Bones.Length} bones and {form.Holds.Length} holds", nameof(form));
        }

        var halved = new Halved(form);
        halved.Until(triangles);
        return halved.Form();
    }

    /// <summary>How many triangles each part of something is to have for all of it to have so many: each as many times more as the others.</summary>
    /// <param name="have">How many each has.</param>
    /// <param name="all">How many they shall have together; no fewer than they have.</param>
    public static int[] Share(IReadOnlyList<int> have, int all)
    {
        var now = have.Sum();
        ArgumentOutOfRangeException.ThrowIfLessThan(all, now);
        var shares = new int[have.Count];
        var (taken, given) = (0L, 0);
        for (var i = 0; i < have.Count; i++)
        {
            // By what is given so far, so that what is rounded off one comes to the next.
            taken += have[i];
            shares[i] = (int)(taken * all / now) - given;
            given += shares[i];
        }

        return shares;
    }

    /// <summary>The same form with its triangles in another order, and its points in the order that those ask for them, which is how a card reads them fastest. A point that no triangle has is left out.</summary>
    /// <param name="triangles">The form's own triangles in the order that they are to be drawn.</param>
    public static SkinnedForm InOrder(SkinnedForm form, int[] triangles)
    {
        var to = new Dictionary<int, int>();
        var from = new List<int>();
        var ordered = new int[triangles.Length];
        for (var corner = 0; corner < triangles.Length; corner++)
        {
            if (!to.TryGetValue(triangles[corner], out var at))
            {
                to[triangles[corner]] = at = from.Count;
                from.Add(triangles[corner]);
            }

            ordered[corner] = at;
        }

        T[] Points<T>(T[] all, int each = 1) => all.Length == 0 ? [] : [.. from.SelectMany(point => all.AsSpan(point * each, each).ToArray())];
        return new(Points(form.At), Points(form.Normals), Points(form.Tangents), Points(form.Uvs), Points(form.Colours), Points(form.Bones, Halved.BonesEach), Points(form.Holds, Halved.BonesEach), ordered, [.. form.Shapes.Select(s => Points(s))]);
    }

    /// <summary>A form while it is being halved.</summary>
    private sealed class Halved
    {
        public const int BonesEach = 4;

        private readonly List<Vector3> at;
        private readonly List<Vector3> normals;
        private readonly List<Vector4> tangents;
        private readonly List<Vector2> uvs;
        private readonly List<Vector4> colours;
        private readonly List<int> bones;
        private readonly List<float> holds;
        private readonly List<int> triangles;
        private readonly List<Vector3>[] shapes;

        // Which triangle is drawn after each. A new half comes right after the one it is cut from: a card remembers the last few points it has worked out, and neighbours far apart in the list would cost more than their number.
        private readonly List<int> after;

        // Points in the same place are one place, whatever else tells them apart: an edge goes between two places, so the two sides of a seam are one edge.
        private readonly List<int> places = [];
        private int placeCount;

        // The triangles at each edge, and the edges that are there or have been, the longest first.
        private readonly Dictionary<(int Low, int High), List<int>> edges = [];
        private readonly PriorityQueue<(int Low, int High), (float Length, int Low, int High)> longest = new(Comparer<(float Length, int Low, int High)>.Create((a, b) =>
            b.Length.CompareTo(a.Length) is var longer and not 0 ? longer : (a.Low, a.High).CompareTo((b.Low, b.High))));

        public Halved(SkinnedForm form)
        {
            (at, normals, tangents, uvs, colours) = ([.. form.At], [.. form.Normals], [.. form.Tangents], [.. form.Uvs], [.. form.Colours]);
            (bones, holds, triangles) = ([.. form.Bones], [.. form.Holds], [.. form.Triangles]);
            shapes = [.. form.Shapes.Select(s => s.ToList())];
            after = [.. Enumerable.Range(1, triangles.Count / 3)];

            var known = new Dictionary<Vector3, int>();
            foreach (var point in at)
            {
                if (!known.TryGetValue(point, out var place))
                {
                    known[point] = place = placeCount++;
                }

                places.Add(place);
            }

            for (var corner = 0; corner < triangles.Count; corner += 3)
            {
                var (a, b, c) = (triangles[corner], triangles[corner + 1], triangles[corner + 2]);
                // One with two corners in the same place has no surface, so it stays as it is.
                if (places[a] != places[b] && places[b] != places[c] && places[c] != places[a])
                {
                    Meet(corner / 3, a, b);
                    Meet(corner / 3, b, c);
                    Meet(corner / 3, c, a);
                }
            }
        }

        public void Until(int count)
        {
            while (triangles.Count / 3 < count && longest.TryDequeue(out var edge, out _))
            {
                // An edge that would give too many is left for good: what is still to be given only becomes less.
                if ((triangles.Count / 3) + edges[edge].Count <= count)
                {
                    Halve(edge);
                }
            }
        }

        public SkinnedForm Form() => new([.. at], [.. normals], [.. tangents], [.. uvs], [.. colours], [.. bones], [.. holds], InOrder(), [.. shapes.Select(s => s.ToArray())]);

        private int[] InOrder()
        {
            var ordered = new int[triangles.Count];
            for (var (triangle, to) = (0, 0); to < ordered.Length; triangle = after[triangle], to += 3)
            {
                triangles.CopyTo(triangle * 3, ordered, to, 3);
            }

            return ordered;
        }

        private void Halve((int Low, int High) edge)
        {
            edges.Remove(edge, out var around);
            var middlePlace = placeCount++;
            // One new point for both triangles where they share the edge's points, and one for each side of a seam.
            var middles = new Dictionary<(int, int), int>();
            foreach (var triangle in around!)
            {
                var corner = triangle * 3;
                while (Edge(triangles[corner], triangles[Next(corner)]) != edge)
                {
                    corner++;
                }

                var (from, to, across) = (triangles[corner], triangles[Next(corner)], triangles[Next(Next(corner))]);
                var ends = (Math.Min(from, to), Math.Max(from, to));
                if (!middles.TryGetValue(ends, out var middle))
                {
                    middles[ends] = middle = Between(ends.Item1, ends.Item2);
                    places.Add(middlePlace);
                }

                // The triangle keeps the half at its first corner, and a new one takes the other.
                var other = triangles.Count / 3;
                triangles[Next(corner)] = middle;
                triangles.AddRange([middle, to, across]);
                after.Add(after[triangle]);
                after[triangle] = other;

                var leaves = edges[Edge(to, across)];
                leaves[leaves.IndexOf(triangle)] = other;
                Meet(triangle, from, middle);
                Meet(other, middle, to);
                Meet(triangle, middle, across);
                Meet(other, middle, across);
            }
        }

        private static int Next(int corner) => corner % 3 == 2 ? corner - 2 : corner + 1;

        private (int Low, int High) Edge(int a, int b) => (Math.Min(places[a], places[b]), Math.Max(places[a], places[b]));

        private void Meet(int triangle, int a, int b)
        {
            var edge = Edge(a, b);
            if (!edges.TryGetValue(edge, out var around))
            {
                edges[edge] = around = [];
                longest.Enqueue(edge, (Vector3.DistanceSquared(at[a], at[b]), edge.Low, edge.High));
            }

            around.Add(triangle);
        }

        /// <summary>A new point in the middle of two, with the mean of all that they have.</summary>
        private int Between(int a, int b)
        {
            at.Add((at[a] + at[b]) / 2);
            if (normals.Count > 0)
            {
                normals.Add(Way(normals[a], normals[b]));
            }

            if (tangents.Count > 0)
            {
                // The last number only tells which way the picture is turned: one or the other, never between.
                var (one, other) = (tangents[a], tangents[b]);
                var way = Way(new(one.X, one.Y, one.Z), new(other.X, other.Y, other.Z));
                tangents.Add(new Vector4(way, one.W));
            }

            if (uvs.Count > 0)
            {
                uvs.Add((uvs[a] + uvs[b]) / 2);
            }

            if (colours.Count > 0)
            {
                colours.Add((colours[a] + colours[b]) / 2);
            }

            foreach (var shape in shapes)
            {
                shape.Add((shape[a] + shape[b]) / 2);
            }

            Hold(a, b);
            return at.Count - 1;
        }

        /// <summary>The way between two ways, as long as they: 1.</summary>
        private static Vector3 Way(Vector3 a, Vector3 b)
        {
            var sum = a + b;
            return sum.LengthSquared() > 1e-12f ? Vector3.Normalize(sum) : a;
        }

        /// <summary>The bones of both hold the new point, each half as much; of more than four the strongest, and then as much more that they hold it wholly.</summary>
        private void Hold(int a, int b)
        {
            Span<(int Bone, float Hold)> all = stackalloc (int, float)[BonesEach * 2];
            var count = 0;
            for (var i = 0; i < BonesEach * 2; i++)
            {
                var from = ((i < BonesEach ? a : b) * BonesEach) + (i % BonesEach);
                if (holds[from] <= 0)
                {
                    continue;
                }

                var known = 0;
                while (known < count && all[known].Bone != bones[from])
                {
                    known++;
                }

                all[known] = (bones[from], (known < count ? all[known].Hold : 0) + holds[from]);
                count = Math.Max(count, known + 1);
            }

            // In the same order whichever way the edge is gone along: the two sides of a seam must be held alike to the last bit.
            all[..count].Sort((x, y) => y.Hold.CompareTo(x.Hold) is var firmer and not 0 ? firmer : x.Bone.CompareTo(y.Bone));
            count = Math.Min(count, BonesEach);
            var sum = 0f;
            foreach (var (_, hold) in all[..count])
            {
                sum += hold;
            }

            for (var i = 0; i < BonesEach; i++)
            {
                bones.Add(i < count ? all[i].Bone : 0);
                holds.Add(i < count ? all[i].Hold / sum : 0);
            }
        }
    }
}

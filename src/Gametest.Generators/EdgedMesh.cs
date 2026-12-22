using System.Runtime.CompilerServices;

namespace Gametest.Generators;

/// <summary>
/// A mesh whose every point knows how near the closest sharp edges are, for a shader that wears them. Each triangle has
/// three vertices of its own, in the order of the mesh's indices, with the mesh's own positions and normals; so the mesh
/// needs no indices, and vertex 3 * t + k is corner k of triangle t. Lengths are in metres.
/// </summary>
/// <remarks>
/// <para>
/// A triangle knows up to <see cref="EdgesPerTriangle"/> sharp edges: those of its whole side, not only its own, that come
/// within <see cref="Reach"/> of it. The side goes on over every edge that is not sharp, laid out flat, so that two
/// triangles of one side give a point between them the same distances. For each edge there are four numbers. How far the
/// point is <i>in</i> from the edge's line, and how far <i>along</i> it from the edge's middle, change evenly over
/// the triangle, so that a shader may let them be interpolated; the edge's half length, and what is beyond it, are
/// the same for the whole triangle and must not be interpolated. The distance to the edge is then
/// <c>length(vec2(in, max(abs(along) - half, 0)))</c>, exact at every pixel.
/// </para>
/// <para>
/// What is beyond an edge is a whole number, exact in a float: the normal of the flat face there, and the sign tells the
/// edge's kind. 0 is no edge; it is positive where the surface bends outwards over the edge, and negative in an inward
/// corner. The normal is folded onto a square (octahedral): with n divided by |x| + |y| + |z|, the square's point is
/// (x, y), or where z is negative (1 - |y|, 1 - |x|) with the signs of x and y. Each of its coordinates, -1 to 1, is a
/// step from 0 to <see cref="NormalSteps"/>, and the number is 1 + first + (<see cref="NormalSteps"/> + 1) * second. A
/// shader must split it with a division of whole numbers. A graphics card may divide floats by multiplying with a
/// rounded inverse, and then floor() comes out one too high where the first step is the last: the normal's x turns round.
/// </para>
/// <para>
/// A distance of <see cref="Reach"/> or more says only that no sharp edge is nearer than the reach. An edge that is not
/// there has the distance <see cref="Far"/> everywhere. Where more edges than there is room for come within the reach,
/// they are left out one by one: each time the one without which the distance to the nearest edge of its kind changes
/// least, where it changes most.
/// </para>
/// </remarks>
/// <param name="Positions">Three floats a vertex.</param>
/// <param name="Normals">Three floats a vertex: the mesh's own, so that what looks smooth stays so.</param>
/// <param name="EdgesOneAndTwo">Four floats a vertex, to be interpolated: in and along for the first edge, then for the second.</param>
/// <param name="EdgesThreeAndFour">The same for the third and the fourth.</param>
/// <param name="HalfLengths">Four floats a vertex, the same at a triangle's three: each edge's half length.</param>
/// <param name="FacesBeyond">Four floats a vertex, the same at a triangle's three: what is beyond each edge.</param>
public sealed record EdgedMesh(
    float[] Positions,
    float[] Normals,
    float[] EdgesOneAndTwo,
    float[] EdgesThreeAndFour,
    float[] HalfLengths,
    float[] FacesBeyond)
{
    /// <summary>How near a triangle a sharp edge must come for the triangle to know it.</summary>
    public const float Reach = 0.003f;

    /// <summary>The most sharp edges that a triangle knows.</summary>
    public const int EdgesPerTriangle = 4;

    /// <summary>The distance to an edge that is not there.</summary>
    public const float Far = 1f;

    /// <summary>The steps of a folded normal's coordinate. They are even in number, so that the axes are exact.</summary>
    public const int NormalSteps = 4094;

    // As in Loft: an angle this close under the crease, in degrees, counts as at it.
    private const double CreaseRounding = 0.05;

    // The square of how far two normals at one point may be apart and still be the same.
    private const double SameNormal = 1e-8;

    /// <summary>
    /// The mesh with its edges. An edge is sharp when the flat faces of its two triangles meet at
    /// <paramref name="creaseDegrees"/> or more, unless the mesh's own normals run smoothly over it from end to end, as
    /// round a pin of eight sides: that is a round surface, however coarse. So are a corner in the profile of a
    /// <see cref="Lathe"/> and the edges of <see cref="Extrude.RimmedPrism"/>, whose normals are bent to look round.
    /// </summary>
    /// <param name="mesh">Closed, as <see cref="ShapeChecks.IsClosed"/> tells; it may be of several closed pieces.</param>
    /// <param name="creaseDegrees">The angle from which an edge is sharp, over 0 and at most 180.</param>
    /// <exception cref="ArgumentException">The mesh is not closed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The crease is not over 0 and at most 180 degrees.</exception>
    public static EdgedMesh Of(Mesh mesh, float creaseDegrees)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (!(creaseDegrees is > 0 and <= 180))
        {
            throw new ArgumentOutOfRangeException(nameof(creaseDegrees), creaseDegrees, "A crease is over 0 and at most 180 degrees.");
        }

        if (!ShapeChecks.IsClosed(mesh))
        {
            throw new ArgumentException("Only a closed mesh has two faces at every edge.", nameof(mesh));
        }

        var surface = new Surface(mesh, creaseDegrees);
        var count = mesh.Indices.Length;
        var edged = new EdgedMesh(
            new float[count * 3], new float[count * 3], new float[count * 4], new float[count * 4], new float[count * 4], new float[count * 4]);
        for (var i = 0; i < count; i++)
        {
            Array.Copy(mesh.Positions, mesh.Indices[i] * 3, edged.Positions, i * 3, 3);
            Array.Copy(mesh.Normals, mesh.Indices[i] * 3, edged.Normals, i * 3, 3);
        }

        var search = new Search(surface);
        for (var t = 0; t < count / 3; t++)
        {
            edged.Write(t, search.Near(t), search.Corners);
        }

        return edged;
    }

    private void Write(int triangle, List<Line> lines, Flat[] corners)
    {
        for (var slot = 0; slot < EdgesPerTriangle; slot++)
        {
            var inAndAlong = slot < 2 ? EdgesOneAndTwo : EdgesThreeAndFour;
            for (var k = 0; k < 3; k++)
            {
                var vertex = (3 * triangle + k) * 4;
                if (slot < lines.Count)
                {
                    var line = lines[slot];
                    inAndAlong[vertex + slot % 2 * 2] = (float)line.In(corners[k]);
                    inAndAlong[vertex + slot % 2 * 2 + 1] = (float)line.Along(corners[k]);
                    HalfLengths[vertex + slot] = (float)line.Half;
                    FacesBeyond[vertex + slot] = line.Outward ? Fold(line.Beyond) : -Fold(line.Beyond);
                }
                else
                {
                    inAndAlong[vertex + slot % 2 * 2] = Far;
                }
            }
        }
    }

    private static int Fold(Vec n)
    {
        var scale = 1 / (Math.Abs(n.X) + Math.Abs(n.Y) + Math.Abs(n.Z));
        var (x, y) = (n.X * scale, n.Y * scale);
        if (n.Z < 0)
        {
            (x, y) = ((1 - Math.Abs(y)) * (x < 0 ? -1 : 1), (1 - Math.Abs(x)) * (y < 0 ? -1 : 1));
        }

        return 1 + Step(x) + (NormalSteps + 1) * Step(y);

        static int Step(double value) => (int)Math.Floor((value + 1) / 2 * NormalSteps + 0.5);
    }

    /// <summary>A point in the plane of the triangle whose edges are looked for.</summary>
    private readonly record struct Flat(double X, double Y)
    {
        public static Flat operator +(Flat a, Flat b) => new(a.X + b.X, a.Y + b.Y);

        public static Flat operator -(Flat a, Flat b) => new(a.X - b.X, a.Y - b.Y);

        public static Flat operator *(Flat a, double scale) => new(a.X * scale, a.Y * scale);

        public double Dot(Flat b) => X * b.X + Y * b.Y;

        /// <summary>Positive when b is to the left of this.</summary>
        public double Cross(Flat b) => X * b.Y - Y * b.X;

        public double Length() => Math.Sqrt(Dot(this));
    }

    /// <summary>A sharp edge in that plane: its middle and direction, with the side it belongs to on its left.</summary>
    private readonly record struct Line(Flat Middle, Flat Way, double Half, bool Outward, Vec Beyond)
    {
        public double In(Flat p) => Way.Cross(p - Middle);

        public double Along(Flat p) => Way.Dot(p - Middle);
    }

    /// <summary>The mesh's triangles, and what is beyond each of their sides. Side 3 * t + k runs from corner k of triangle t to the next.</summary>
    private sealed class Surface
    {
        private readonly Vec[] points;
        private readonly Vec[] normals;

        public Surface(Mesh mesh, double creaseDegrees)
        {
            var (indices, welded) = (mesh.Indices, ShapeChecks.Weld(mesh));
            points = new Vec[indices.Length];
            normals = new Vec[indices.Length / 3];
            var sides = new Dictionary<(int From, int To), int>(indices.Length);
            for (var side = 0; side < indices.Length; side++)
            {
                points[side] = At(mesh.Positions, indices[side]);
                sides.Add((welded[indices[side]], welded[indices[Next(side)]]), side);
            }

            for (var t = 0; t < normals.Length; t++)
            {
                normals[t] = (points[3 * t + 1] - points[3 * t]).Cross(points[3 * t + 2] - points[3 * t]).Unit();
            }

            var smoothOver = Math.Cos(Math.Max(creaseDegrees - CreaseRounding, 0) * Math.PI / 180);
            Across = new int[indices.Length];
            Sharp = new bool[indices.Length];
            for (var side = 0; side < indices.Length; side++)
            {
                var other = sides[(welded[indices[Next(side)]], welded[indices[side]])];
                Across[side] = other;
                Sharp[side] = Normal(side).Dot(Normal(other)) <= smoothOver
                    && !(Alike(mesh, side, Next(other)) && Alike(mesh, Next(side), other));
            }
        }

        public int Triangles => normals.Length;

        /// <summary>The same edge as a side of the triangle beyond it.</summary>
        public int[] Across { get; }

        public bool[] Sharp { get; }

        public static int Next(int side) => side % 3 == 2 ? side - 2 : side + 1;

        /// <summary>Where the side starts.</summary>
        public Vec Start(int side) => points[side];

        /// <summary>The normal of the side's triangle, of length one.</summary>
        public Vec Normal(int side) => normals[side / 3];

        /// <summary>Whether the triangle beyond the side bends away from this one's front.</summary>
        public bool Outward(int side)
        {
            var apex = points[Next(Next(Across[side]))];
            return (apex - points[side]).Dot(Normal(side)) < 0;
        }

        private static bool Alike(Mesh mesh, int corner, int other)
        {
            var apart = At(mesh.Normals, mesh.Indices[corner]) - At(mesh.Normals, mesh.Indices[other]);
            return apart.Dot(apart) < SameNormal;
        }

        private static Vec At(float[] values, int vertex) => new(values[vertex * 3], values[vertex * 3 + 1], values[vertex * 3 + 2]);
    }

    /// <summary>Looks for the sharp edges near one triangle after another; its lists are used again for each.</summary>
    /// <remarks>
    /// The methods that are called most are compiled in full at once. Left to itself .NET does so only after some ten
    /// carbines, and until then each takes several times as long.
    /// </remarks>
    private sealed class Search(Surface surface)
    {
        private readonly List<Line> lines = [];
        private readonly Queue<(int Side, Flat From, Flat To)> ahead = [];

        // The last triangle that each triangle was reached from, and each edge, by the lower of its two sides.
        private readonly int[] reached = NoTriangle(surface.Triangles);
        private readonly int[] seen = NoTriangle(surface.Triangles * 3);

        private readonly List<Flat> samples = [];
        private readonly List<int> kept = [];
        private List<Flat> polygon = [];
        private List<Flat> cut = [];
        private double[] distances = [];

        /// <summary>The corners of the last triangle asked for, in its own plane.</summary>
        public Flat[] Corners { get; } = new Flat[3];

        /// <summary>The sharp edges to keep for a triangle, laid out in its plane. Its own come first.</summary>
        public List<Line> Near(int triangle)
        {
            lines.Clear();
            ahead.Clear();
            var side = 3 * triangle;
            var along = surface.Start(side + 1) - surface.Start(side);
            var right = along.Unit();
            var up = surface.Normal(side).Cross(right);
            var toApex = surface.Start(side + 2) - surface.Start(side);
            Corners[0] = default;
            Corners[1] = new Flat(along.Length(), 0);
            Corners[2] = new Flat(toApex.Dot(right), toApex.Dot(up));
            reached[triangle] = triangle;
            for (var k = 0; k < 3; k++)
            {
                Meet(triangle, side + k, Corners[k], Corners[(k + 1) % 3]);
            }

            while (ahead.TryDequeue(out var step))
            {
                Enter(triangle, step.Side, step.From, step.To);
            }

            if (lines.Count > EdgesPerTriangle)
            {
                LeaveOut();
            }

            return lines;
        }

        private static int[] NoTriangle(int count)
        {
            var none = new int[count];
            Array.Fill(none, -1);
            return none;
        }

        /// <summary>Takes a side with the triangle it belongs to on its left: a sharp one is kept, over another the way goes on.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void Meet(int triangle, int side, Flat from, Flat to)
        {
            var other = surface.Across[side];
            var edge = Math.Min(side, other);
            if ((surface.Sharp[side] ? seen[edge] : reached[other / 3]) == triangle || !(ToTriangle(from, to) < Reach))
            {
                return;
            }

            if (surface.Sharp[side])
            {
                seen[edge] = triangle;
                var way = to - from;
                var length = way.Length();
                lines.Add(new Line((from + to) * 0.5, way * (1 / length), length / 2, surface.Outward(side), surface.Normal(other)));
            }
            else
            {
                ahead.Enqueue((other, to, from));
            }
        }

        /// <summary>Lays the triangle with this side out in the plane, to the left of the side.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void Enter(int triangle, int side, Flat from, Flat to)
        {
            if (reached[side / 3] == triangle)
            {
                return;
            }

            reached[side / 3] = triangle;
            var second = Surface.Next(side);
            var third = Surface.Next(second);
            var start = surface.Start(side);
            var way = (surface.Start(second) - start).Unit();
            var toApex = surface.Start(third) - start;
            var flat = to - from;
            var right = flat * (1 / flat.Length());
            var up = new Flat(-right.Y, right.X);
            var apex = from + right * toApex.Dot(way) + up * way.Cross(toApex).Length();
            Meet(triangle, second, to, apex);
            Meet(triangle, third, apex, from);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private double ToTriangle(Flat from, Flat to)
        {
            if (Within(from) || Within(to))
            {
                return 0;
            }

            var least = double.PositiveInfinity;
            for (var k = 0; k < 3; k++)
            {
                least = Math.Min(least, Between(from, to, Corners[k], Corners[(k + 1) % 3]));
            }

            return least;
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private bool Within(Flat p)
        {
            for (var k = 0; k < 3; k++)
            {
                if ((Corners[(k + 1) % 3] - Corners[k]).Cross(p - Corners[k]) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static double Between(Flat a, Flat b, Flat c, Flat d)
        {
            if ((b - a).Cross(c - a) * (b - a).Cross(d - a) < 0 && (d - c).Cross(a - c) * (d - c).Cross(b - c) < 0)
            {
                return 0;
            }

            return Math.Min(Math.Min(ToSegment(a, c, d), ToSegment(b, c, d)), Math.Min(ToSegment(c, a, b), ToSegment(d, a, b)));
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static double ToSegment(Flat p, Flat a, Flat b)
        {
            var way = b - a;
            return (a + way * Math.Clamp((p - a).Dot(way) / way.Dot(way), 0, 1) - p).Length();
        }

        /// <summary>
        /// Leaves out edges until there is room for the rest. The distances are compared at points in the parts of the
        /// triangle that are within the reach of each edge, where they matter.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void LeaveOut()
        {
            samples.Clear();
            foreach (var line in lines)
            {
                Sample(line);
            }

            // Edge by edge, the distance at each of the points.
            if (distances.Length < lines.Count * samples.Count)
            {
                distances = new double[2 * lines.Count * samples.Count];
            }

            for (var i = 0; i < lines.Count; i++)
            {
                // Written out here, not in Line: it is what most of the time goes to.
                var (middle, way, half, _, _) = lines[i];
                for (var s = 0; s < samples.Count; s++)
                {
                    var p = samples[s];
                    var (x, y) = (p.X - middle.X, p.Y - middle.Y);
                    var inwards = way.X * y - way.Y * x;
                    var past = Math.Max(Math.Abs(way.X * x + way.Y * y) - half, 0);
                    distances[i * samples.Count + s] = Math.Min(Math.Sqrt(inwards * inwards + past * past), Reach);
                }
            }

            kept.Clear();
            kept.AddRange(Enumerable.Range(0, lines.Count));
            while (kept.Count > EdgesPerTriangle)
            {
                kept.RemoveAt(LeastMissed());
            }

            // They are in the order they were found, so that none is written over before it is moved.
            for (var slot = 0; slot < kept.Count; slot++)
            {
                lines[slot] = lines[kept[slot]];
            }

            lines.RemoveRange(kept.Count, lines.Count - kept.Count);
        }

        /// <summary>Which of the kept edges changes the distance to the nearest of its kind least, where it changes most.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private int LeastMissed()
        {
            var missed = new double[kept.Count];
            for (var s = 0; s < samples.Count; s++)
            {
                // The nearest outward edge and the nearest inward one, and how far off the next of each is.
                var (outward, first, second) = (-1, (double)Reach, (double)Reach);
                var (inward, firstInward, secondInward) = (-1, (double)Reach, (double)Reach);
                for (var i = 0; i < missed.Length; i++)
                {
                    var distance = distances[kept[i] * samples.Count + s];
                    if (lines[kept[i]].Outward)
                    {
                        if (distance < first)
                        {
                            (outward, first, second) = (i, distance, first);
                        }
                        else if (distance < second)
                        {
                            second = distance;
                        }
                    }
                    else if (distance < firstInward)
                    {
                        (inward, firstInward, secondInward) = (i, distance, firstInward);
                    }
                    else if (distance < secondInward)
                    {
                        secondInward = distance;
                    }
                }

                if (outward >= 0)
                {
                    missed[outward] = Math.Max(missed[outward], second - first);
                }

                if (inward >= 0)
                {
                    missed[inward] = Math.Max(missed[inward], secondInward - firstInward);
                }
            }

            return Array.IndexOf(missed, missed.Min());
        }

        /// <summary>Points spread over the part of the triangle that is within the reach of a line.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void Sample(Line line)
        {
            polygon.Clear();
            polygon.AddRange(Corners);
            var inwards = new Flat(-line.Way.Y, line.Way.X);
            Cut(line.Middle, inwards, Reach);
            Cut(line.Middle, inwards * -1, Reach);
            Cut(line.Middle, line.Way, line.Half + Reach);
            Cut(line.Middle, line.Way * -1, line.Half + Reach);
            if (polygon.Count == 0)
            {
                return;
            }

            var sum = default(Flat);
            foreach (var p in polygon)
            {
                sum += p;
            }

            var middle = sum * (1.0 / polygon.Count);
            samples.Add(middle);
            for (var i = 0; i < polygon.Count; i++)
            {
                var (p, q) = (polygon[i], polygon[(i + 1) % polygon.Count]);
                samples.Add(p);
                samples.Add((p + q) * 0.5);
                samples.Add((p + middle) * 0.5);
            }
        }

        /// <summary>Keeps the part of the polygon that is no further than the limit from a point along a direction.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void Cut(Flat from, Flat way, double limit)
        {
            cut.Clear();
            for (var i = 0; i < polygon.Count; i++)
            {
                var (p, q) = (polygon[i], polygon[(i + 1) % polygon.Count]);
                var (leftP, leftQ) = (limit - way.Dot(p - from), limit - way.Dot(q - from));
                if (leftP >= 0)
                {
                    cut.Add(p);
                }

                if ((leftP > 0 && leftQ < 0) || (leftP < 0 && leftQ > 0))
                {
                    cut.Add(p + (q - p) * (leftP / (leftP - leftQ)));
                }
            }

            (polygon, cut) = (cut, polygon);
        }
    }
}

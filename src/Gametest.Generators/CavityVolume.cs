using System.Numerics;
using System.Runtime.CompilerServices;

namespace Gametest.Generators;

/// <summary>
/// A small three-dimensional grid round a whole form that says how much of the surroundings of each place is filled:
/// about half on a flat side, less at an outward corner and on a thin part, and more in a crevice, where dirt gathers.
/// It is asked for at the surface, between the cells' middles.
/// </summary>
/// <remarks>
/// The surroundings are a smooth average of what is filled, which weighs most close by and nothing from the radius on. A
/// seam is therefore seen on what is down in it, not on the sides next to it: they keep about half.
/// </remarks>
/// <param name="Filled">
/// A byte a cell, 0 for nothing filled and 255 for all, with x fastest, then y, then z: a three-dimensional texture of one
/// channel, slice by slice.
/// </param>
/// <param name="CountX">Cells along x.</param>
/// <param name="CountY">Cells along y.</param>
/// <param name="CountZ">Cells along z.</param>
/// <param name="Origin">
/// The grid's lowest corner, in metres: the outer corner of the first cell, not its middle. A place p is at
/// (p - Origin) / (Cell * counts) in the texture. The grid reaches at least a cell outside the form.
/// </param>
/// <param name="Cell">The side of a cell, in metres.</param>
public sealed record CavityVolume(byte[] Filled, int CountX, int CountY, int CountZ, Vector3 Origin, float Cell)
{
    // The most cells along an axis: all that Vulkan and OpenGL ES 3 promise for a three-dimensional texture, though most
    // cards take 2,048. So few that their number, and the bytes of a texture of four channels, can be counted in an int.
    private const int MostCells = 256;

    // Rays through a cell, each way. They run along x, the way a weapon is longest.
    private const int Rays = 4;

    /// <summary>The grid round the parts together. Where parts overlap, or a part is inside another, it is filled once.</summary>
    /// <param name="parts">Closed meshes, as <see cref="ShapeChecks.IsClosed"/> tells, wound outwards. They may overlap.</param>
    /// <param name="cell">The side of a cell, in metres.</param>
    /// <param name="radius">How far the surroundings reach, in metres: more than a cell.</param>
    /// <exception cref="ArgumentException">
    /// There is no part, or one is wound inwards, or a ray through one comes in but not out: it is not closed.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The cell is not a length, or so small that there are over 256 along an axis; or the radius is not over a cell.
    /// </exception>
    public static CavityVolume Of(IReadOnlyList<Mesh> parts, float cell, float radius)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (!parts.Any(p => p.Indices.Length > 0))
        {
            throw new ArgumentException("A grid needs a part to go round.", nameof(parts));
        }

        // Written so that a NaN is refused.
        if (!(cell > 0 && float.IsFinite(cell)))
        {
            throw new ArgumentOutOfRangeException(nameof(cell), cell, "A cell has a length.");
        }

        if (!(radius > cell && float.IsFinite(radius)))
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "The surroundings reach further than a cell.");
        }

        if (parts.Any(p => p.Indices.Length > 0 && ShapeChecks.SignedVolume(p) <= 0))
        {
            throw new ArgumentException("A part is wound inwards: it would be a hole, and not filled.", nameof(parts));
        }

        var (x, y, z) = (Span(parts, 0, cell), Span(parts, 1, cell), Span(parts, 2, cell));
        var cells = new Rasteriser(x, y, z, cell).Fill(parts);
        cells = Averaged(cells, x.Count, y.Count, z.Count, Weights(cell, radius));
        var filled = new byte[cells.Length];
        for (var i = 0; i < filled.Length; i++)
        {
            filled[i] = (byte)(cells[i] * 255 + 0.5);
        }

        return new CavityVolume(filled, x.Count, y.Count, z.Count, new Vector3((float)x.Low, (float)y.Low, (float)z.Low), cell);
    }

    /// <summary>The cells along an axis: at least one outside the parts at each end, and as much over at both.</summary>
    private static (double Low, int Count) Span(IReadOnlyList<Mesh> parts, int axis, double cell)
    {
        var (min, max) = (double.PositiveInfinity, double.NegativeInfinity);
        foreach (var part in parts)
        {
            for (var i = axis; i < part.Positions.Length; i += 3)
            {
                min = Math.Min(min, part.Positions[i]);
                max = Math.Max(max, part.Positions[i]);
            }
        }

        var count = Math.Ceiling((max - min) / cell) + 2;
        return count <= MostCells
            ? ((min + max) / 2 - count * cell / 2, (int)count)
            : throw new ArgumentOutOfRangeException(nameof(cell), cell, "The cells are too small for the form.");
    }

    /// <summary>How much a cell counts for one so many cells away along an axis, from itself on: a smooth hill that ends at the radius.</summary>
    private static double[] Weights(double cell, double radius)
    {
        var weights = new List<double>();
        for (var i = 0; i * cell < radius; i++)
        {
            var part = i * cell / radius;
            weights.Add((1 - part * part) * (1 - part * part));
        }

        var sum = 2 * weights.Sum() - weights[0];
        return [.. weights.Select(w => w / sum)];
    }

    /// <summary>Every cell's average with its neighbours along x, y and z in turn. Outside the grid nothing is filled.</summary>
    private static double[] Averaged(double[] cells, int countX, int countY, int countZ, double[] weights)
    {
        var (from, to) = (cells, new double[cells.Length]);
        foreach (var (step, count) in new[] { (1, countX), (countX, countY), (countX * countY, countZ) })
        {
            // A line of cells side by side is averaged at once: along x of one cell, else of all that lie before the next step.
            for (var block = 0; block < from.Length; block += step * count)
            {
                for (var i = 0; i < count; i++)
                {
                    var row = to.AsSpan(block + i * step, step);
                    row.Clear();
                    for (var k = 1 - weights.Length; k < weights.Length; k++)
                    {
                        if (i + k >= 0 && i + k < count)
                        {
                            Add(row, from.AsSpan(block + (i + k) * step, step), weights[Math.Abs(k)]);
                        }
                    }
                }
            }

            (from, to) = (to, from);
        }

        return from;
    }

    // Compiled in full at once: see EdgedMesh's search.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void Add(Span<double> row, ReadOnlySpan<double> other, double weight)
    {
        for (var i = 0; i < row.Length; i++)
        {
            row[i] += weight * other[i];
        }
    }

    /// <summary>
    /// Tells how much of each cell is inside the parts, by rays along x: exactly along each ray, from where it comes in to
    /// where it goes out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A ray is inside while it has come into more surfaces than it has gone out of, so that closed parts may overlap as
    /// they like. For that no ray may slip between two triangles or meet both. Across the rays the points are therefore
    /// rounded to the same steps as <see cref="ShapeChecks"/> welds them by, in whole numbers, and which side of an edge a
    /// ray is on is worked out without rounding; a ray on the very edge belongs to one of its two triangles.
    /// </para>
    /// <para>
    /// The four times four rays of a cell are set so that they are at sixteen different heights and at sixteen different
    /// widths: a side along x that is level or upright is placed to a sixteenth of a cell, not to a fourth. One that leans
    /// at 45 degrees across the rays meets several at once, and is placed only to about 0.22 of a cell: with cells of a
    /// third of the radius such a flat side has from 0.47 to 0.53, and not just a half.
    /// </para>
    /// </remarks>
    private sealed class Rasteriser((double Low, int Count) x, (double Low, int Count) y, (double Low, int Count) z, double cell)
    {
        private const double StepsPerMetre = 1 / ShapeChecks.WeldMetres;

        private readonly List<(int Ray, int Turn, double At)> crossings = [];

        // Where the rays are, in half steps and at odd ones; by the ray's row and by its place in the cell the other way.
        private readonly long[,] heights = Places(y, cell);
        private readonly long[,] widths = Places(z, cell);

        public double[] Fill(IReadOnlyList<Mesh> parts)
        {
            foreach (var part in parts)
            {
                for (var t = 0; t < part.Indices.Length; t += 3)
                {
                    Cross(At(part, t), At(part, t + 1), At(part, t + 2));
                }
            }

            // Ray by ray.
            var starts = new int[heights.GetLength(0) * widths.GetLength(0) + 1];
            foreach (var crossing in crossings)
            {
                starts[crossing.Ray + 1]++;
            }

            for (var ray = 1; ray < starts.Length; ray++)
            {
                starts[ray] += starts[ray - 1];
            }

            var next = (int[])starts.Clone();
            var sorted = new (double At, int Turn)[crossings.Count];
            foreach (var (ray, turn, at) in crossings)
            {
                sorted[next[ray]++] = (at, turn);
            }

            var filled = new double[x.Count * y.Count * z.Count];
            for (var ray = 0; ray < starts.Length - 1; ray++)
            {
                var row = filled.AsSpan(x.Count * (ray / widths.GetLength(0) / Rays + y.Count * (ray % widths.GetLength(0) / Rays)), x.Count);
                if (!Follow(sorted.AsSpan(starts[ray], starts[ray + 1] - starts[ray]), row))
                {
                    throw new ArgumentException("A part is not closed, or some of it is wound inwards.", nameof(parts));
                }
            }

            return filled;
        }

        private static long[,] Places((double Low, int Count) axis, double cell)
        {
            var places = new long[axis.Count * Rays, Rays];
            for (var i = 0; i < places.GetLength(0); i++)
            {
                for (var other = 0; other < Rays; other++)
                {
                    var cells = (i + (other + 0.5) / Rays) / Rays;
                    places[i, other] = 2 * (long)Math.Floor((axis.Low + cells * cell) * StepsPerMetre) + 1;
                }
            }

            return places;
        }

        private static Corner At(Mesh mesh, int corner)
        {
            var i = mesh.Indices[corner] * 3;
            return new Corner(mesh.Positions[i], 2 * ShapeChecks.Snap(mesh.Positions[i + 1]), 2 * ShapeChecks.Snap(mesh.Positions[i + 2]));
        }

        /// <summary>Which side of the line from a to b the ray is on: positive on the left, seen from ahead with y to the right and z up.</summary>
        private static long Side(Corner a, Corner b, long height, long width) =>
            (b.Y - a.Y) * (width - a.Z) - (b.Z - a.Z) * (height - a.Y);

        /// <summary>Whether a ray on the line itself belongs to the triangle on the line's left. The same line the other way answers the opposite.</summary>
        private static bool Owns(Corner a, Corner b) => b.Z != a.Z ? b.Z > a.Z : b.Y > a.Y;

        /// <summary>Notes where the rays cross a triangle.</summary>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void Cross(Corner a, Corner b, Corner c)
        {
            var area = Side(a, b, c.Y, c.Z);
            if (area == 0)
            {
                return;
            }

            // The surface looks along x where it is counter-clockwise seen from ahead: there a ray goes out.
            var turn = area > 0 ? -1 : 1;
            if (area < 0)
            {
                (b, c, area) = (c, b, -area);
            }

            var (ownsAb, ownsBc, ownsCa) = (Owns(a, b), Owns(b, c), Owns(c, a));
            var (firstRow, lastRow) = Range(a.Y, b.Y, c.Y, y);
            var (first, last) = Range(a.Z, b.Z, c.Z, z);
            for (var row = firstRow; row <= lastRow; row++)
            {
                for (var i = first; i <= last; i++)
                {
                    var (height, width) = (heights[row, i % Rays], widths[i, row % Rays]);
                    var (ab, bc, ca) = (Side(a, b, height, width), Side(b, c, height, width), Side(c, a, height, width));
                    if ((ab > 0 || (ab == 0 && ownsAb)) && (bc > 0 || (bc == 0 && ownsBc)) && (ca > 0 || (ca == 0 && ownsCa)))
                    {
                        var at = (bc * a.X + ca * b.X + ab * c.X) / area;
                        crossings.Add((row * widths.GetLength(0) + i, turn, (at - x.Low) / cell));
                    }
                }
            }
        }

        /// <summary>The rows of rays that may cross a triangle with corners at these places.</summary>
        private (int First, int Last) Range(long a, long b, long c, (double Low, int Count) axis)
        {
            double Row(long place) => (place / (2 * StepsPerMetre) - axis.Low) / cell * Rays;
            return (
                Math.Max((int)Row(Math.Min(a, Math.Min(b, c))) - 1, 0),
                Math.Min((int)Row(Math.Max(a, Math.Max(b, c))) + 1, axis.Count * Rays - 1));
        }

        /// <summary>
        /// Follows a ray through its row of cells and adds what it is inside of. Tells whether it came out of all that it
        /// went into, and of nothing else.
        /// </summary>
        private static bool Follow(Span<(double At, int Turn)> crossings, Span<double> row)
        {
            crossings.Sort((a, b) => a.At.CompareTo(b.At));
            var (depth, from, last) = (0, 0.0, 0.0);
            foreach (var (at, turn) in crossings)
            {
                // Where a part begins just where it ends the two may come in either order.
                if (depth < 0 && at - last > 1e-6)
                {
                    return false;
                }

                if (depth <= 0 && depth + turn > 0)
                {
                    from = at;
                }
                else if (depth > 0 && depth + turn <= 0)
                {
                    for (var i = (int)from; i < at; i++)
                    {
                        row[i] += (Math.Min(at, i + 1) - Math.Max(from, i)) / (Rays * Rays);
                    }
                }

                last = at;
                depth += turn;
            }

            return depth == 0;
        }

        /// <summary>A corner of a triangle: along the rays in metres, and across them in half steps.</summary>
        private readonly record struct Corner(double X, long Y, long Z);
    }
}

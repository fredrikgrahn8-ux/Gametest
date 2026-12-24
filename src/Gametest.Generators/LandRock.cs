namespace Gametest.Generators;

/// <summary>Rock beyond the rules' ground, in the form that the ground beyond is drawn in: sheets that lie on it, and what has broken off and lies there by itself.</summary>
internal static class LandRock
{
    /// <summary>A sheet of points in rows, which looks up.</summary>
    public static HighlandPatch Sheet(int rows, int columns, Func<int, int, Vec> at, double red, double scree)
    {
        var builder = new MeshBuilder();
        var traits = new List<byte>();
        var points = new Vec[rows + 1, columns];
        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                points[row, column] = at(row, column);
            }
        }

        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var up = (points[row, Math.Min(column + 1, columns - 1)] - points[row, Math.Max(column - 1, 0)]).Cross(points[Math.Min(row + 1, rows), column] - points[Math.Max(row - 1, 0), column]).Unit();
                up = up.Y < 0 ? up * -1 : up;
                var p = points[row, column];
                builder.Vertex((float)p.X, (float)p.Y, (float)p.Z, (float)up.X, (float)up.Y, (float)up.Z);
                var steep = HighlandGround.Smooth(0.1, 0.4, 1 - up.Y);
                traits.AddRange([128, (byte)(255 - (70 * steep)), (byte)(255 * red * steep), (byte)(255 * scree * (1 - steep))]);
            }
        }

        // Which way round they are wound follows from the way that the first of them lies.
        var isTurned = (points[1, 0] - points[0, 0]).Cross(points[0, 1] - points[0, 0]).Y > 0;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column + 1 < columns; column++)
            {
                var (a, b, c, d) = ((row * columns) + column, (row * columns) + column + 1, ((row + 1) * columns) + column + 1, ((row + 1) * columns) + column);
                foreach (var (p, q, r) in new[] { (a, b, c), (a, c, d) })
                {
                    builder.Triangle(p, isTurned ? r : q, isTurned ? q : r);
                }
            }
        }

        return new HighlandPatch(builder.Build(), [.. traits]);
    }

    /// <summary>Broken pieces, each with six flat sides and no two corners alike.</summary>
    /// <param name="pieces">Where the middle of each is, its three half breadths as ways, and its number of chance.</param>
    /// <param name="red">How much of the red rock it is.</param>
    public static HighlandPatch Pieces(IEnumerable<(Vec Middle, Vec A, Vec B, Vec C, int Own)> pieces, double red)
    {
        var builder = new MeshBuilder();
        var traits = new List<byte>();
        foreach (var (middle, a, b, c, own) in pieces)
        {
            Vec Corner(int k)
            {
                double Off(int way) => 0.72 + (0.42 * HighlandStone.Chance((own * 32) + (k * 3) + way, 457));
                return middle + (a * ((k & 1) == 0 ? -Off(0) : Off(0))) + (b * ((k & 2) == 0 ? -Off(1) : Off(1))) + (c * ((k & 4) == 0 ? -Off(2) : Off(2)));
            }

            foreach (var (p, q, r, s, looks) in new[] { (0, 1, 3, 2, c * -1), (4, 5, 7, 6, c), (0, 1, 5, 4, b * -1), (2, 3, 7, 6, b), (0, 2, 6, 4, a * -1), (1, 3, 7, 5, a) })
            {
                Side(builder, [Corner(p), Corner(q), Corner(r), Corner(s)], looks);
                traits.AddRange(Enumerable.Repeat(new[] { (byte)128, (byte)200, (byte)(255 * red), (byte)0 }, 4).SelectMany(t => t));
            }
        }

        return new HighlandPatch(builder.Build(), [.. traits]);
    }

    private static void Side(MeshBuilder builder, Vec[] corners, Vec outward)
    {
        var up = (corners[2] - corners[0]).Cross(corners[3] - corners[1]).Unit();
        if (up.Dot(outward) < 0)
        {
            (corners[1], corners[3], up) = (corners[3], corners[1], up * -1);
        }

        var first = corners.Select(p => builder.Vertex((float)p.X, (float)p.Y, (float)p.Z, (float)up.X, (float)up.Y, (float)up.Z)).ToArray();
        builder.Triangle(first[0], first[1], first[2]);
        builder.Triangle(first[0], first[2], first[3]);
    }
}

using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// How far out from a point there is room for the camera in the highland place, before it comes to the scanned rock or behind it: the cliff with its fallen blocks and the hill at its back,
/// and the block on the plain. The rock is known by how high it stands at each half metre, a little more than it is; what is under an overhang counts as rock.
/// </summary>
/// <remarks>
/// The way out in one direction ends all at once where a rock begins to stand in it. So that the camera does not jump there, it is brought in before it comes there: no way is longer than
/// that of any other direction near by, and a little for each degree between them.
/// </remarks>
public sealed class HighlandRoom
{
    private const double CellMetres = 0.5;
    private const double StepMetres = 0.4;

    // Directions are looked in at each second degree, and a way may be so much longer for each degree that it is away from a shorter one.
    private const int SpacingDegrees = 2;
    private const double MetresPerDegree = 1.5;
    private const int Rounds = 360 / SpacingDegrees;
    private const int Ups = (180 / SpacingDegrees) + 1;

    // The rock is taken to be so much larger to its sides and upwards: two directions side by side are as far apart as that, at the farthest.
    private const double Larger = 1.2;

    // And the camera stops so long before it: what is gained between two directions, and a step besides.
    private const double Before = (MetresPerDegree * SpacingDegrees * 0.75) + StepMetres;

    // The camera is never nearer to the ground than this, nor to what it looks at than that.
    private const float OverGround = 0.22f;
    private const double Nearest = 0.5;

    private readonly Field[] fields;
    private readonly HighlandMesh ground;
    private readonly double[] ways = new double[Rounds * Ups];
    private Vector3 from;
    private double longest;

    /// <summary>The room round these two.</summary>
    /// <param name="cliff">The cliff, as it is in its file.</param>
    /// <param name="block">The block, as it is in its file.</param>
    /// <param name="ground">The ground, drawn.</param>
    public HighlandRoom(Mesh cliff, Mesh block, HighlandMesh ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
        this.ground = ground;
        var (turned, at) = HighlandWay.BlockStands;
        at.Y += ground.Drawn(at.X, at.Z).Height;
        fields =
        [
            new Field(cliff, p =>
            {
                var (x, z) = HighlandGround.OnEdge(p.X, p.Z);
                return new Vector3((float)x, p.Y + (float)HighlandGround.EdgeBase, (float)z);
            }),
            new Field(block, p => Vector3.Transform(p, turned) + at),
        ];
        fields[0].Raise((x, z) => HighlandGround.Edge(x, z).Behind > 0 && ground.Drawn(x, z).Height is var high && high > HighlandGround.FootHigh + 1 ? high : double.NegativeInfinity);
        Array.Fill(ways, double.NaN);
    }

    /// <summary>Where the camera is that looks at a point: before the rock, and over the ground.</summary>
    /// <param name="pivot">What it looks at.</param>
    /// <param name="round">The way to it from there, in degrees from north towards east.</param>
    /// <param name="up">And up from level.</param>
    /// <param name="wanted">How far away it would be.</param>
    public (Vector3 At, double Distance) Stand(Vector3 pivot, double round, double up, double wanted)
    {
        var distance = Math.Max(From(pivot, round, up, wanted), Math.Min(Nearest, wanted));
        var at = pivot + ((float)distance * Way(round, up));
        at.Y = Math.Max(at.Y, ground.Drawn(at.X, at.Z).Height + OverGround);
        return (at, distance);
    }

    private static Vector3 Way(double round, double up)
    {
        var ((sinRound, cosRound), (sinUp, cosUp)) = (Math.SinCos(round * Math.PI / 180), Math.SinCos(up * Math.PI / 180));
        return new Vector3((float)(cosUp * sinRound), (float)sinUp, (float)(cosUp * cosRound));
    }

    /// <summary>How far from a point the camera may be, at the most as far as is wanted. The same whenever it is asked for from the same place.</summary>
    /// <param name="pivot">What it looks at.</param>
    /// <param name="round">The way to it from there, in degrees from north towards east.</param>
    /// <param name="up">And up from level.</param>
    /// <param name="wanted">How far away it would be.</param>
    internal double From(Vector3 pivot, double round, double up, double wanted)
    {
        if (pivot != from || wanted > longest)
        {
            (from, longest) = (pivot, wanted);
            Array.Fill(ways, double.NaN);
        }

        if (!fields.Any(f => f.IsWithin(pivot, wanted + Larger)))
        {
            return wanted;
        }

        var most = wanted;
        var (middleRound, middleUp) = ((int)Math.Round(round / SpacingDegrees), (int)Math.Round(up / SpacingDegrees));
        var reach = (int)Math.Ceiling(wanted / MetresPerDegree / SpacingDegrees);
        for (var i = -reach; i <= reach; i++)
        {
            for (var k = -reach; k <= reach; k++)
            {
                var (atRound, atUp) = (middleRound + i, middleUp + k);
                if (Math.Abs(atUp) > (Ups - 1) / 2)
                {
                    continue;
                }

                var (aside, over) = ((atRound * SpacingDegrees) - round, (atUp * SpacingDegrees) - up);
                var added = MetresPerDegree * Math.Sqrt((aside * aside) + (over * over));
                if (added < most)
                {
                    most = Math.Min(most, Length(atRound, atUp) + added);
                }
            }
        }

        return most;
    }

    /// <summary>How long the way is in one of the directions, until it comes to a rock.</summary>
    private double Length(int round, int up)
    {
        var at = ((((round % Rounds) + Rounds) % Rounds) * Ups) + up + ((Ups - 1) / 2);
        if (double.IsNaN(ways[at]))
        {
            var way = Way((double)round * SpacingDegrees, (double)up * SpacingDegrees);
            ways[at] = fields.Min(f => f.Meets(from, way, longest + Before)) - Before;
        }

        return ways[at];
    }

    /// <summary>How high a rock stands at each place of a square net over it.</summary>
    private sealed class Field
    {
        private readonly float[] top;
        private readonly int wide;
        private readonly double west;
        private readonly double south;
        private readonly double east;
        private readonly double north;

        public Field(Mesh mesh, Func<Vector3, Vector3> placed)
        {
            var points = mesh.Positions.Chunk(3).Select(p => placed(new Vector3(p[0], p[1], p[2]))).ToArray();
            (west, south) = (points.Min(p => p.X) - Larger - CellMetres, points.Min(p => p.Z) - Larger - CellMetres);
            (east, north) = (points.Max(p => p.X) + Larger + CellMetres, points.Max(p => p.Z) + Larger + CellMetres);
            wide = (int)Math.Ceiling((east - west) / CellMetres) + 1;
            top = new float[wide * ((int)Math.Ceiling((north - south) / CellMetres) + 1)];
            Array.Fill(top, float.NegativeInfinity);
            for (var t = 0; t < mesh.Indices.Length; t += 3)
            {
                var (a, b, c) = (points[mesh.Indices[t]], points[mesh.Indices[t + 1]], points[mesh.Indices[t + 2]]);
                var (least, most) = (Vector3.Min(Vector3.Min(a, b), c), Vector3.Max(Vector3.Max(a, b), c));
                for (var row = Cell(least.Z - Larger - south); row <= Cell(most.Z + Larger - south); row++)
                {
                    for (var column = Cell(least.X - Larger - west); column <= Cell(most.X + Larger - west); column++)
                    {
                        top[(row * wide) + column] = Math.Max(top[(row * wide) + column], most.Y + (float)Larger);
                    }
                }
            }
        }

        /// <summary>Lets it be as high as this too, where that is higher.</summary>
        public void Raise(Func<double, double, double> high)
        {
            for (var i = 0; i < top.Length; i++)
            {
                top[i] = Math.Max(top[i], (float)high(west + (((i % wide) + 0.5) * CellMetres), south + (((i / wide) + 0.5) * CellMetres)));
            }
        }

        /// <summary>Whether any of it is so near a point.</summary>
        public bool IsWithin(Vector3 at, double metres) => at.X > west - metres && at.X < east + metres && at.Z > south - metres && at.Z < north + metres;

        /// <summary>How far along a way it is met, or infinitely far. If one begins within it, that is not counted until one is out of it.</summary>
        public double Meets(Vector3 at, Vector3 way, double most)
        {
            var (inX, outX) = Crossed(at.X, way.X, west, east);
            var (inZ, outZ) = Crossed(at.Z, way.Z, south, north);
            var (first, last) = (Math.Max(Math.Max(inX, inZ), 0), Math.Min(Math.Min(outX, outZ), most));
            // From a whole step, so that it is the same wherever the net begins.
            var isOut = first > 0;
            for (var along = Math.Ceiling(first / StepMetres) * StepMetres; along <= last; along += StepMetres)
            {
                var (x, y, z) = (at.X + (along * way.X), at.Y + (along * way.Y), at.Z + (along * way.Z));
                var isIn = x > west && x < east && z > south && z < north && y < top[(Cell(z - south) * wide) + Cell(x - west)];
                if (isIn && isOut)
                {
                    return along;
                }

                isOut |= !isIn;
            }

            return double.PositiveInfinity;
        }

        /// <summary>Between which distances along a way it is between two sides.</summary>
        private static (double In, double Out) Crossed(double at, double way, double least, double most)
        {
            if (Math.Abs(way) < 1e-9)
            {
                return at > least && at < most ? (double.NegativeInfinity, double.PositiveInfinity) : (double.PositiveInfinity, double.NegativeInfinity);
            }

            var (a, b) = ((least - at) / way, (most - at) / way);
            return (Math.Min(a, b), Math.Max(a, b));
        }

        private static int Cell(double metres) => (int)(metres / CellMetres);
    }
}

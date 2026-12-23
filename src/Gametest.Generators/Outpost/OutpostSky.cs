using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// How open each place at the outpost is to the sky, and how much of the lamps' light finds its way there: a grid over all of it, worked out once from the houses' plainest form. So it is dark under a deep roof and in a room, and light
/// from a lamp is seen to have come round a corner, without anything being asked for while it is drawn.
/// </summary>
public sealed class OutpostSky
{
    /// <summary>A cell's side, in metres.</summary>
    public const float Cell = 0.4f;

    /// <summary>The number of cells from west to east.</summary>
    public const int Wide = 236;

    /// <summary>The number of cells upward.</summary>
    public const int High = 48;

    /// <summary>The number of cells from south to north.</summary>
    public const int Deep = 172;

    // How high the ways out to the sky are, as the tangent, how much each counts, and how many there are round about.
    private static readonly (float Rises, float Counts)[] Rings = [(0.32f, 0.2f), (0.75f, 0.3f), (1.4f, 0.3f), (3.4f, 0.2f)];
    private const int Round = 8;

    // Light goes on in under a roof from where it is open, back from ground and walls: so much of it is left a cell farther in, and it counts so much against the sky's own.
    private const float Left = 0.91f;
    private const float ComesBack = 0.42f;

    private readonly bool[] full = new bool[Wide * High * Deep];

    private OutpostSky()
    {
    }

    /// <summary>The grid's least corner, in metres from the outpost's middle.</summary>
    public static Vector3 From { get; } = new(-35.2f, -5.6f, -36);

    /// <summary>How large it is.</summary>
    public static Vector3 Size { get; } = new(Wide * Cell, High * Cell, Deep * Cell);

    /// <summary>Two bytes a cell, x first, then y, then z: how open it is to the sky, and how much light it has from the lamps.</summary>
    public byte[] Bytes { get; } = new byte[2 * Wide * High * Deep];

    /// <summary>Works it out.</summary>
    /// <param name="form">The houses, as plain as they get.</param>
    /// <param name="ground">The ground's height at a point.</param>
    /// <param name="given">Gives it up.</param>
    public static OutpostSky Of(OutpostForm form, Func<double, double, double> ground, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(ground);
        var sky = new OutpostSky();
        // What hangs in the air, and the mast that one sees through, keep no light away.
        foreach (var piece in form.Pieces.Where(p => p.Key is not ("lines" or "mast" or "yard")))
        {
            sky.Fill(piece.Mesh.Mesh);
        }

        sky.FillGround(ground);
        var ways = Rings.SelectMany((r, i) => Enumerable.Range(0, Round).Select(k => (r.Rises, Counts: r.Counts / Round, Turn: MathF.Tau * (k + (0.37f * i)) / Round))).ToArray();
        var open = new float[ways.Length][];
        Parallel.For(0, ways.Length, new ParallelOptions { CancellationToken = given }, i => open[i] = sky.Towards(ways[i].Rises, ways[i].Turn));
        var lit = sky.Lit(form.Lamps, given);
        Parallel.For(0, sky.full.Length, i =>
        {
            var share = 0f;
            for (var w = 0; w < ways.Length; w++)
            {
                share += open[w][i] * ways[w].Counts;
            }

            open[0][i] = Math.Clamp(share, 0, 1);
            sky.Bytes[(2 * i) + 1] = (byte)MathF.Round(255 * Math.Clamp(MathF.Sqrt(lit[i]), 0, 1));
        });
        var spread = sky.Spread(open[0]);
        for (var i = 0; i < spread.Length; i++)
        {
            sky.Bytes[2 * i] = (byte)MathF.Round(255 * (open[0][i] + (ComesBack * (spread[i] - open[0][i]))));
        }

        return sky;
    }

    /// <summary>How open a place is to the sky, 0 to 1.</summary>
    public float Open(Vector3 at)
    {
        var cell = (at - From) / Cell;
        return Bytes[2 * At((int)Math.Clamp(cell.X, 0, Wide - 1), (int)Math.Clamp(cell.Y, 0, High - 1), (int)Math.Clamp(cell.Z, 0, Deep - 1))] / 255f;
    }

    private static int At(int x, int y, int z) => (((z * High) + y) * Wide) + x;

    /// <summary>Marks each cell that a triangle goes through.</summary>
    private void Fill(Mesh mesh)
    {
        Vector3 Point(int i) => (new Vector3(mesh.Positions[3 * i], mesh.Positions[(3 * i) + 1], mesh.Positions[(3 * i) + 2]) - From) / Cell;
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var (a, b, c) = (Point(mesh.Indices[i]), Point(mesh.Indices[i + 1]), Point(mesh.Indices[i + 2]));
            // Nothing that is thinner than a hand keeps the sky away.
            if (Vector3.Cross(b - a, c - a).Length() >= 0.6f)
            {
                Fill(a, b - a, c - a);
            }
        }
    }

    /// <summary>The cells that a triangle goes through: from one corner along two of its sides.</summary>
    private void Fill(Vector3 corner, Vector3 one, Vector3 other)
    {
        var (alongOne, alongOther) = ((int)Math.Ceiling(one.Length() * 2), (int)Math.Ceiling(other.Length() * 2));
        for (var u = 0; u <= alongOne; u++)
        {
            for (var v = 0; v <= alongOther * (1 - (u / (float)alongOne)); v++)
            {
                var at = corner + (one * u / alongOne) + (other * v / alongOther);
                var (x, y, z) = ((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y), (int)MathF.Floor(at.Z));
                if (x is >= 0 and < Wide && y is >= 0 and < High && z is >= 0 and < Deep)
                {
                    full[At(x, y, z)] = true;
                }
            }
        }
    }

    private void FillGround(Func<double, double, double> ground) => Parallel.For(0, Deep, z =>
    {
        for (var x = 0; x < Wide; x++)
        {
            var top = (int)Math.Floor((ground(From.X + ((x + 0.5) * Cell), From.Z + ((z + 0.5) * Cell)) - From.Y) / Cell) - 1;
            for (var y = 0; y <= Math.Min(top, High - 1); y++)
            {
                full[At(x, y, z)] = true;
            }
        }
    });

    /// <summary>How much is seen of the sky from each cell one way: the layers one after the other from above, each from the one over it.</summary>
    private float[] Towards(float rises, float turn)
    {
        var open = new float[full.Length];
        var (sin, cos) = MathF.SinCos(turn);
        var (dx, dz) = (cos / rises, sin / rises);
        var steps = Math.Max(1, (int)MathF.Ceiling(1 / rises));
        const int layer = Wide * Deep;
        for (var i = (High * layer) - 1; i >= 0; i--)
        {
            var (x, y, z) = (i % Wide, i / layer, i % layer / Wide);
            open[At(x, y, z)] = full[At(x, y, z)] || IsShut(x, y, z) ? 0 : Beyond(x, y, z);
        }

        return open;

        // On the way to the next layer nothing may be passed through, however low the way is.
        bool IsShut(int x, int y, int z)
        {
            for (var i = 1; i < steps; i++)
            {
                var (px, pz) = ((int)MathF.Round(x + (dx * i / steps)), (int)MathF.Round(z + (dz * i / steps)));
                if (px is >= 0 and < Wide && pz is >= 0 and < Deep && full[At(px, y, pz)])
                {
                    return true;
                }
            }

            return false;
        }

        float Beyond(int x, int y, int z)
        {
            var (atX, atZ) = (x + dx, z + dz);
            if (y + 1 >= High || atX < 0 || atZ < 0 || atX >= Wide - 1 || atZ >= Deep - 1)
            {
                return 1;
            }

            var (i0, k0) = ((int)atX, (int)atZ);
            var (s, t) = (atX - i0, atZ - k0);
            var at = At(i0, y + 1, k0);
            const int row = Wide * High;
            return (((open[at] * (1 - s)) + (open[at + 1] * s)) * (1 - t)) + (((open[at + row] * (1 - s)) + (open[at + row + 1] * s)) * t);
        }
    }

    /// <summary>Lets what is open lighten what is beside it, cell by cell and only through what is not full: twice through all of the grid and back.</summary>
    private float[] Spread(float[] open)
    {
        var spread = (float[])open.Clone();
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < spread.Length; i++)
            {
                Take(i, -1);
            }

            for (var i = spread.Length - 1; i >= 0; i--)
            {
                Take(i, 1);
            }
        }

        return spread;

        void Take(int i, int way)
        {
            if (full[i])
            {
                return;
            }

            foreach (var step in stackalloc[] { 1, Wide, Wide * High })
            {
                var beside = i + (way * step);
                if (beside >= 0 && beside < spread.Length)
                {
                    spread[i] = Math.Max(spread[i], Left * spread[beside]);
                }
            }
        }
    }

    /// <summary>How much light each cell has from the lamps that it sees.</summary>
    private float[] Lit(IReadOnlyList<OutpostLamp> lamps, CancellationToken given)
    {
        var lit = new float[full.Length];
        var near = lamps.Where(l => l.Sort is OutpostLampSort.Hanging or OutpostLampSort.Room).ToArray();
        const int row = Wide * High;
        Parallel.For(0, Deep, new ParallelOptions { CancellationToken = given }, z =>
        {
            for (var i = z * row; i < (z + 1) * row; i++)
            {
                if (!full[i])
                {
                    var at = new Vector3((i % Wide) + 0.5f, (i % row / Wide) + 0.5f, z + 0.5f);
                    lit[i] = near.Sum(lamp => From(lamp, at));
                }
            }
        });
        return lit;

        float From(OutpostLamp lamp, Vector3 at)
        {
            var way = ((lamp.At - OutpostSky.From) / Cell) - at;
            var away = way.Length() * Cell;
            if (away >= lamp.Reach || !Sees(at, way))
            {
                return 0;
            }

            // It falls downward, and least of all to the sides: over the lamp there is only what comes back from the ground.
            var (left, falls) = (1 - (away / lamp.Reach), Math.Clamp((1.35f * way.Y * Cell / Math.Max(away, 0.1f)) - 0.12f, 0.035f, 1));
            return lamp.Power * falls * left * left / (1 + (away * away * 0.5f));
        }
    }

    private bool Sees(Vector3 at, Vector3 way)
    {
        var steps = (int)MathF.Ceiling(way.Length() * 1.3f);
        for (var i = 1; i < steps - 2; i++)
        {
            var p = at + (way * i / steps);
            if (p.Y < High && full[At((int)Math.Clamp(p.X, 0, Wide - 1), (int)Math.Max(p.Y, 0), (int)Math.Clamp(p.Z, 0, Deep - 1))])
            {
                return false;
            }
        }

        return true;
    }
}

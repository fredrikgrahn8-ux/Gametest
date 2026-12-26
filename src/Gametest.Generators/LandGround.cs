using System.Runtime.InteropServices;

namespace Gametest.Generators;

/// <summary>
/// The rules' own ground as the match draws it: a grid of heights with straight lines between them, and what the highland's surfaces need to know of it. The heights are the rules' and nothing here
/// changes them; what lies in a hollow, what is steep and where the red rock comes up is read out of them.
/// </summary>
/// <remarks>
/// In metres; x runs east, y up and z north. The coordinates are those that it is drawn in, which lie a little off the rules' own (<see cref="West"/>).
/// The ground of the rules is gentle: it seldom rises more than a third of a metre in one. So its slopes count for more here than on the bench's place, or all of it would be grass.
/// </remarks>
public sealed class LandGround : IHighlandLie
{
    /// <summary>Over this the rules' ground is rock, whatever its slope, and under the next it is soft: see <c>GroundKind</c>.</summary>
    public const double RockMetres = 160;

    /// <summary>See <see cref="RockMetres"/>.</summary>
    public const double SoftMetres = 60;

    /// <summary>So many times as steep as it is a slope is taken to be, when it is asked what grows there: the ground's shader has the same number.</summary>
    public const double Steeper = 2.6;

    /// <summary>Hardly any of the ground is steeper than this, in degrees: a light that stands higher casts no shadow of the ground on the ground.</summary>
    public const float SteepDegrees = 20;

    // As far as this from a point, in cells, its hollows are measured: what is within a few steps, and what is all round.
    private const int Close = 2;
    private const int Around = 8;

    // Up to here over the water the shore is shingle, and nothing grows.
    private const double ShoreMetres = 3.5;

    private static readonly (int X, int Z)[] Ways = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)];
    private static readonly int[] Looks = [1, 3, 7];

    private readonly float[] heights;
    private readonly byte[] traits;

    /// <summary>The ground of these heights; it takes about half a second of all the processor's cores, and any thread can do it.</summary>
    /// <param name="heights">In metres, row by row from the south-west, as many rows as there are in each.</param>
    /// <param name="step">From one to the next, in metres.</param>
    /// <param name="west">Where the first of them is drawn, along x and along z.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="given">Gives it up.</param>
    public LandGround(float[] heights, double step, double west, HighlandField chance, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(heights);
        ArgumentNullException.ThrowIfNull(chance);
        Points = (int)Math.Round(Math.Sqrt(heights.Length));
        if (Points * Points != heights.Length || Points < 2 * Around)
        {
            throw new ArgumentException("The heights are of no square ground.", nameof(heights));
        }

        (this.heights, Step, West) = (heights, step, west);
        traits = new byte[4 * heights.Length];
        Parallel.For(0, Points, new ParallelOptions { CancellationToken = given }, row =>
        {
            for (var column = 0; column < Points; column++)
            {
                Tell(column, row, chance);
            }
        });
    }

    /// <summary>How many heights there are along each side.</summary>
    public int Points { get; }

    /// <summary>How far it is from one to the next.</summary>
    public double Step { get; }

    /// <summary>Where the first of them is drawn, along x and along z; the last is as far to the other side of <see cref="Middle"/>.</summary>
    public double West { get; }

    /// <summary>The ground's middle, along x and along z.</summary>
    public double Middle => West + (Step * (Points - 1) / 2);

    /// <summary>From the middle to where the outermost points' own cells end: as far as a texture of them reaches.</summary>
    public double Half => Step * Points / 2;

    /// <summary>The heights, row by row from the south-west.</summary>
    public ReadOnlySpan<float> Heights => heights;

    /// <summary>Four bytes a point for the ground's shader: how much of a hollow it is (128 is even ground), how open to the sky, how much of the red rock is bare, and how much gravel lies there.</summary>
    public ReadOnlySpan<byte> Traits => traits;

    /// <summary>Two half floats a point: how much it rises along x and along z, taken smoothly over the points beside it.</summary>
    public byte[] Slopes()
    {
        var slopes = new Half[2 * heights.Length];
        Parallel.For(0, Points, row =>
        {
            for (var column = 0; column < Points; column++)
            {
                var (east, north) = SlopeAt(column, row);
                var at = 2 * ((row * Points) + column);
                (slopes[at], slopes[at + 1]) = ((Half)east, (Half)north);
            }
        });
        return MemoryMarshal.AsBytes(slopes.AsSpan()).ToArray();
    }

    /// <summary>The ground's own hills, for the shadows of a low sun: every second height, which is enough for them.</summary>
    public HighlandShade Hills()
    {
        var side = Points / 2;
        var every = new float[side * side];
        for (var i = 0; i < every.Length; i++)
        {
            var at = (2 * (i / side) * Points) + (2 * (i % side));
            every[i] = (heights[at] + heights[at + 1] + heights[at + Points] + heights[at + Points + 1]) / 4;
        }

        return new HighlandShade(every, 2 * Step);
    }

    /// <inheritdoc/>
    public (float Height, float RiseX, float RiseZ) Drawn(double x, double z)
    {
        var (at, s, t) = Cell(x, z);
        var (a, b, c, d) = (heights[at], heights[at + 1], heights[at + Points], heights[at + Points + 1]);
        return (
            (float)((((a * (1 - s)) + (b * s)) * (1 - t)) + (((c * (1 - s)) + (d * s)) * t)),
            (float)((((b - a) * (1 - t)) + ((d - c) * t)) / Step),
            (float)((((c - a) * (1 - s)) + ((d - b) * s)) / Step));
    }

    /// <inheritdoc/>
    public (float Hollow, float Steep, float Red, float Scree) Lie(double x, double z)
    {
        var (at, s, t) = Cell(x, z);
        var (column, row) = (at % Points, at / Points);
        var (a, b, c, d) = (SlopeAt(column, row), SlopeAt(column + 1, row), SlopeAt(column, row + 1), SlopeAt(column + 1, row + 1));
        double Between(double one, double two, double three, double four) => (((one * (1 - s)) + (two * s)) * (1 - t)) + (((three * (1 - s)) + (four * s)) * t);
        var (east, north) = (Steeper * Between(a.East, b.East, c.East, d.East), Steeper * Between(a.North, b.North, c.North, d.North));
        double Trait(int which) => Between(traits[(4 * at) + which], traits[(4 * (at + 1)) + which], traits[(4 * (at + Points)) + which], traits[(4 * (at + Points + 1)) + which]) / 255;
        return ((float)((2 * Trait(0)) - 1), (float)(1 - (1 / Math.Sqrt(1 + (east * east) + (north * north)))), (float)Trait(2), (float)Trait(3));
    }

    private static byte Byte(double share) => (byte)Math.Round(Math.Clamp(share, 0, 1) * 255);

    private float HeightAt(int column, int row) => heights[(Math.Clamp(row, 0, Points - 1) * Points) + Math.Clamp(column, 0, Points - 1)];

    private (double East, double North) SlopeAt(int column, int row) =>
        ((HeightAt(column + 1, row) - HeightAt(column - 1, row)) / (2 * Step), (HeightAt(column, row + 1) - HeightAt(column, row - 1)) / (2 * Step));

    /// <summary>The point south-west of a place, by its number, and how far on it is from there along x and z; a place beyond the ground is taken to be at its end.</summary>
    private (int At, double S, double T) Cell(double x, double z)
    {
        var (column, row) = (Math.Clamp((x - West) / Step, 0, Points - 1.0001), Math.Clamp((z - West) / Step, 0, Points - 1.0001));
        var (i, k) = ((int)column, (int)row);
        return ((k * Points) + i, column - i, row - k);
    }

    /// <summary>Works out what the shader is told of one point.</summary>
    private void Tell(int column, int row, HighlandField chance)
    {
        var here = HeightAt(column, row);
        var (close, around, open) = (0.0, 0.0, 0.0);
        foreach (var (x, z) in Ways)
        {
            close += (HeightAt(column + (Close * x), row + (Close * z)) - here) / Ways.Length;
            around += (HeightAt(column + (Around * x), row + (Around * z)) - here) / Ways.Length;
            var far = Step * Math.Sqrt((x * x) + (z * z));
            // Written out: with a function for each point it made half of all the garbage of the client's start.
            var steepest = double.NegativeInfinity;
            foreach (var l in Looks)
            {
                steepest = Math.Max(steepest, (HeightAt(column + (l * x), row + (l * z)) - here) / (l * far));
            }

            open += 1 - (Math.Max(steepest, 0) / Math.Sqrt(1 + (steepest * steepest)));
        }

        var (px, pz) = (West + (column * Step), West + (row * Step));
        var broad = chance.At(px / 870, pz / 870, 1);
        // Down in the valley it is wet and green, and up on the ridge the wind has taken what grew there.
        var low = 1 - HighlandGround.Smooth(0.5 * SoftMetres, SoftMetres + 15, here);
        var high = HighlandGround.Smooth(0.68 * RockMetres, 1.08 * RockMetres, here + (55 * (broad.X - 0.5)));
        var shore = 1 - HighlandGround.Smooth(0.4 * ShoreMetres, ShoreMetres, here);
        var hollow = (1.3 * close) + (0.42 * around) + (0.14 * low) - (0.3 * high) - (0.9 * shore);
        // The red rock comes up where the ground stands out, most of all along the ridge; and its dust and gravel lie round it.
        var stands = HighlandGround.Smooth(-0.05, 0.55, -(0.8 * around) - (1.2 * close) + (1.3 * (broad.Y - 0.5)));
        var red = Math.Max(high * (0.16 + (0.4 * stands)), 0.42 * HighlandGround.Smooth(0.62, 0.74, broad.Z) * stands) * (1 - shore);
        var scree = Math.Max(0.5 * high, 0.6 * HighlandGround.Smooth(0.12, 0.4, red));
        var at = 4 * ((row * Points) + column);
        (traits[at], traits[at + 1], traits[at + 2], traits[at + 3]) = (Byte(0.5 + (0.5 * hollow)), Byte(open / Ways.Length), Byte(red), Byte(scree));
    }
}

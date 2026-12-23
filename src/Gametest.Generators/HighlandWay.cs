using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// What there is to go to from the silo in the highland place: an old way over the plain in the west, with piles of stone along it, to another silo of the same kind; a tarn; and a single
/// block of the red rock. In metres, the same for every seed. The ground's shader draws the way itself.
/// </summary>
public static class HighlandWay
{
    /// <summary>Where the other silo stands.</summary>
    public static readonly (double X, double Z) Silo = (-241, 69);

    /// <summary>The tarn's middle, and half of how far it reaches along z and along x.</summary>
    public static readonly (double X, double Z, double HalfLong, double HalfBroad) Tarn = (-88, -12, 23, 12);

    /// <summary>The block of red rock on the plain, how it is turned in radians, and how much larger it is than it was.</summary>
    public static readonly (double X, double Z, double Turn, double Larger) Block = (-161, -32, 0.8, 1.3);

    /// <summary>Where it leaves the wheel tracks.</summary>
    public static readonly (double X, double Z) From0 = (-6, -7.6);

    // How far it bends to one side on its way.
    internal const double Bend = -22;

    /// <summary>The way's length, as the crow flies.</summary>
    private static readonly double Length = Math.Sqrt(Math.Pow(Silo.X - From0.X, 2) + Math.Pow(Silo.Z - From0.Z, 2));

    /// <summary>Piles of stone along it, a little to one side.</summary>
    public static IReadOnlyList<(double X, double Z)> Piles { get; } = [.. new[] { 0.13, 0.27, 0.42, 0.58, 0.76 }.Select(s => At(s, 2.6))];

    // It has fallen over a little to one side, stands so deep, and is drawn out upwards.
    private const double BlockLeans = 0.2;
    private const double BlockSunk = 2.1;
    private const double BlockHigher = 2;

    /// <summary>How the block stands: its three ways, each with how much larger it is along that, and its own middle, less the height of the ground there.</summary>
    public static (Matrix4x4 Turned, Vector3 At) BlockStands
    {
        get
        {
            var turned = Matrix4x4.CreateScale((float)Block.Larger, (float)(BlockHigher * Block.Larger), (float)Block.Larger) * Matrix4x4.CreateRotationZ((float)BlockLeans) * Matrix4x4.CreateRotationY((float)Block.Turn);
            return (turned, new Vector3((float)Block.X, -(float)BlockSunk, (float)Block.Z));
        }
    }

    /// <summary>How far a point is from the middle of the way, near enough, and how far along it that is, 0 to 1.</summary>
    public static (double Away, double Share) From(double x, double z)
    {
        var (dx, dz) = ((Silo.X - From0.X) / Length, (Silo.Z - From0.Z) / Length);
        var share = (((x - From0.X) * dx) + ((z - From0.Z) * dz)) / Length;
        var aside = ((x - From0.X) * -dz) + ((z - From0.Z) * dx);
        return share is < 0 or > 1 ? (double.PositiveInfinity, share) : (Math.Abs(aside - (Bend * 4 * share * (1 - share))), share);
    }

    /// <summary>The point so far along it, 0 to 1, and so far to its side.</summary>
    public static (double X, double Z) At(double share, double aside)
    {
        var (dx, dz) = ((Silo.X - From0.X) / Length, (Silo.Z - From0.Z) / Length);
        var off = (Bend * 4 * share * (1 - share)) + aside;
        return (From0.X + (share * Length * dx) - (off * dz), From0.Z + (share * Length * dz) + (off * dx));
    }
}

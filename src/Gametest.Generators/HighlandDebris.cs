using System.Numerics;

namespace Gametest.Generators;

/// <summary>What fell when the silo was cut open and was left lying before the hatch: bits of its plate, and lumps of slag.</summary>
public sealed class HighlandDebris
{
    private const int Plates = 15;
    private const int Lumps = 31;

    private readonly MeshBuilder builder = new();
    private readonly List<byte> colours = [];
    private readonly IHighlandLie ground;
    private readonly int seed;
    private readonly HighlandYard yard;
    private int number;

    private HighlandDebris(IHighlandLie ground, int seed, HighlandYard yard) => (this.ground, this.seed, this.yard) = (ground, seed, yard);

    /// <summary>All of it as one mesh in the place's own coordinates, and four bytes a vertex: its colour, and one.</summary>
    public static (Mesh Mesh, byte[] Colours) Build(IHighlandLie ground, int seed, HighlandYard yard)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(yard);
        var debris = new HighlandDebris(ground, seed, yard);
        for (var i = 0; i < Plates; i++)
        {
            debris.LayPlate(i);
        }

        for (var i = Plates; i < Plates + Lumps; i++)
        {
            debris.LayLump(i);
        }

        return (debris.builder.Build(), [.. debris.colours]);
    }

    private double Chance() => HighlandStone.Chance(number++, seed + 4242);

    /// <summary>Where the next one fell: most before the hatch, and every fifth before the other one.</summary>
    private (double X, double Z) Place(int i)
    {
        var forth = (i % 5 == 4 ? -1 : 1) * (1.55 + (2.3 * Math.Pow(Chance(), 1.6)));
        var across = 2.4 * (Chance() - 0.5);
        return ((forth * yard.HatchEast) + (across * yard.HatchNorth), (forth * yard.HatchNorth) - (across * yard.HatchEast));
    }

    /// <summary>A bit of plate, ten millimetres thick, that was wrenched off and is bent.</summary>
    private void LayPlate(int i)
    {
        var (x, z) = Place(i);
        var size = 0.045 + (0.12 * Math.Pow(Chance(), 1.7));
        var piece = Cut(new Vec(size, 0.005, 0.7 * size), 4, () => new Vec(Chance() - 0.5, 0, Chance() - 0.5));
        // One corner is bent, some a little and some right up.
        var over = new Vec(Chance() - 0.5, 0, Chance() - 0.5).Unit();
        var (least, most) = piece.Along(over);
        var at = most - ((most - least) * (0.25 + (0.3 * Chance())));
        var bend = (float)((0.35 + (0.9 * Chance())) * (Chance() < 0.7 ? 1 : -1));
        var lies = Turned(0.9, 0.8);
        // Trodden down and dug in where it fell: of most, one end is under the earth.
        var middle = new Vector3((float)x, ground.Drawn(x, z).Height + (float)(size * 0.12 * (Chance() - 0.35)), (float)z);
        // Some with the casing's own green left on their upper side, the rest bare, dark or rusty.
        var grey = 0.17 + (0.15 * Chance());
        var isPainted = Chance() < 0.3;
        var bent = Quaternion.CreateFromAxisAngle(new Vec(-over.Z, 0, over.X).ToVector3(), bend);
        var hinge = (over * at).ToVector3();
        (double Red, double Green, double Blue) Colour(Vec way) => isPainted && way.Y > 0.9 ? (0.33, 0.36, 0.31) : Bare(grey);
        Add(piece.Behind(over, at), Quaternion.Identity, hinge, lies, middle, Colour);
        Add(piece.Behind(over * -1, -at), bent, hinge, lies, middle, Colour);
    }

    /// <summary>Slag that has run together in a drop or a cake.</summary>
    private void LayLump(int i)
    {
        var (x, z) = Place(i);
        var size = 0.012 + (0.022 * Chance());
        var piece = Cut(new Vec(size, 0.4 * size, 0.7 * size), 6, () => new Vec(Chance() - 0.5, Chance() - 0.5, Chance() - 0.5));
        // Five numbers of chance that a plate has for how it is bent.
        number += 5;
        var middle = new Vector3((float)x, ground.Drawn(x, z).Height + (0.3f * (float)size), (float)z);
        Add(piece, Quaternion.Identity, Vector3.Zero, Turned(2, 2), middle, _ => Bare(0.075));
    }

    private static (double Red, double Green, double Blue) Bare(double grey) => (grey * 1.12, grey, grey * 0.92);

    /// <summary>A box this far to each side of its middle, that has lost so many corners.</summary>
    private HighlandFracture Cut(Vec half, int cuts, Func<Vec> next)
    {
        var piece = HighlandFracture.Box(half * -1, half);
        for (var cut = 0; cut < cuts; cut++)
        {
            var way = next().Unit();
            var (from, to) = piece.Along(way);
            piece = piece.Behind(way, to - ((to - from) * (0.05 + (0.25 * Chance())))) ?? piece;
        }

        return piece;
    }

    /// <summary>Turned any way round, and leaning by chance.</summary>
    private Quaternion Turned(double forth, double aside) =>
        Quaternion.CreateFromYawPitchRoll(2 * MathF.PI * (float)Chance(), (float)(forth * (Chance() - 0.5)), (float)(aside * (Chance() - 0.5)));

    /// <summary>Adds a piece: bent about a hinge, turned as it lies, and put where it is.</summary>
    private void Add(HighlandFracture? piece, Quaternion bent, Vector3 hinge, Quaternion lies, Vector3 middle, Func<Vec, (double Red, double Green, double Blue)> colour) => piece?.AddTo((a, b, c, way) =>
    {
        var (red, green, blue) = colour(way);
        Vector3 Out(Vector3 v) => Vector3.Transform(Vector3.Transform(v, bent), lies);
        var normal = Out(way.ToVector3());
        int Corner(Vec corner)
        {
            var place = Vector3.Transform(hinge, lies) + Out(corner.ToVector3() - hinge) + middle;
            colours.AddRange([Byte(red), Byte(green), Byte(blue), 255]);
            return builder.Vertex(place.X, place.Y, place.Z, normal.X, normal.Y, normal.Z);
        }

        builder.Triangle(Corner(a), Corner(b), Corner(c));
    });

    private static byte Byte(double share) => (byte)Math.Round(share * 255);
}

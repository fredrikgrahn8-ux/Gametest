using System.Numerics;

namespace Gametest.Generators;

/// <summary>What fell when the silo was cut open and was left lying before the hatch: bits of its plate, and lumps of slag.</summary>
public static class HighlandDebris
{
    /// <summary>All of it as one mesh in the place's own coordinates, and four bytes a vertex: its colour, and one.</summary>
    public static (Mesh Mesh, byte[] Colours) Build(HighlandMesh ground, int seed)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var (builder, colours) = (new MeshBuilder(), new List<byte>());
        var number = 0;
        double Chance() => HighlandStone.Chance(number++, seed + 4242);
        for (var i = 0; i < 46; i++)
        {
            var isPlate = i < 15;
            var forth = (i % 5 == 4 ? -1 : 1) * (1.55 + (2.3 * Math.Pow(Chance(), 1.6)));
            var across = 2.4 * (Chance() - 0.5);
            var (x, z) = ((forth * HighlandStead.HatchEast) + (across * HighlandStead.HatchNorth), (forth * HighlandStead.HatchNorth) - (across * HighlandStead.HatchEast));
            var size = isPlate ? 0.045 + (0.13 * Math.Pow(Chance(), 1.7)) : 0.012 + (0.022 * Chance());
            // A plate is six millimetres; slag has run together in drops and cakes.
            var piece = HighlandFracture.Box(new Vec(-size, isPlate ? -0.004 : -0.4 * size, -0.7 * size), new Vec(size, isPlate ? 0.004 : 0.4 * size, 0.7 * size));
            for (var cut = 0; cut < (isPlate ? 4 : 6); cut++)
            {
                var way = new Vec(Chance() - 0.5, isPlate ? 0 : Chance() - 0.5, Chance() - 0.5).Unit();
                var (from, to) = piece.Along(way);
                piece = piece.Behind(way, to - ((to - from) * (0.05 + (0.25 * Chance())))) ?? piece;
            }

            var height = ground.Drawn(x, z).Height;
            var turned = Quaternion.CreateFromYawPitchRoll(2 * MathF.PI * (float)Chance(), (float)((isPlate ? 0.35 : 2) * (Chance() - 0.5)), (float)((isPlate ? 0.3 : 2) * (Chance() - 0.5)));
            var at = new Vector3((float)x, height + (isPlate ? 0.012f : 0.4f * (float)size), (float)z);
            // Some with the casing's own green left on one side, the rest bare, dark or rusty.
            var grey = isPlate ? 0.2 + (0.16 * Chance()) : 0.075;
            var (red, green, blue) = isPlate && Chance() < 0.4 ? (0.42, 0.45, 0.4) : (grey * 1.08, grey, grey * 0.95);
            piece.AddTo((a, b, c, way) =>
            {
                var normal = Vector3.Transform(way.ToVector3(), turned);
                int Corner(Vec corner)
                {
                    var place = Vector3.Transform(corner.ToVector3(), turned) + at;
                    colours.AddRange([Byte(red), Byte(green), Byte(blue), 255]);
                    return builder.Vertex(place.X, place.Y, place.Z, normal.X, normal.Y, normal.Z);
                }

                builder.Triangle(Corner(a), Corner(b), Corner(c));
            });
        }

        return (builder.Build(), [.. colours]);
    }

    private static byte Byte(double share) => (byte)Math.Round(share * 255);
}

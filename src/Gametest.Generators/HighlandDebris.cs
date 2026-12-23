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
            var size = isPlate ? 0.045 + (0.12 * Math.Pow(Chance(), 1.7)) : 0.012 + (0.022 * Chance());
            // A plate is ten millimetres; slag has run together in drops and cakes.
            var piece = HighlandFracture.Box(new Vec(-size, isPlate ? -0.005 : -0.4 * size, -0.7 * size), new Vec(size, isPlate ? 0.005 : 0.4 * size, 0.7 * size));
            for (var cut = 0; cut < (isPlate ? 4 : 6); cut++)
            {
                var way = new Vec(Chance() - 0.5, isPlate ? 0 : Chance() - 0.5, Chance() - 0.5).Unit();
                var (from, to) = piece.Along(way);
                piece = piece.Behind(way, to - ((to - from) * (0.05 + (0.25 * Chance())))) ?? piece;
            }

            // It was wrenched off: one corner is bent, some a little and some right up.
            var over = new Vec(Chance() - 0.5, 0, Chance() - 0.5).Unit();
            var (least, most) = piece.Along(over);
            var at = most - ((most - least) * (0.25 + (0.3 * Chance())));
            var bend = (float)((0.35 + (0.9 * Chance())) * (Chance() < 0.7 ? 1 : -1));
            var lies = Quaternion.CreateFromYawPitchRoll(2 * MathF.PI * (float)Chance(), (float)((isPlate ? 0.9 : 2) * (Chance() - 0.5)), (float)((isPlate ? 0.8 : 2) * (Chance() - 0.5)));
            // Trodden down and dug in where they fell: of most, one end is under the earth.
            var middle = new Vector3((float)x, ground.Drawn(x, z).Height + (isPlate ? (float)(size * 0.12 * (Chance() - 0.35)) : 0.3f * (float)size), (float)z);
            // Some with the casing's own green left on their upper side, the rest bare, dark or rusty.
            var grey = isPlate ? 0.17 + (0.15 * Chance()) : 0.075;
            var isPainted = isPlate && Chance() < 0.3;
            var bent = Quaternion.CreateFromAxisAngle(new Vec(-over.Z, 0, over.X).ToVector3(), bend);
            foreach (var (part, isBent) in isPlate ? new[] { (piece.Behind(over, at), false), (piece.Behind(over * -1, -at), true) } : [(piece, false)])
            {
                part?.AddTo((a, b, c, way) =>
                {
                    var (red, green, blue) = isPainted && way.Y > 0.9 ? (0.33, 0.36, 0.31) : (grey * 1.12, grey, grey * 0.92);
                    Vector3 Turned(Vector3 v) => Vector3.Transform(isBent ? Vector3.Transform(v, bent) : v, lies);
                    var normal = Turned(way.ToVector3());
                    int Corner(Vec corner)
                    {
                        var hinge = (over * at).ToVector3();
                        var place = Vector3.Transform(hinge, lies) + Turned(corner.ToVector3() - hinge) + middle;
                        colours.AddRange([Byte(red), Byte(green), Byte(blue), 255]);
                        return builder.Vertex(place.X, place.Y, place.Z, normal.X, normal.Y, normal.Z);
                    }

                    builder.Triangle(Corner(a), Corner(b), Corner(c));
                });
            }
        }

        return (builder.Build(), [.. colours]);
    }

    private static byte Byte(double share) => (byte)Math.Round(share * 255);
}

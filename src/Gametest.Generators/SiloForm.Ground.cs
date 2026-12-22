using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>
/// Where the silo meets the ground. It has stood there for years: the wind has laid sand over its feet, most on the side away from it, and a long low drift between the legs. What has been
/// cut out has dug its corner into sand that was already there.
/// </content>
public static partial class SiloForm
{
    /// <summary>The sand that has gathered, whatever the job has done.</summary>
    private static Mesh DriftedSand()
    {
        var heaps = new List<Mesh>();
        for (var i = 0; i < Legs.Length; i++)
        {
            var (x, z) = Legs[i];
            // Longer towards the silo's middle, and highest at the leg itself.
            heaps.Add(Heap(new Vec(x * Post, 0, z * Post), new Vec(x * (Post - 90 - 60 * Chance(1000 + i, 0)), 0, z * (Post - 40)), 330 + 190 * Chance(1010 + i, 0), 330 + 220 * Chance(1020 + i, 0), 66 + 30 * Chance(1030 + i, 0), i));
        }

        // The drift under the silo, from the wind's side.
        heaps.Add(Heap(new Vec(-300, 0, -620), new Vec(150, 0, -500), 1050, 560, 150, 7));
        return CarbineShapes.Join(heaps);
    }

    /// <summary>The sand round the corners of the pieces that fell, thrown up by them.</summary>
    private static Mesh ThrownSand(Side[] sides) => CarbineShapes.Join(sides.Select((s, i) =>
    {
        var at = s.At(-1072, 0, 262);
        return Heap(at + Up * 0, at + s.Right * 40, 330, 250, 74, 20 + i);
    }));

    /// <summary>A low heap: its top, the middle of its foot, how far that reaches along x and z, and how high it is. It keeps within the silo's box.</summary>
    private static Mesh Heap(Vec top, Vec middle, double alongX, double alongZ, double high, int seed)
    {
        const int sides = 7;
        (double X, double Z)[] Ring(Vec about, double share, double uneven, double most, double less) =>
        [
            .. Enumerable.Range(0, sides).Select(i =>
            {
                var (sin, cos) = Math.SinCos(-2 * Math.PI * i / sides);
                var wide = share * (1 + uneven * (Chance(1100 + 20 * seed + i, 1) - 0.5));
                // Here it reaches the end of the box, and there it leaves a foot's edge bare.
                var least = most - less * Chance(1100 + 20 * seed + i, 2);
                return (Math.Clamp(about.X + alongX * wide * cos, -least, least), Math.Clamp(about.Z + alongZ * wide * sin, -least, least));
            }),
        ];
        return Mound((0, Ring(middle, 1, 0.3, Half - 1, 60)), (0.6 * high, Ring((middle + top) * 0.5, 0.52, 0.2, Half - 26, 50)), (high, Ring(top, 0.19, 0, Half - 50, 6)));
    }
}

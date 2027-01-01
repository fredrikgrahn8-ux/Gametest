namespace Gametest.Logic;

/// <summary>
/// The small world's large features, baked once from the planet's seed (concept 14.2, layer 1: tectonics and
/// macro-topography; 16.6: "the planet's large features are baked once"). A grid point every 8 m across the 4 by
/// 4 km small world, each height a whole number of centimetres above the water surface.
/// </summary>
/// <remarks>
/// The landscape runs east to west: a fjord's arm in the south-west corner, a valley 1.2 km west of the border, the
/// plain at the border (x = 0), and a ridge 1.2 km east of it. Everything but the unevenness along the crest and the
/// floor is integer arithmetic; that unevenness is FastNoiseLite, read once per grid row and rounded to whole
/// centimetres.
/// </remarks>
public sealed class CoarseMap
{
    /// <summary>The distance between two grid points, in centimetres.</summary>
    public const int StepCm = 800;

    /// <summary>Half the side of the small world: x and z run from minus this to plus this.</summary>
    public const int HalfSizeCm = 200_000;

    /// <summary>The grid points along each side.</summary>
    public const int Points = (2 * HalfSizeCm / StepCm) + 1;

    /// <summary>The height of the plain where the valley's and the ridge's slopes meet, at the border.</summary>
    public const int PlainCm = 9_000;

    // The ridge (14.2, layer 1: a tectonic range): its crest 1.2 km east of the border, 200 m high give or take
    // 15 m along its length; its slopes fall to the plain 1.2 km from the crest.
    private const int RidgeCrestXCm = 120_000;
    private const int RidgeCrestCm = 20_000;
    private const int RidgeUnevennessCm = 1_500;

    // The valley (14.2, layer 1: a river valley): its floor 1.2 km west of the border, 30 m high give or take 8 m;
    // its slopes rise to the plain 1.2 km from the floor.
    private const int ValleyFloorXCm = -120_000;
    private const int ValleyFloorCm = 3_000;
    private const int ValleyUnevennessCm = 800;

    private const int SlopeReachCm = 120_000;

    // The fjord's arm (14.2, layer 1: a deep fjord): a straight arm of water from beyond the south-west corner
    // towards the valley's mouth, 450 m from its middle line to the shore, then a 200 m shore up to the land.
    private const int FjordStartXCm = -240_000;
    private const int FjordStartZCm = -240_000;
    private const int FjordEndXCm = -130_000;
    private const int FjordEndZCm = -110_000;
    private const int FjordHalfWidthCm = 45_000;
    private const int FjordShoreCm = 20_000;
    private const int FjordBedCm = -100;

    // The unevenness is sampled along z at a fixed x, one line for the crest and another for the floor, so the two
    // do not rise and fall together.
    private const float RidgeNoiseXMetres = 0f;
    private const float ValleyNoiseXMetres = 1_000f;
    private const float UnevennessFrequencyPerMetre = 1f / 600f;

    private readonly int[] heightsCm;

    private CoarseMap(int[] heightsCm) => this.heightsCm = heightsCm;

    /// <summary>Whether a place lies within the small world, its edges counted: there the ground can be asked about it, and nowhere else.</summary>
    /// <param name="xCm">Its x, in centimetres.</param>
    /// <param name="zCm">Its z, in centimetres.</param>
    public static bool Reaches(int xCm, int zCm) => xCm is >= -HalfSizeCm and <= HalfSizeCm && zCm is >= -HalfSizeCm and <= HalfSizeCm;

    /// <summary>Bakes the coarse map from the planet's seed. The same seed always gives the same map.</summary>
    /// <param name="planet">The planet's base numbers.</param>
    /// <returns>The baked map.</returns>
    public static CoarseMap Bake(PlanetBase planet)
    {
        ArgumentNullException.ThrowIfNull(planet);
        var noise = new FastNoiseLite(planet.Seed);
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFractalType(FastNoiseLite.FractalType.FBm);
        noise.SetFractalOctaves(2);
        noise.SetFrequency(UnevennessFrequencyPerMetre);

        var heights = new int[Points * Points];
        for (var j = 0; j < Points; j++)
        {
            var zCm = CoordinateCm(j);
            var crestCm = RidgeCrestCm + Unevenness(noise, RidgeNoiseXMetres, zCm, RidgeUnevennessCm);
            var floorCm = ValleyFloorCm + Unevenness(noise, ValleyNoiseXMetres, zCm, ValleyUnevennessCm);
            for (var i = 0; i < Points; i++)
            {
                var xCm = CoordinateCm(i);
                var landCm = xCm >= 0 ? Ridge(xCm, crestCm) : Valley(xCm, floorCm);
                heights[(i * Points) + j] = FjordArm(xCm, zCm, landCm);
            }
        }

        return new CoarseMap(heights);
    }

    /// <summary>For tests: a map whose heights are given point by point instead of baked from a seed.</summary>
    /// <param name="heightAtGridCm">The height at grid point (i, j), in centimetres.</param>
    /// <returns>The map.</returns>
    internal static CoarseMap FromGrid(Func<int, int, int> heightAtGridCm)
    {
        var heights = new int[Points * Points];
        for (var i = 0; i < Points; i++)
        {
            for (var j = 0; j < Points; j++)
            {
                heights[(i * Points) + j] = heightAtGridCm(i, j);
            }
        }

        return new CoarseMap(heights);
    }

    /// <summary>The height at a grid point.</summary>
    /// <param name="i">The index along x, 0 to 500; 0 is x = −200 000 cm.</param>
    /// <param name="j">The index along z, 0 to 500; 0 is z = −200 000 cm.</param>
    /// <returns>The height in centimetres above the water surface.</returns>
    public int HeightAtGridCm(int i, int j)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(i);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(i, Points);
        ArgumentOutOfRangeException.ThrowIfNegative(j);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(j, Points);
        return heightsCm[(i * Points) + j];
    }

    private static int CoordinateCm(int index) => (index * StepCm) - HalfSizeCm;

    /// <summary>
    /// 14.2, layer 1: the ridge east of the border. It stands from the plain to its crest and back, falling
    /// evenly over <see cref="SlopeReachCm"/> on each side.
    /// </summary>
    private static int Ridge(int xCm, int crestCm) =>
        PlainCm + Share(crestCm - PlainCm, Math.Abs(xCm - RidgeCrestXCm));

    /// <summary>
    /// 14.2, layer 1: the valley west of the border. It sinks from the plain to its floor and back, falling
    /// evenly over <see cref="SlopeReachCm"/> on each side.
    /// </summary>
    private static int Valley(int xCm, int floorCm) =>
        PlainCm - Share(PlainCm - floorCm, Math.Abs(xCm - ValleyFloorXCm));

    /// <summary>The part of <paramref name="fullCm"/> left at a distance from the crest or the floor.</summary>
    private static int Share(int fullCm, int distanceCm)
    {
        var left = Math.Max(0, SlopeReachCm - distanceCm);
        return (int)((long)fullCm * left / SlopeReachCm);
    }

    /// <summary>
    /// 14.2, layer 1: the fjord's arm in the south-west. Water below the surface within its half width; a shore
    /// rising evenly from the water's edge to the land; the land itself beyond the shore.
    /// </summary>
    private static int FjordArm(int xCm, int zCm, int landCm)
    {
        var distanceCm = DistanceToFjordLineCm(xCm, zCm);
        if (distanceCm <= FjordHalfWidthCm)
        {
            return FjordBedCm - (int)((FjordHalfWidthCm - distanceCm) / 10);
        }

        var shoreCm = distanceCm - FjordHalfWidthCm;
        if (shoreCm >= FjordShoreCm)
        {
            return landCm;
        }

        return (int)((long)landCm * shoreCm / FjordShoreCm);
    }

    /// <summary>The distance from a point to the fjord's middle line, a segment, in whole centimetres.</summary>
    private static long DistanceToFjordLineCm(int xCm, int zCm)
    {
        const long lineX = FjordEndXCm - FjordStartXCm;
        const long lineZ = FjordEndZCm - FjordStartZCm;
        const long lineSquared = (lineX * lineX) + (lineZ * lineZ);
        long px = xCm - FjordStartXCm;
        long pz = zCm - FjordStartZCm;
        var along = Math.Clamp((px * lineX) + (pz * lineZ), 0, lineSquared);
        var dx = px - (lineX * along / lineSquared);
        var dz = pz - (lineZ * along / lineSquared);
        return IntegerSquareRoot((dx * dx) + (dz * dz));
    }

    /// <summary>The whole square root, rounded down, worked out with integers only.</summary>
    private static long IntegerSquareRoot(long value)
    {
        var rest = value;
        var root = 0L;
        var bit = 1L << 62;
        while (bit > rest)
        {
            bit >>= 2;
        }

        while (bit != 0)
        {
            if (rest >= root + bit)
            {
                rest -= root + bit;
                root = (root >> 1) + bit;
            }
            else
            {
                root >>= 1;
            }

            bit >>= 2;
        }

        return root;
    }

    /// <summary>
    /// The gentle unevenness along a crest or a floor: FastNoiseLite at one point of the line, held to −1..1,
    /// scaled and rounded half away from zero to whole centimetres.
    /// </summary>
    private static int Unevenness(FastNoiseLite noise, float xMetres, int zCm, int amplitudeCm)
    {
        var value = Math.Clamp(noise.GetNoise(xMetres, zCm / 100f), -1f, 1f);
        return (int)Math.Round((double)value * amplitudeCm, MidpointRounding.AwayFromZero);
    }
}

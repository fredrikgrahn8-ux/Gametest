namespace Gametest.Logic;

/// <summary>
/// The height of the ground at any point of the small world, and whether a person can walk there (concept 14.2,
/// layers 1 and 2: the coarse map read between its grid points, plus the fine unevenness on top).
/// </summary>
/// <remarks>
/// Everything but the unevenness is integer arithmetic, so a point has the same height to the centimetre on every
/// machine. The unevenness is FastNoiseLite, set up once and only read afterwards, rounded to whole centimetres.
/// </remarks>
public sealed class Ground
{
    /// <summary>How far the fine unevenness reaches above and below the coarse map, in centimetres.</summary>
    public const int DetailAmplitudeCm = 150;

    /// <summary>The distance over which the slope is measured, in centimetres.</summary>
    public const int SlopeRunCm = 100;

    /// <summary>The largest rise over <see cref="SlopeRunCm"/> that is still passable: 100 cm over 100 cm, 45°.</summary>
    public const int SteepestRiseCm = 100;

    private const int WaterBelowCm = 50;
    private const int RockRiseCm = 40;
    private const int RockAboveCm = 16_000;
    private const int SoftBelowCm = 6_000;
    private const float DetailFrequencyPerMetre = 1f / 64f;
    private const int DetailOctaves = 3;
    private const int CellsPerSide = CoarseMap.Points - 1;
    private const long CellAreaCm2 = (long)CoarseMap.StepCm * CoarseMap.StepCm;

    private static readonly Lazy<Ground> SmallWorldGround =
        new(() => new Ground(CoarseMap.Bake(PlanetBase.SmallWorld), PlanetBase.SmallWorld.Seed));

    private readonly CoarseMap map;
    private readonly FastNoiseLite detail;
    private readonly int detailAmplitudeCm;

    /// <summary>The ground of a coarse map, with its fine unevenness worked out from a seed.</summary>
    /// <param name="map">The coarse map.</param>
    /// <param name="seed">The seed of the fine unevenness.</param>
    public Ground(CoarseMap map, int seed)
        : this(map, seed, DetailAmplitudeCm)
    {
    }

    /// <summary>For tests: the same ground with the fine unevenness turned up, down or off.</summary>
    internal Ground(CoarseMap map, int seed, int detailAmplitudeCm)
    {
        ArgumentNullException.ThrowIfNull(map);
        this.map = map;
        this.detailAmplitudeCm = detailAmplitudeCm;
        detail = new FastNoiseLite(seed);
        detail.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        detail.SetFractalType(FastNoiseLite.FractalType.FBm);
        detail.SetFractalOctaves(DetailOctaves);
        detail.SetFrequency(DetailFrequencyPerMetre);
    }

    /// <summary>The small world's ground, seed 1: baked the first time it is asked for, then shared.</summary>
    public static Ground SmallWorld => SmallWorldGround.Value;

    /// <summary>The height of the ground at a point.</summary>
    /// <param name="xCm">East of the border, −200 000 to 200 000.</param>
    /// <param name="zCm">North of the middle, −200 000 to 200 000.</param>
    /// <returns>The height in whole centimetres above the water surface.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The point lies outside the small world.</exception>
    public int HeightCm(int xCm, int zCm)
    {
        ThrowIfOutside(xCm, nameof(xCm));
        ThrowIfOutside(zCm, nameof(zCm));
        return CoarseHeightCm(xCm, zCm) + DetailCm(xCm, zCm);
    }

    /// <summary>
    /// Whether a person can walk at a point: dry ground, and a rise of at most 100 cm over 100 cm both along x and
    /// along z. At the east and north edges the slope is measured towards the west and the south instead.
    /// </summary>
    /// <param name="xCm">East of the border, −200 000 to 200 000.</param>
    /// <param name="zCm">North of the middle, −200 000 to 200 000.</param>
    /// <returns>True when the point is passable on foot.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The point lies outside the small world.</exception>
    public bool Passable(int xCm, int zCm)
    {
        var hereCm = HeightCm(xCm, zCm);
        if (hereCm <= 0)
        {
            return false;
        }

        var alongXCm = HeightCm(Neighbour(xCm), zCm) - hereCm;
        var alongZCm = HeightCm(xCm, Neighbour(zCm)) - hereCm;
        return Math.Abs(alongXCm) <= SteepestRiseCm && Math.Abs(alongZCm) <= SteepestRiseCm;
    }

    /// <summary>
    /// What the ground at a point is like, the first match winning: water under 50 cm of height, rock where the rise
    /// over <see cref="SlopeRunCm"/> is over 40 cm in x or in z or the height is over 16 000 cm, soft under 6 000 cm
    /// of height, and firm otherwise.
    /// </summary>
    /// <param name="xCm">East of the border, −200 000 to 200 000.</param>
    /// <param name="zCm">North of the middle, −200 000 to 200 000.</param>
    /// <returns>The kind of ground.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The point lies outside the small world.</exception>
    public GroundKind KindAt(int xCm, int zCm)
    {
        var hereCm = HeightCm(xCm, zCm);
        if (hereCm < WaterBelowCm)
        {
            return GroundKind.Water;
        }

        var alongXCm = HeightCm(Neighbour(xCm), zCm) - hereCm;
        var alongZCm = HeightCm(xCm, Neighbour(zCm)) - hereCm;
        if (Math.Abs(alongXCm) > RockRiseCm || Math.Abs(alongZCm) > RockRiseCm || hereCm > RockAboveCm)
        {
            return GroundKind.Rock;
        }

        return hereCm < SoftBelowCm ? GroundKind.Soft : GroundKind.Firm;
    }

    private static void ThrowIfOutside(int cm, string name)
    {
        if (cm < -CoarseMap.HalfSizeCm || cm > CoarseMap.HalfSizeCm)
        {
            throw new ArgumentOutOfRangeException(name, cm, "outside the small world");
        }
    }

    private static int Neighbour(int cm) =>
        cm + SlopeRunCm <= CoarseMap.HalfSizeCm ? cm + SlopeRunCm : cm - SlopeRunCm;

    /// <summary>
    /// The coarse map read between its four nearest grid points, weighted by area, with integers only. The offset
    /// from the west and south edge is never negative, so its division is the floor; the last cell takes the edge.
    /// </summary>
    /// <param name="xCm">East of the border, −200 000 to 200 000.</param>
    /// <param name="zCm">North of the middle, −200 000 to 200 000.</param>
    /// <returns>The coarse height in whole centimetres above the water surface, without the fine unevenness.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The point lies outside the small world.</exception>
    public int CoarseHeightCm(int xCm, int zCm)
    {
        ThrowIfOutside(xCm, nameof(xCm));
        ThrowIfOutside(zCm, nameof(zCm));
        var (i, rx) = Cell(xCm);
        var (j, rz) = Cell(zCm);
        long wx = CoarseMap.StepCm - rx;
        long wz = CoarseMap.StepCm - rz;
        var sum = (map.HeightAtGridCm(i, j) * wx * wz)
            + (map.HeightAtGridCm(i + 1, j) * rx * wz)
            + (map.HeightAtGridCm(i, j + 1) * wx * rz)
            + (map.HeightAtGridCm(i + 1, j + 1) * rx * rz);
        return (int)DivideRoundingAwayFromZero(sum, CellAreaCm2);
    }

    private static (int Index, long RestCm) Cell(int cm)
    {
        var offsetCm = cm + CoarseMap.HalfSizeCm;
        var index = Math.Min(offsetCm / CoarseMap.StepCm, CellsPerSide - 1);
        return (index, offsetCm - ((long)index * CoarseMap.StepCm));
    }

    private static long DivideRoundingAwayFromZero(long value, long divisor) =>
        value >= 0 ? (value + (divisor / 2)) / divisor : -((-value + (divisor / 2)) / divisor);

    /// <summary>The fine unevenness at a point, held to −1..1, scaled and rounded half away from zero.</summary>
    private int DetailCm(int xCm, int zCm)
    {
        var value = Math.Clamp(detail.GetNoise(xCm / 100f, zCm / 100f), -1f, 1f);
        return (int)Math.Round((double)value * detailAmplitudeCm, MidpointRounding.AwayFromZero);
    }
}

namespace Gametest.Logic;

/// <summary>The rounding of a coarse marker: a rough bearing and a rough distance, never the thing itself.</summary>
public static class CoarseMarker
{
    /// <summary>A marker is worked out this often, in turns (every two seconds).</summary>
    public const int EveryTurns = 20;

    private const double CentiDegreesPerRadian = 18_000 / Math.PI;
    private const int BearingStep = 1000;
    private const long DistanceStepCm = 25_000;
    private const int DistanceStepMetres = 250;

    /// <summary>
    /// The bearing of an offset, in the game's heading convention (heading h faces (sin h, -cos h) on the ground: 0
    /// faces -z, 9000 faces +x), rounded to the nearest 10 degrees with ties away from zero.
    /// </summary>
    /// <param name="dxCm">The x offset in centimetres.</param>
    /// <param name="dzCm">The z offset in centimetres.</param>
    /// <returns>The bearing in centi-degrees, in (-18000, 18000]; 0 for no offset.</returns>
    public static int BearingCentiDegrees(int dxCm, int dzCm)
    {
        if (dxCm == 0 && dzCm == 0)
        {
            return 0;
        }

        var exact = Math.Atan2(dxCm, -(double)dzCm) * CentiDegreesPerRadian;
        var whole = Math.Round(exact, MidpointRounding.AwayFromZero);
        var rounded = (int)Math.Round(whole / BearingStep, MidpointRounding.AwayFromZero) * BearingStep;
        return rounded == -18_000 ? 18_000 : rounded;
    }

    /// <summary>The distance rounded to the nearest 250 m, half up, and at least 250 m.</summary>
    /// <param name="distanceCm">The distance in centimetres, 0 or more.</param>
    /// <returns>The rough distance in metres.</returns>
    public static int RoughDistanceMetres(long distanceCm)
    {
        var steps = (distanceCm + (DistanceStepCm / 2)) / DistanceStepCm;
        return (int)Math.Max(1, steps) * DistanceStepMetres;
    }
}

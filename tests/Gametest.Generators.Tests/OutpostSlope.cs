using Gametest.Logic;

namespace Gametest.Generators.Tests;

/// <summary>The rules' own ground at the outpost, from the town's middle: it falls some four metres from the depot to the gate.</summary>
internal static class OutpostSlope
{
    private const int MiddleXCm = -185_000;
    private const int MiddleZCm = 33_000;
    private static readonly int Under = Ground.SmallWorld.HeightCm(MiddleXCm, MiddleZCm);

    /// <summary>The height at a point, in metres; between whole centimetres it is drawn on from the nearest.</summary>
    public static double Height(double x, double z) =>
        (Ground.SmallWorld.HeightCm(MiddleXCm + (int)Math.Round(100 * x), MiddleZCm + (int)Math.Round(100 * z)) - Under) / 100.0;
}

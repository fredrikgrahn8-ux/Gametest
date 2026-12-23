using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// The lightest grip there is: one flat bar, bent to a loop and wound with waxed cord. Over and under the cord it is open. It is warm to hold in the cold, and is mended with whatever cord there is.
/// </summary>
internal static class CarbineCordGrip
{
    // Where the cord begins and ends down the grip, and in how many turns.
    private const double From = 24;
    private const double To = 101;
    private const int Turns = 9;

    // How much more or less each turn is across than it should be.
    private static readonly double[] Uneven = [0, 0.9, -0.5, 0.6, -0.9, 0.3, 1, -0.7, 0.2];

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Grip("grip-cord", "corded grip", Build, Wears);

    private static Vector3 On(CarbineLayout m, double down, double ahead = 0, double right = 0) => At(m.OnGrip(down, ahead).X, m.OnGrip(down, ahead).Y, right);

    /// <summary>How much more it is to each side at its middle than at its ends: the cord is laid double there.</summary>
    private static double Swells(double down) => 1.6 * Math.Sin(Math.PI * Math.Clamp((down - From) / (To - From), 0, 1));

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        // A flat bar, whose bends are as wide as a hammer makes them.
        yield return new("grip loop", Sweep.Along(
            [
                On(m, -8, 19), On(m, 40, 19), On(m, 102, 19.5), On(m, 109, 18), On(m, 115, 12.5), On(m, 117, 4), On(m, 117, -4), On(m, 115, -12.5), On(m, 109, -18), On(m, 102, -19.5), On(m, 40, -19), On(m, -8, -19),
            ],
            Rectangle(6, 14.2), Crease, Vector3.UnitZ), Treatment.PhosphatedSteel);

        // Each turn is pressed flat by the hand and meets the next in a furrow, and no two are quite alike: it was wound by hand. It lies aslant, for the cord goes on to the next.
        const double slant = 0.055;
        var (s, c) = Math.SinCos(Math.Atan2(sin, cos) - slant);
        var pitch = (To - From) / Turns;
        Frame Round(double down, double less)
        {
            var turn = Math.Clamp((int)((down - From) / pitch), 0, Turns - 1);
            var swell = 2 * Swells(down) - 2 * less + Uneven[turn];
            return new(On(m, down), Vector3.UnitZ, new Vector3((float)c, (float)-s, 0), CarbineTarget.Oval(30 + swell, 50 + swell, 12));
        }

        // The first turn is only a ring, laid round the bar: one sees in over it, between the bar's two legs, for there is nothing there.
        const double rope = 4.6;
        var ring = Sweep.Along([.. Enumerable.Range(0, 12).Select(i =>
        {
            // Its ends meet under the front leg.
            var (sin1, cos1) = Math.SinCos(2 * Math.PI * i / 11);
            var (ahead, right) = ((23.7 - rope) * cos1, (15 - rope) * sin1);
            return On(m, From + pitch / 2 - ahead * slant, ahead, right);
        })], Profiles.Ellipse(M(2 * rope - 2), M(2 * rope), 6), 65f, new Vector3((float)-sin, (float)-cos, 0));
        yield return new("grip", Join([ring, Loft.Between(
            [.. Enumerable.Range(1, Turns - 1).SelectMany(i => new[] { Round(From + i * pitch + 0.01, 1.7), Round(From + (i + 0.2) * pitch, 0), Round(From + (i + 0.8) * pitch, 0) }), Round(To - 0.01, 1.7)],
            62f)]), Treatment.Cord);

        // The end is taken back over the last turns on the left, and tucked in under one of them.
        yield return new("grip knot", Join([
            Sweep.Along([On(m, 99, 9, -12), On(m, 95, 6, -17), On(m, 86, 1, -18.6), On(m, 77, -4, -18.4), On(m, 71, -7, -17), On(m, 67, -9, -12.5)], Profiles.Ellipse(M(6), M(3.6), 8), 65f, Vector3.UnitX),
        ]), Treatment.Cord);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Touch("grip hand", On(m, 22), On(m, 100), 34, 1),
        CarbineWear.Knock("grip foot", On(m, 116, -10), On(m, 116, 10), 17, 1),
        CarbineWear.Knock("grip loop", On(m, 6, -20), On(m, 16, -20), 13, 0.4),
        CarbineWear.Dirt("grip cord", On(m, To, -14), On(m, To, 14), 17, 0.8),
        CarbineWear.Dirt("grip cord", On(m, From, -14), On(m, From, 14), 17, 0.6),
    ];
}

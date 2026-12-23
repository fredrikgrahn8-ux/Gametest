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

        // Each turn is round outside and meets the next in a furrow. It lies aslant, for the cord goes on to the next.
        const double slant = 0.055;
        var (s, c) = Math.SinCos(Math.Atan2(sin, cos) - slant);
        var pitch = (To - From) / Turns;
        Frame Round(double down, double less)
        {
            var swell = 2 * Swells(down) - 2 * less;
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
        })], Profiles.Ellipse(M(2 * rope), M(2 * rope), 6), 65f, new Vector3((float)-sin, (float)-cos, 0));
        yield return new("grip", Join([ring, Loft.Between(
            [.. Enumerable.Range(1, Turns - 1).SelectMany(i => new[] { Round(From + i * pitch, 2.3), Round(From + (i + 0.28) * pitch, 0), Round(From + (i + 0.72) * pitch, 0) }), Round(To, 2.3)],
            62f)]), Treatment.Cord);

        // The end is taken back over the last turns on the left, under itself, and hangs out below.
        yield return new("grip knot", Join([
            Sweep.Along(
                [On(m, 77, -15, -13.5), On(m, 84, -9, -17), On(m, 92, -1, -18), On(m, 100, 6, -16.6), On(m, 106, 9, -13.5), On(m, 114, 8, -12.5)], Profiles.Ellipse(M(5), M(5), 8), 65f, Vector3.UnitX),
            Sweep.Along([On(m, 90, 11, -14), On(m, 92, 7, -18.2), On(m, 94, 2, -20), On(m, 96, -3, -18.2), On(m, 98, -7, -14)], Profiles.Ellipse(M(5), M(5), 8), 65f, Vector3.UnitY),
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

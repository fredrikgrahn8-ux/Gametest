using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>
/// The listening buoy: a mast on three short feet with its battery low down, a drum of slotted plate that it hears through, a cable down its side, and a cage for the lamp at its top. The lamp itself is not here: it is
/// the match's own, which says whether it has heard somebody.
/// </summary>
/// <remarks>The origin is the middle of the ground under it. It is as high as the match's post, and over the knee no broader than the lamp: nobody is hidden by it who was not before.</remarks>
public static class BuoyForm
{
    /// <summary>The most triangles that it may have.</summary>
    public const int MostTriangles = 2400;

    /// <summary>How high the post is, in millimetres: the lamp stands on it.</summary>
    public const int PostMm = 2000;

    /// <summary>How broad the lamp is.</summary>
    public const int LampMm = 300;

    private const double MastRadius = 46;
    private static readonly int[] Collars = [720, 1010, 1240, 1700, 1900];

    /// <summary>Builds the bodies.</summary>
    public static IReadOnlyList<ThingPart> Build()
    {
        var ways = Enumerable.Range(0, 3).Select(i => Math.SinCos((2 * Math.PI * i / 3) + 0.4)).Select(a => new Vec(a.Cos, 0, a.Sin)).ToArray();
        return
        [
            new("mast", Round(default, Up, 12, (-60, MastRadius), (1290, MastRadius), (1296, 38), (PostMm - 24, 38)), ThingTreatment.PaintedCasing),
            new("feet", CarbineShapes.Join(ways.SelectMany(w => new[]
            {
                Bar((w * 30) + (Up * 300), (w * 330) + (Up * 14), Up, 34, 26, 4), Plate(Side.Level(w * 330, w), -30, 16, 3, CutRectangle(-62, 62, -46, 46, 14)),
            })), ThingTreatment.PaintedFrame),
            new("battery", Stack(Side.Level(ways[0] * 74, ways[0]), (330, CutRectangle(-54, 46, -66, 66, 12)), (344, CutRectangle(-62, 54, -74, 74, 14)), (640, CutRectangle(-62, 54, -74, 74, 14)), (656, CutRectangle(-52, 44, -64, 64, 12))), ThingTreatment.PaintedFrame),
            new("battery's lid", Plate(Side.Facing(ways[0] * 126, ways[0]), 0, 7, 2, CutRectangle(-52, 52, 372, 612, 8)), ThingTreatment.PaintedForHands),
            // What it hears through: rings with gaps between them, round a dark inside.
            new("ear's inside", Round(Up * 1330, Up, 12, (0, 74), (330, 74)), ThingTreatment.Shade),
            new("ear", CarbineShapes.Join(Enumerable.Range(0, 9).Select(i => Round(Up * (1312 + (40 * i)), Up, 16, (0, 104), (5, 112), (21, 112), (26, 104)))), ThingTreatment.Galvanised),
            new("ear's ribs", CarbineShapes.Join(ways.Select(w => Bar((w * 108) + (Up * 1306), (w * 108) + (Up * 1666), w, 24, 16, 3))), ThingTreatment.PaintedFrame),
            new("cable", CarbineShapes.Join(
                [
                    Bar((ways[1] * 52) + (Up * 300), (ways[1] * 52) + (Up * 1310), ways[1], 12, 12, 3), Bar((ways[1] * 44) + (Up * 1660), (ways[1] * 44) + (Up * 1960), ways[1], 12, 12, 3),
                ]), ThingTreatment.Rubber),
            new("collars", CarbineShapes.Join(Collars.Select(y => Round(Up * y, Up, 12, (0, y > 1300 ? 48 : 58), (22, y > 1300 ? 48 : 58)))), ThingTreatment.CastMetal),
            new("lamp's seat", Round(Up * (PostMm - 40), Up, 16, (0, 60), (30, 128), (46, 128)), ThingTreatment.CastMetal),
            new("lamp's cage", CarbineShapes.Join(Enumerable.Range(0, 4).Select(i => Math.SinCos((Math.PI * i / 2) + 0.4)).Select(a => new Vec(a.Cos, 0, a.Sin)).SelectMany(w => new[]
            {
                Bar((w * 122) + (Up * (PostMm - 4)), (w * 158) + (Up * (PostMm + 110)), w, 13, 11), Bar((w * 158) + (Up * (PostMm + 104)), (w * 142) + (Up * (PostMm + 232)), w, 13, 11),
                Bar((w * 145) + (Up * (PostMm + 226)), (w * 20) + (Up * (PostMm + 312)), Up, 13, 11),
            }).Append(Round(Up * (PostMm + 302), Up, 10, (0, 34), (20, 30)))), ThingTreatment.DarkSteel),
        ];
    }

    /// <summary>Where use and weather wear it.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces() =>
        [ThingWear.Touch("battery's lid", new Vec(120, 400, 50), new Vec(120, 600, 50), 90, 0.6), ThingWear.Dirt("feet", new Vec(-200, 20, 0), new Vec(200, 20, 0), 260, 0.9), ThingWear.Scuff("mast", new Vec(0, 700, 0), new Vec(0, 1200, 0), 70, 0.5)];
}

using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>
/// What the lock is for, and where one sees from afar how it is: on either worked side a yoke across the vessel, with two claws over the ring on its wall, on two
/// rods that go down outside the casing. The rods stand on two dogs that the lock pushes out through the casing. When it is opened the dogs go in, and the yoke
/// and its rods slide down until the rods stand on the frame's beam; the claws have folded up on their way past the ring. When it is broken only the right dog gives way, and the yoke hangs
/// askew from the other, with a bent rod under its lower end.
/// </content>
public static partial class SiloForm
{
    // The rods, to the left and the right of the side's middle, and how far out from the casing they and the yoke are.
    private const double RodAt = 725;
    private const double RodOut = 90;

    // The yoke's middle while the lock is shut: its claws are on the ring. The rods are so long down from there.
    private const double YokeUp = 4392;
    private const double YokeHalf = 800;
    private const double YokeHigh = 170;
    private const double DogUp = 1700;

    // How far down it has gone when the rods stand on the beam.
    private const double YokeFalls = DogUp - BaseHigh;

    // How far down the right end of a broken one is, whose rod has bent.
    private const double YokeHangs = 730;

    // The top of the ring that the claws hold.
    private const double RingTop = 4311;

    private static readonly double[] ClawsAt = [-330, 330];
    private static readonly double[] GuidesUp = [2780];

    /// <summary>The yokes with their rods, and the dogs. What guides them is the casing's, and stays.</summary>
    private static IEnumerable<ThingPart> Yokes(SiloLock how)
    {
        var (yokes, claws, rods, dogs, sheared) = (new List<Mesh>(), new List<Mesh>(), new List<Mesh>(), new List<Mesh>(), new List<Mesh>());
        foreach (var side in Fronts())
        {
            var falls = how == SiloLock.Open ? YokeFalls : 0;
            var slant = how == SiloLock.Broken ? -Math.Atan2(YokeHangs, 2 * RodAt) * 180 / Math.PI : 0;
            // The yoke's own side: its point is where the left rod holds it.
            var yoke = side.Moved(-RodAt, YokeUp - falls, RodOut).Turned(slant);
            var end = RodAt - YokeHalf;
            // Deeper in the middle, where it bends under what it holds.
            const double high = YokeHigh / 2;
            yokes.Add(Plate(yoke, -24, 34, 0, (2 * RodAt - end, high - 40), (2 * RodAt - end - 60, high), (end + 60, high), (end, high - 40), (end, -high + 60), (end + 300, -high), (2 * RodAt - end - 300, -high), (2 * RodAt - end, -high + 60)));
            foreach (var at in ClawsAt)
            {
                // Its arm goes in over the ring; folded, it stands up from the yoke.
                var arm = yoke.Moved(RodAt + at, high - 50, 10).Tipped(how == SiloLock.Shut ? 0 : 86);
                claws.Add(Plate(arm.Moved(0, 0, -372), 0, 398, 0, Rectangle(-44, 44, RingTop + 1 - YokeUp - high + 50, 34)));
            }

            foreach (var hand in new[] { -1, 1 })
            {
                var top = side.At(hand * RodAt, YokeUp - falls + 40, RodOut);
                var foot = side.At(hand * RodAt, DogUp - falls - 0.5, RodOut);
                var broken = how == SiloLock.Broken && hand > 0;
                dogs.Add(Plate(side, -40, how == SiloLock.Open ? 26 : broken ? 52 : RodOut + 32, 0, Rectangle(hand * RodAt - 42, hand * RodAt + 42, DogUp - 62, DogUp)));
                if (!broken)
                {
                    rods.Add(Bar(top, foot, side.Out, 60, 44));
                    continue;
                }

                // It came down with the yoke's end on it, and gave way under its guides.
                rods.Add(Tube([.. new (double U, double V, double Out, double Half)[]
                {
                    (RodAt - 6, YokeUp - YokeHangs + 40, RodOut, 30), (RodAt, GuidesUp[0] - 60, RodOut, 30),
                    (RodAt + 26, 1960, RodOut + 74, 31), (RodAt + 40, 1610, RodOut + 118, 33), (RodAt + 22, 1260, RodOut + 66, 31), (RodAt - 8, BaseHigh - 0.5, RodOut + 4, 30),
                }.Select(p => new[] { (1, 1), (-1, 1), (-1, -1), (1, -1) }.Select(c => side.At(p.U + c.Item1 * p.Half, p.V, p.Out + c.Item2 * 22)).ToArray())]));
                // The rest of the dog, bright where it has been sheared.
                sheared.Add(Plate(side.Moved(RodAt, DogUp - 31, 50), 0, 9, 0, (38, 26), (-12, 28), (-39, 12), (-36, -27), (40, -28)));
            }
        }

        yield return new("yokes", CarbineShapes.Join(yokes), ThingTreatment.PaintedFrame);
        yield return new("yoke claws", CarbineShapes.Join(claws), ThingTreatment.CastMetal);
        yield return new("yoke rods", CarbineShapes.Join(rods), ThingTreatment.PaintedFrame);
        yield return new("lock dogs", CarbineShapes.Join(dogs), ThingTreatment.CastMetal);
        if (sheared.Count > 0)
        {
            yield return new("sheared dogs", CarbineShapes.Join(sheared), ThingTreatment.TornSteel);
        }
    }

    /// <summary>What the rods slide in, on the casing's upper tier.</summary>
    private static Mesh RodGuides() => CarbineShapes.Join(
        from side in Fronts()
        from hand in new[] { -1, 1 }
        from up in GuidesUp
        select Plate(side, -4, RodOut + 40, 0, Rectangle(hand * RodAt - 46, hand * RodAt + 46, up - 70, up + 70)));
}

using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <content>
/// What the lock is for, and where one sees from afar how it is. On either worked side a yoke is across the vessel, with two claws over the ring on its wall, on two rods that go down outside the
/// casing. The rods stand on two toes, and the lever draws those aside: a link goes from it to the left one, in sight as soon as the front is cut open, and another from the lock's box to
/// the right one. All of this has one colour, so that one can follow it from the lever to the yoke.
/// </content>
/// <remarks>
/// When the lock is opened the toes go from under the rods, which slide down until they stand on the frame's beam. The claws have been turned aside along the yoke, and all of it is then outside the way
/// that the vessel is lifted. When it is broken the lever is torn from its link, the right toe is gone, and the yoke hangs askew from its left rod with the other bent under its end: that one still
/// bars the vessel's way, and has to be forced aside.
/// </remarks>
public static partial class SiloForm
{
    // The rods, to the left and the right of the side's middle, and how far out from the casing they and the yoke are: clear of all of the vessel when it goes up.
    private const double RodAt = 725;
    private const double RodOut = 120;

    // The yoke's middle while the lock is shut: its claws are on the ring. The rods are so long down from there.
    private const double YokeUp = 4392;
    private const double YokeHalf = 800;
    private const double YokeHigh = 170;

    // The toes' upper side, and how far from the middle they reach.
    private const double ToeUp = 1700;
    private const double ToeEnd = 767;
    private const double ToeLong = 84;
    private const double ToeOut = 80;

    // How far down it has gone when the rods stand on the beam.
    private const double YokeFalls = ToeUp - BaseHigh;

    // How steeply a broken one hangs, in degrees.
    private const double YokeSlants = -26.7;

    // The top of the ring that the claws hold, and how far out from the vessel's middle a claw comes: a hair from the wall.
    private const double RingTop = 4311;
    private const double RingRadius = DrumRadius + 40;
    private const double ClawEnd = DrumRadius - 7;

    // Where on the lever its link is, from the hub.
    private const double PinAt = 170;

    // So near the middle that they hold the ring also when the vessel has been turned out on its rails.
    private static readonly double[] ClawsAt = [-140, 140];
    private static readonly double[] Hands = [-1, 1];
    private const double GuideUp = 2780;

    /// <summary>The way that the lever points from its hub, as seen from outside: into its keeper, or drawn out and up, a little past upright.</summary>
    private static Side Lever(Side side, SiloLock how) => how == SiloLock.Open
        ? new Side(side.At(HubAt, LockUp, BarDrawn), side.Turned(94).Right, side.Turned(94).Up)
        : new Side(side.At(HubAt, LockUp, BarOut), side.Right * -1, side.Up * -1);

    /// <summary>The end of the lever's link that is on the lever, behind it.</summary>
    private static Vec Pin(Side side, SiloLock how) => Lever(side, how).At(PinAt, 0, -BarThick / 2 - 6.5);

    /// <summary>How far the lever has drawn the toes aside: the link is as long as it was.</summary>
    private static double ToesDrawn()
    {
        var side = Fronts()[0];
        const double end = ToeEnd - ToeLong + 15;
        var length = (Pin(side, SiloLock.Shut) - side.At(-end, ToeUp - 31, ToeOut)).Length();
        var pin = Pin(side, SiloLock.Open) - side.Origin;
        var (up, @out) = (pin.Dot(side.Up) - (ToeUp - 31), pin.Dot(side.Out) - ToeOut);
        return end + pin.Dot(side.Right) - Math.Sqrt(length * length - up * up - @out * @out);
    }

    /// <summary>The yokes with their claws and rods, and what moves them.</summary>
    private static IEnumerable<ThingPart> Yokes(SiloLock how)
    {
        var (yokes, claws, rods, toes, links, torn) = (new List<Mesh>(), new List<Mesh>(), new List<Mesh>(), new List<Mesh>(), new List<Mesh>(), new List<Mesh>());
        var broken = how == SiloLock.Broken;
        var (falls, drawn) = how == SiloLock.Open ? (YokeFalls, ToesDrawn()) : (0, 0);
        foreach (var side in Fronts())
        {
            // The yoke's own side: its point is where the left rod holds it.
            var yoke = side.Moved(-RodAt, YokeUp - falls, RodOut).Turned(broken ? YokeSlants : 0);
            yokes.Add(Yoke(yoke));
            claws.AddRange(ClawsAt.Select(at => Claw(yoke.Moved(RodAt + at, YokeHigh / 2 + 32, 64), at < 0 ? -1 : 1, how switch { SiloLock.Shut => 0, SiloLock.Open => 90, _ => at < 0 ? 62 : 90 })));
            foreach (var hand in Hands)
            {
                if (broken && hand > 0)
                {
                    rods.Add(BentRod(side, yoke.At(2 * RodAt, 40)));
                    continue;
                }

                rods.Add(Bar(side.At(hand * RodAt, YokeUp - falls + 40, RodOut), side.At(hand * RodAt, ToeUp - falls - 0.5, RodOut), side.Out, 60, 44));
                var end = ToeEnd - drawn;
                toes.Add(Plate(side, 46, RodOut + 30, 0, Rectangle(Math.Min(hand * end, hand * (end - ToeLong)), Math.Max(hand * end, hand * (end - ToeLong)), ToeUp - 62, ToeUp)));
            }

            // From the lever to the left toe, and from the box to the right one.
            var inner = ToeEnd - ToeLong + 15 - drawn;
            if (!broken)
            {
                links.Add(Bar(Pin(side, how), side.At(-inner, ToeUp - 31, ToeOut), side.Out, 46, 14));
                links.Add(Bar(side.At(410 - drawn, 1432, 60), side.At(inner, ToeUp - 31, ToeOut), side.Out, 46, 14));
                continue;
            }

            // The lever took its end of the link with it: that was bent out and down before it tore. Of the other there is a stump in the box.
            links.Add(Strap(side, 23, (-inner, ToeUp - 31, ToeOut), (-446, 1588, 70), (-296, 1500, 96), (-222, 1330, 104)));
            links.Add(Strap(side, 23, (410, 1430, 60), (438, 1486, 74), (446, 1540, 92)));
            torn.Add(Strap(side, 21, (-228, 1344, 103), (-207, 1298, 118)));
        }

        yield return new("yokes", CarbineShapes.Join(yokes), ThingTreatment.PaintedLinkage);
        yield return new("yoke claws", CarbineShapes.Join(claws), ThingTreatment.PaintedLinkage);
        yield return new("yoke rods", CarbineShapes.Join(rods), ThingTreatment.PaintedLinkage);
        yield return new("yoke toes", CarbineShapes.Join(toes), ThingTreatment.PaintedLinkage);
        yield return new("yoke links", CarbineShapes.Join(links), ThingTreatment.PaintedLinkage);
        if (broken)
        {
            yield return new("torn links", CarbineShapes.Join(torn), ThingTreatment.TornSteel);
        }
    }

    /// <summary>The yoke itself, on a side whose point is where the left rod holds it: deeper in the middle, where it bends under what it holds.</summary>
    private static Mesh Yoke(Side yoke)
    {
        const double high = YokeHigh / 2;
        const double past = YokeHalf - RodAt;
        const double end = 2 * RodAt + past;
        return Plate(yoke, -24, 34, 0, (end, high - 40), (end - 60, high), (60 - past, high), (-past, high - 40), (-past, 60 - high), (300 - past, -high), (end - 300, -high), (end, 60 - high));
    }

    /// <summary>A claw, from the pin on the yoke's face that it turns about: over the yoke and in to the ring, or turned aside by so many degrees along the yoke.</summary>
    private static Mesh Claw(Side pin, int hand, double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var (along, across) = (pin.Out * -cos + pin.Right * (hand * sin), pin.Right * cos + pin.Out * (hand * sin));
        const double reach = Flat + RodOut + 64 - ClawEnd;
        const double foot = RingTop + 1 - (YokeUp + YokeHigh / 2 + 32);
        // A lug on the yoke's face, an arm over its top, and a beak down on the ring.
        (double U, double V)[] outline = [(-34, -92), (31, -92), (31, -28), (reach - 63, -28), (reach - 51, foot), (reach, foot), (reach - 9, 30), (-34, 30)];
        Vec P(int i, double aside) => pin.Origin + along * outline[i].U + pin.Up * outline[i].V + across * aside;
        return Slab(outline, i => P(i, 30.5), i => P(i, -30.5));
    }

    /// <summary>The rod that came down with the yoke's end on it, and gave way under its guide.</summary>
    private static Mesh BentRod(Side side, Vec top)
    {
        var at = top - side.Origin;
        (double U, double V, double Out, double Half)[] way =
        [
            (at.Dot(side.Right), at.Dot(side.Up), RodOut, 30), (RodAt - 4, GuideUp + 90, RodOut, 30), (RodAt, GuideUp - 60, RodOut, 30),
            (RodAt + 30, 1850, RodOut + 76, 32), (RodAt + 34, 1480, RodOut + 88, 33), (RodAt - 8, BaseHigh - 0.5, RodOut + 4, 30),
        ];
        return Tube([.. way.Select(p => Square.Select(c => side.At(p.U + c.X * p.Half, p.V, p.Out + c.Y * 22)).ToArray())]);
    }

    private static readonly (int X, int Y)[] Square = [(1, 1), (-1, 1), (-1, -1), (1, -1)];

    /// <summary>A flat strap bent along a way that is given to the right, up and out.</summary>
    private static Mesh Strap(Side side, double half, params (double U, double V, double Out)[] way)
    {
        Vec P(int i) => side.At(way[i].U, way[i].V, way[i].Out);
        return Tube([.. Enumerable.Range(0, way.Length).Select(i =>
        {
            var along = (P(Math.Min(i + 1, way.Length - 1)) - P(Math.Max(i - 1, 0))).Unit();
            var across = side.Out.Cross(along).Unit();
            var thick = along.Cross(across);
            return Square.Select(c => P(i) + across * (c.X * half) + thick * (c.Y * 7)).ToArray();
        })]);
    }

    /// <summary>What the rods slide in, on the casing's upper tier; and what the toes slide on, which ends before it comes under the rods.</summary>
    private static Mesh RodGuides() => CarbineShapes.Join(
        from side in Fronts()
        from hand in Hands
        from plate in new[]
        {
            Plate(side, -4, RodOut + 40, 0, Rectangle(hand * RodAt - 46, hand * RodAt + 46, GuideUp - 70, GuideUp + 70)),
            Plate(side, -4, RodOut + 26, 0, Rectangle(hand > 0 ? 548 : -690, hand > 0 ? 690 : -548, ToeUp - 96, ToeUp - 62.5)),
        }
        select plate);
}

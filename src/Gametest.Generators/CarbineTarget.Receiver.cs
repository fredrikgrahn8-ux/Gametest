using Gametest.Generators.OwnToTheCarbine;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <content>The receiver, two halves with a seam, the ejection port and the magazine well; and what moves in it.</content>
public static partial class CarbineTarget
{
    // Half the receiver's width at its widest, and the depth of its wall in the ejection port.
    private const double ReceiverHalf = CarbineLayout.ReceiverHalf;
    private const double PortWall = 2;

    private static IEnumerable<TargetPart> Receiver(CarbineLayout m, CarbineFeed feed)
    {
        var (r, top, seam) = (m.Receiver, m.Top, m.Seam);

        // The upper half is three tiers with one side: in the middle one the right side steps in at the ejection port.
        // All ends are inside the bands.
        const double inside = (ReceiverHalf - PortWall) / 2;
        Section Tier(double x, double low, double high, double less = 0) => new(
            x, low, high, half: ReceiverHalf - less, radiusTop: Math.Min(6, 0.7 * (high - low)), radiusBottom: 0, z: -less);
        var tiers = new[]
        {
            Along(0, 0, Tier(1, seam + 0.8, m.PortBottom), Tier(r - 1, seam + 0.8, m.PortBottom)),
            Along(0, 0, [
                Tier(0, m.PortBottom, m.PortTop),
                .. feed.HasPort
                    ? [
                        Tier(m.PortBack, m.PortBottom, m.PortTop),
                        Tier(m.PortBack + 0.5, m.PortBottom, m.PortTop, inside), Tier(m.PortFront - 0.5, m.PortBottom, m.PortTop, inside),
                        Tier(m.PortFront, m.PortBottom, m.PortTop),
                    ]
                    : Array.Empty<Section>(),
                Tier(r, m.PortBottom, m.PortTop)]),
            Along(3, 0, Tier(1, m.PortTop, m.Shoulder), Tier(r - 1, m.PortTop, m.Shoulder)),
        };
        yield return new("upper receiver", Join([.. tiers, .. feed.HasPort ? PortFrame(m) : PortCover(m)]), Treatment.Painted);

        // Seen in the gap between the halves. It is a hair longer than the lower half, so that no light comes through.
        Section Core(double x) => new(x, seam - 2.5, seam + 2.5, half: 16.5, radiusTop: 0, radiusBottom: 0);
        yield return new("seam", Along(0, 0, Core(1.6), Core(r - 2.4)), Treatment.Moulded);

        // The lower half is deepest from the grip to the magazine, and rises to the stock and to the handguard.
        var (grip, well) = (m.GripX, m.MagazineX);
        var ends = 0.13 * m.Height;
        Section Lower(double x, double raised, double radius) => new(
            x, -top + raised, seam - 0.8, HalfBottom: CarbinePlaces.LowerHalf - 1.5, HalfTop: CarbinePlaces.LowerHalf, RadiusTop: 0, radius);
        yield return new("lower receiver", Along(0, 2,
            Lower(2, ends, 3), Lower(grip - 32, ends - 1, 4), Lower(grip - 12, 0, 5.5), Lower(well + 30, 0, 5.5),
            Lower(r - 2.8, ends, 3)), Treatment.Painted);

        if (feed.Well == FeedWell.Frames)
        {
            const double wellHalf = CarbinePlaces.LowerHalf + 0.9;
            yield return new("magazine well", Upright(2,
                new(-top + 8, well, CarbinePlaces.WellHalfLength, wellHalf, 6), new(-top - 22, well + 0.9, CarbinePlaces.WellHalfLength, wellHalf, 6),
                new(-top - 25, well + 1, CarbinePlaces.WellHalfLength - 2.5, wellHalf - 2.5, 4)), Treatment.Painted);
        }
        else if (feed.Well == FeedWell.Covered)
        {
            yield return WellCover(m);
        }

        // Two pins hold the halves together, each right through the receiver.
        var depth = top + seam - 0.8 - ends;
        var pin = Math.Min(3.8, 0.36 * depth);
        Mesh Pin(double x) => Round(
            Axis.Z, (x, seam - 0.8 - depth / 2, 0), 10, (-CarbinePlaces.LowerHalf - 0.9, pin), (CarbinePlaces.LowerHalf + 0.9, pin));
        yield return new("pins", Join([Pin(13), Pin(r - 13)]), Treatment.PlatedSteel);
    }

    /// <summary>
    /// A raised frame round the ejection port, whose rear side is a wedge that turns the empty cases away from the
    /// shooter's face; and on the left a plate over the hole that the bolt goes in by.
    /// </summary>
    private static IEnumerable<Mesh> PortFrame(CarbineLayout m)
    {
        const double proud = ReceiverHalf + 2;
        const double wide = 5.5;
        const double bevel = 1.6;
        var (back, front, low, high) = (m.PortBack, m.PortFront, m.PortBottom, m.PortTop);
        Mesh Side(double from, double to, double bottom, double height, double outer, double outerTo) => Bar(
            (from, [(ReceiverHalf - 1, bottom), (outer, bottom + bevel), (outer, height - bevel), (ReceiverHalf - 1, height)]),
            (to, [(ReceiverHalf - 1, bottom), (outerTo, bottom + bevel), (outerTo, height - bevel), (ReceiverHalf - 1, height)]));
        yield return Side(back - wide, front + wide, high - 0.5, high + wide - 0.5, proud, proud);
        yield return Side(back - wide, front + wide, low - wide + 0.5, low + 0.5, proud, proud);
        yield return Side(front - 0.5, front + wide - 0.5, low, high, proud - HairsBreadth, proud - HairsBreadth);
        yield return Side(back - 18, back + 0.5, low, high, ReceiverHalf + HairsBreadth, proud + 2.5);
        yield return SidePlate(m, -1);
    }

    /// <summary>A flat plate over where the port else is, on both sides: nothing is thrown out, and no bolt is put in.</summary>
    private static IEnumerable<Mesh> PortCover(CarbineLayout m) => [SidePlate(m, 1), SidePlate(m, -1)];

    private static Mesh SidePlate(CarbineLayout m, int side)
    {
        const double proud = ReceiverHalf + 2;
        (double, double)[] plate = [(side * 20, m.PortBottom - 4), (side * proud, m.PortBottom - 1), (side * proud, m.PortTop + 1), (side * 20, m.PortTop + 4)];
        return Bar((m.PortBack - 2, plate), (m.PortFront + 2, plate));
    }

    private static IEnumerable<TargetPart> Mechanism(CarbineLayout m, CarbineFeed feed)
    {
        var (top, seam) = (m.Top, m.Seam);
        foreach (var part in feed.HasPort ? Bolt(m) : [])
        {
            yield return part;
        }

        // The fire selector goes through, with a lever on either side, over the thumb's side of the grip.
        var (x, y) = (m.GripX + 6, (seam - 0.8 - top) / 2);
        Mesh Lever(int side) => Bar(
            (x - 24, [(side * 17, y - 1.8), (side * 17, y + 1.8), (side * 21.6, y + 1.8), (side * 21.6, y - 1.8)]),
            (x + 3, [(side * 17, y - 4), (side * 17, y + 4), (side * 20.4, y + 4), (side * 20.4, y - 4)]));
        yield return new("fire selector", Join([
            Round(Axis.Z, (x, y, 0), 12, (-21, 5.6), (21, 5.6)), Lever(-1), Lever(1),
        ]), Treatment.TreatedSteel);

        if (feed.Well != FeedWell.Frames)
        {
            yield break;
        }

        // The magazine catch goes through behind the well, and is pressed from either side.
        var back = m.MagazineX - CarbinePlaces.WellHalfLength;
        (double, double)[] button = [(20.4, -top + 5), (20.4, -top + 12), (-20.4, -top + 12), (-20.4, -top + 5)];
        yield return new("magazine catch", Bar((back - 15, button), (back - 4, button)), Treatment.TreatedSteel);
    }

    private static IEnumerable<TargetPart> Bolt(CarbineLayout m)
    {
        // The bolt fills the port, some way in from the frame.
        var bolt = 0.13 * m.Height;
        var middle = (m.PortBottom + m.PortTop) / 2;
        yield return new("bolt", Round(
            Axis.X, (0, middle, 14.5 - bolt), 12, (m.PortBack - 4, bolt), (m.PortFront + 4, bolt)), Treatment.PolishedSteel);

        // The handle sits on the bolt and runs in the port.
        yield return new("charging handle", Round(
            Axis.Z, (m.PortFront - 13, middle, 0), 12, (8, 4.6), (25, 4.6), (26, 7), (36, 7.6), (38, 5.8)), Treatment.TurnedSteel);
    }
}

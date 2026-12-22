namespace Gametest.Generators;

/// <content>The spine; the receiver under it, two halves with a seam, the ejection port, the magazine well and the rail; and what moves in it.</content>
public static partial class CarbineTarget
{
    // Half the receiver's width at its widest, the upper half's sides; and the depth of its wall in the ejection port.
    private const double ReceiverHalf = 21;
    private const double PortWall = 2;

    private static IEnumerable<TargetPart> Receiver(Layout m)
    {
        var (r, top, seam) = (m.Receiver, m.Top, m.Seam);

        // The spine is one piece from the butt to the front of the handguard, and everything hangs from it. On the
        // receiver it is raised over the shoulders; over the barrel it is the handguard's upper side. What it does
        // inside the receiver is not seen, and so it goes straight there from the one depth to the other.
        Section Spine(double x, double bottom, double height) => new(
            x, bottom, height, HalfBottom: 15.5, HalfTop: 13, RadiusTop: 5, RadiusBottom: 0);
        yield return new("spine", Along(3, 0,
            Spine(m.Butt - 1.5, top - 25, top), Spine(-8, top - 25, top), Spine(r, m.Slot, top), Spine(m.GuardFront - 5, m.Slot, m.SpineFront)),
            TargetSurface.Painted);

        // The upper half is three tiers with one side: in the middle one the right side steps in at the ejection port.
        // All ends are inside the bands.
        const double inside = (ReceiverHalf - PortWall) / 2;
        Section Tier(double x, double low, double high, double less = 0) => new(
            x, low, high, half: ReceiverHalf - less, radiusTop: Math.Min(6, 0.7 * (high - low)), radiusBottom: 0, z: -less);
        var tiers = new[]
        {
            Along(0, 0, Tier(1, seam + 0.8, m.PortBottom), Tier(r - 1, seam + 0.8, m.PortBottom)),
            Along(0, 0,
                Tier(0, m.PortBottom, m.PortTop), Tier(m.PortBack, m.PortBottom, m.PortTop),
                Tier(m.PortBack + 0.5, m.PortBottom, m.PortTop, inside), Tier(m.PortFront - 0.5, m.PortBottom, m.PortTop, inside),
                Tier(m.PortFront, m.PortBottom, m.PortTop), Tier(r, m.PortBottom, m.PortTop)),
            Along(3, 0, Tier(1, m.PortTop, m.Shoulder), Tier(r - 1, m.PortTop, m.Shoulder)),
        };
        yield return new("upper receiver", Join([.. tiers, .. PortFrame(m)]), TargetSurface.Painted);

        // Seen in the gap between the halves. It is a hair longer than the lower half, so that no light comes through.
        Section Core(double x) => new(x, seam - 2.5, seam + 2.5, half: 16.5, radiusTop: 0, radiusBottom: 0);
        yield return new("seam", Along(0, 0, Core(1.6), Core(r - 2.4)), TargetSurface.Polymer);

        // The lower half is deepest from the grip to the magazine, and rises to the stock and to the handguard.
        var (grip, well) = (m.GripX, m.MagazineX);
        var ends = 0.13 * m.Height;
        Section Lower(double x, double raised, double radius) => new(
            x, -top + raised, seam - 0.8, HalfBottom: Layout.LowerHalf - 1.5, HalfTop: Layout.LowerHalf, RadiusTop: 0, radius);
        yield return new("lower receiver", Along(0, 2,
            Lower(2, ends, 3), Lower(grip - 32, ends - 1, 4), Lower(grip - 12, 0, 5.5), Lower(well + 30, 0, 5.5),
            Lower(r - 2.8, ends, 3)), TargetSurface.Painted);

        const double wellHalf = Layout.LowerHalf + 0.9;
        yield return new("magazine well", Upright(2,
            new(-top + 8, well, Layout.WellHalfLength, wellHalf, 6), new(-top - 22, well + 0.9, Layout.WellHalfLength, wellHalf, 6),
            new(-top - 25, well + 1, Layout.WellHalfLength - 2.5, wellHalf - 2.5, 4)), TargetSurface.Painted);

        yield return new("rail", Rail(m), TargetSurface.Steel);

        // Two pins hold the halves together, each right through the receiver.
        var depth = top + seam - 0.8 - ends;
        var pin = Math.Min(3.8, 0.36 * depth);
        Mesh Pin(double x) => Round(
            Axis.Z, (x, seam - 0.8 - depth / 2, 0), 8, (-Layout.LowerHalf - 0.9, pin), (Layout.LowerHalf + 0.9, pin));
        yield return new("pins", Join([Pin(13), Pin(r - 13)]), TargetSurface.Steel);
    }

    /// <summary>
    /// A raised frame round the ejection port, whose rear side is a wedge that turns the empty cases away from the
    /// shooter's face; and on the left a plate over the hole that the bolt goes in by.
    /// </summary>
    private static IEnumerable<Mesh> PortFrame(Layout m)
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
        (double, double)[] plate = [(-20, low - 4), (-proud, low - 1), (-proud, high + 1), (-20, high + 4)];
        yield return Bar((back - 2, plate), (front + 2, plate));
    }

    private static Mesh Rail(Layout m)
    {
        const int places = 12;
        const double length = 7;
        var (top, back, front) = (m.Top, 14.0, m.Receiver - 9);
        // The last tooth ends with the rail.
        var pitch = (front - back - length) / (places - 1);
        Section Base(double x) => new(x, top - 1.5, top + 2.6, half: 8, radiusTop: 0, radiusBottom: 0);
        (double, double)[] tooth = [(10.6, top + 1.6), (9.2, m.RailTop), (-9.2, m.RailTop), (-10.6, top + 1.6)];
        // The teeth are left out under the sight's mount, where they would not be seen.
        var teeth = Enumerable.Range(0, places)
            .Select(i => back + i * pitch)
            .Where(x => x + length < m.Receiver / 2 - MountHalfLength || x > m.Receiver / 2 + MountHalfLength)
            .Select(x => Bar((x, tooth), (x + length, tooth)));
        return Join([Along(0, 0, Base(back - 1), Base(front + 1)), .. teeth]);
    }

    private static IEnumerable<TargetPart> Mechanism(Layout m)
    {
        var (top, seam) = (m.Top, m.Seam);
        // The bolt fills the port, some way in from the frame.
        var bolt = 0.13 * m.Height;
        var middle = (m.PortBottom + m.PortTop) / 2;
        yield return new("bolt", Round(
            Axis.X, (0, middle, 14.5 - bolt), 12, (m.PortBack - 4, bolt), (m.PortFront + 4, bolt)), TargetSurface.Steel);

        // The handle sits on the bolt and runs in the port.
        yield return new("charging handle", Round(
            Axis.Z, (m.PortFront - 13, middle, 0), 8, (8, 4.6), (25, 4.6), (26, 7), (36, 7.6), (38, 5.8)), TargetSurface.Steel);

        // The fire selector goes through, with a lever on either side, over the thumb's side of the grip.
        var (x, y) = (m.GripX + 6, (seam - 0.8 - top) / 2);
        Mesh Lever(int side) => Bar(
            (x - 24, [(side * 17, y - 1.8), (side * 17, y + 1.8), (side * 21.6, y + 1.8), (side * 21.6, y - 1.8)]),
            (x + 3, [(side * 17, y - 4), (side * 17, y + 4), (side * 20.4, y + 4), (side * 20.4, y - 4)]));
        yield return new("fire selector", Join([
            Round(Axis.Z, (x, y, 0), 8, (-21, 5.6), (21, 5.6)), Lever(-1), Lever(1),
        ]), TargetSurface.Steel);

        // The magazine catch goes through behind the well, and is pressed from either side.
        var back = m.MagazineX - Layout.WellHalfLength;
        (double, double)[] button = [(20.4, -top + 5), (20.4, -top + 12), (-20.4, -top + 12), (-20.4, -top + 5)];
        yield return new("magazine catch", Bar((back - 15, button), (back - 4, button)), TargetSurface.Steel);
    }
}

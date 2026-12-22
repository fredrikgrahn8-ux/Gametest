namespace Gametest.Generators;

/// <content>The receiver: two halves with a seam, the magazine well, the ejection port and the rail; and what moves in it.</content>
public static partial class CarbineTarget
{
    // Half the receiver's width at its widest, the upper half's sides.
    private const double ReceiverHalf = 20;

    private static IEnumerable<TargetPart> Receiver(Layout m)
    {
        var (r, top, seam, shoulder) = (m.Receiver, m.Top, m.Seam, m.Shoulder);

        // The upper half is in two tiers. In the lower the right side steps in at the ejection port, under the roof.
        Section Tier(double x, double half, double z = 0) => new(
            x, Bottom: seam + 0.8, Top: shoulder, half, RadiusTop: 2.5, RadiusBottom: 1.5, z);
        var inside = (ReceiverHalf - 3) / 2;
        var tier = Along(1, 1,
            Tier(1.2, ReceiverHalf - 1.5), Tier(2.7, ReceiverHalf),
            Tier(m.PortBack, ReceiverHalf), Tier(m.PortBack + 1.5, ReceiverHalf - inside, -inside),
            Tier(m.PortFront - 1.5, ReceiverHalf - inside, -inside), Tier(m.PortFront, ReceiverHalf),
            Tier(r - 3.5, ReceiverHalf), Tier(r - 2, ReceiverHalf - 1.5));
        Section Roof(double x, double lower, double half) => new(
            x, Bottom: shoulder - 1.5, Top: top - lower, half, RadiusTop: 7, RadiusBottom: 0);
        var roof = Along(3, 0,
            Roof(0, 7, 16), Roof(2, 5, 17.6), Roof(16, 0, 17.6), Roof(r - 2, 0, 17.6), Roof(r, 2, 16));
        // Behind the port a wedge turns the empty cases away from the shooter's face.
        (double, double)[] Wedge(double z) => [(12, seam + 5), (z, seam + 5), (z, shoulder - 4), (12, shoulder - 4)];
        var deflector = Bar((m.PortBack - 20, Wedge(ReceiverHalf + 0.3)), (m.PortBack - 2, Wedge(ReceiverHalf + 4.5)));
        yield return new("upper receiver", Join([tier, roof, deflector]), TargetSurface.Painted);

        // Seen in the gap between the halves. It is a hair longer than the lower half, so that no light comes through.
        Section Core(double x) => new(x, Bottom: seam - 2.5, Top: seam + 2.5, Half: 16.5, RadiusTop: 0, RadiusBottom: 0);
        yield return new("seam", Along(0, 0,
            Core(1.6), Core(r - 2.4)), TargetSurface.Steel);

        // The lower half is deepest from the grip to the magazine, and rises to the stock and to the handguard.
        var grip = m.GripX;
        var well = m.MagazineX;
        Section Lower(double x, double raised, double radius) => new(
            x, Bottom: -top + raised, Top: seam - 0.8, Layout.LowerHalf, RadiusTop: 1.5, radius);
        var ends = 0.13 * m.Height;
        yield return new("lower receiver", Along(1, 2,
            Lower(2, ends, 3), Lower(grip - 30, 0.1 * m.Height, 4), Lower(grip - 14, 0, 5.5), Lower(well + 30, 0, 5.5),
            Lower(r - 2.8, ends, 3)), TargetSurface.Painted);

        yield return new("magazine well", Upright(2,
            new(-top + 8, well, Layout.WellHalfLength, Layout.LowerHalf + 0.9, 6),
            new(-top - 17, well + 0.5, Layout.WellHalfLength, Layout.LowerHalf + 0.9, 6), new(-top - 22, well + 1, 41, 20.8, 7),
            new(-top - 27, well + 1.4, 41, 20.8, 7)), TargetSurface.Painted);

        yield return new("rail", Rail(m), TargetSurface.Steel);

        // Two pins hold the halves together, each right through the receiver.
        var depth = top + seam - 0.8 - ends;
        var pin = Math.Min(3.4, 0.36 * depth);
        Mesh Pin(double x) => Round(
            Axis.Z, (x, seam - 0.8 - depth / 2, 0), 8, (-Layout.LowerHalf - 0.9, pin), (Layout.LowerHalf + 0.9, pin));
        yield return new("pins", Join([Pin(13), Pin(r - 13)]), TargetSurface.Steel);
    }

    private static Mesh Rail(Layout m)
    {
        const int places = 16;
        var (top, back, front) = (m.Top, 20.0, m.Receiver - 3);
        // The last tooth ends with the rail.
        var pitch = (front - back - 5.4) / (places - 1);
        Section Base(double x) => new(x, Bottom: top - 1.5, Top: top + 2.6, Half: 8, RadiusTop: 0, RadiusBottom: 0);
        var pieces = new List<Mesh>
        {
            Along(0, 0, Base(back - 1), Base(front + 1)),
        };
        // The teeth are left out under the sight's mount, where they would not be seen.
        var middle = m.Receiver / 2;
        for (var i = 0; i < places; i++)
        {
            var x = back + i * pitch;
            if (x + 5.4 < middle - MountHalfLength || x > middle + MountHalfLength)
            {
                (double, double)[] tooth = [(10.6, top + 1.6), (9.2, m.RailTop), (-9.2, m.RailTop), (-10.6, top + 1.6)];
                pieces.Add(Bar((x, tooth), (x + 5.4, tooth)));
            }
        }

        return Join(pieces);
    }

    private static IEnumerable<TargetPart> Mechanism(Layout m)
    {
        var (top, seam) = (m.Top, m.Seam);
        var bolt = 0.15 * m.Height;
        yield return new("bolt", Round(Axis.X, (0, 0, 2), 8, (m.PortBack - 4, bolt), (m.PortFront + 4, bolt)), TargetSurface.Steel);

        // The handle sits on the bolt and runs in the port.
        yield return new("charging handle", Round(
            Axis.Z, (m.PortFront - 13, 0, 0), 8,
            (6, 4.2), (24, 4.2), (24.8, 6.6), (37, 7.2), (38.6, 5.8)), TargetSurface.Steel);

        // The fire selector's lever on the right, over the thumb's side of the grip.
        var (x, y) = (m.GripX + 4, (seam - 0.8 - top) / 2);
        yield return new("fire selector", Join([
            Round(Axis.Z, (x, y, 0), 8, (-19.6, 5.6), (19.6, 5.6)),
            Bar(
                (x - 20, [(19, y - 2), (21.4, y - 1.6), (21.4, y + 1.6), (19, y + 2)]),
                (x + 4, [(19, y - 3.6), (21.4, y - 3), (21.4, y + 3), (19, y + 3.6)])),
        ]), TargetSurface.Steel);
    }
}

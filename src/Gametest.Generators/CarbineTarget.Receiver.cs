namespace Gametest.Generators;

/// <content>The receiver: two halves, the channel between them with the ejection port, the magazine well and the rail; and what moves in it.</content>
public static partial class CarbineTarget
{
    // Half the receiver's width at its widest, beside the channel; and half the channel's floor, which lies deeper.
    private const double ReceiverHalf = 20;
    private const double ChannelHalf = 16.5;

    private static IEnumerable<TargetPart> Receiver(Layout m)
    {
        var (r, top) = (m.Receiver, m.Top);

        // The upper half has leaning sides. Its ends are inside the stock's band and the handguard's.
        Section Roof(double x) => new(
            x, m.ChannelTop, top, HalfBottom: ReceiverHalf, HalfTop: ReceiverHalf - 3.5, RadiusTop: 8, RadiusBottom: 0);
        yield return new("upper receiver", Along(3, 0, Roof(0), Roof(r)), TargetSurface.Painted);

        // The channel's floor steps in on the right at the ejection port. A wedge behind the port turns the empty cases
        // away from the shooter's face.
        const double port = 3;
        const double inside = (ChannelHalf - port) / 2;
        Section Floor(double x, double half, double z = 0) => new(
            x, m.ChannelBottom - 2, m.ChannelTop + 2, half, radiusTop: 0, radiusBottom: 0, z);
        (double, double)[] Wedge(double z) =>
            [(12, m.ChannelBottom + 1), (z, m.ChannelBottom + 1), (z, m.ChannelTop - 1), (12, m.ChannelTop - 1)];
        yield return new("channel", Join([
            Along(0, 0,
                Floor(1.5, ChannelHalf), Floor(m.PortBack, ChannelHalf), Floor(m.PortBack + 1.5, ChannelHalf - inside, -inside),
                Floor(m.PortFront - 1.5, ChannelHalf - inside, -inside), Floor(m.PortFront, ChannelHalf), Floor(r - 1.5, ChannelHalf)),
            Bar((m.PortBack - 22, Wedge(ChannelHalf + 0.3)), (m.PortBack - 2, Wedge(ReceiverHalf + 2.5))),
        ]), TargetSurface.Polymer);

        // The lower half is deepest from the grip to the magazine, and rises to the stock and to the handguard.
        var (grip, well) = (m.GripX, m.MagazineX);
        var ends = 0.13 * m.Height;
        Section Lower(double x, double raised, double radius) => new(
            x, -top + raised, m.ChannelBottom, HalfBottom: Layout.LowerHalf - 2, HalfTop: Layout.LowerHalf, RadiusTop: 1.5, radius);
        yield return new("lower receiver", Along(1, 2,
            Lower(2, ends, 3), Lower(grip - 32, ends - 1, 4), Lower(grip - 12, 0, 5.5), Lower(well + 30, 0, 5.5),
            Lower(r - 2.8, ends, 3)), TargetSurface.Polymer);

        const double wellHalf = Layout.LowerHalf + 0.9;
        yield return new("magazine well", Upright(2,
            new(-top + 8, well, Layout.WellHalfLength, wellHalf, 6), new(-top - 17, well + 0.7, Layout.WellHalfLength, wellHalf, 6),
            new(-top - 25, well + 1, Layout.WellHalfLength + 1.8, wellHalf + 1.8, 7)), TargetSurface.Polymer);

        yield return new("rail", Rail(m), TargetSurface.Steel);

        // Two pins hold the halves together, each right through the receiver.
        var depth = top + m.ChannelBottom - ends;
        var pin = Math.Min(3.8, 0.36 * depth);
        Mesh Pin(double x) => Round(
            Axis.Z, (x, m.ChannelBottom - depth / 2, 0), 8, (-Layout.LowerHalf - 0.9, pin), (Layout.LowerHalf + 0.9, pin));
        yield return new("pins", Join([Pin(13), Pin(r - 13)]), TargetSurface.Steel);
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
        var (r, top) = (m.Receiver, m.Top);
        var (low, high) = (m.ChannelBottom, m.ChannelTop);
        var bolt = 0.13 * m.Height;
        yield return new("bolt", Round(
            Axis.X, (0, (low + high) / 2, 2), 8, (m.PortBack - 4, bolt), (m.PortFront + 4, bolt)), TargetSurface.Steel);

        // The handle runs in the channel on the left, where the hand that lets go of the handguard finds it.
        (double, double)[] slide = [(-15, low + 1.2), (-15, high - 1.2), (-18.6, high - 1.8), (-18.6, low + 1.8)];
        yield return new("charging handle", Join([
            Bar((r - 66, slide), (r - 16, slide)),
            Round(Axis.Z, (r - 27, (low + high) / 2, 0), 8, (-17, 4.4), (-25, 4.4), (-26, 6.8), (-36, 7.4), (-38, 5.6)),
        ]), TargetSurface.Steel);

        // The fire selector's lever is on the left, where the thumb is; its axle comes out on the right.
        var (x, y) = (m.GripX + 6, (low - top) / 2);
        yield return new("fire selector", Join([
            Round(Axis.Z, (x, y, 0), 8, (-21, 5.6), (19.4, 5.6)),
            Bar(
                (x - 24, [(-17, y - 1.8), (-17, y + 1.8), (-21.6, y + 1.8), (-21.6, y - 1.8)]),
                (x + 3, [(-17, y - 4), (-17, y + 4), (-20.4, y + 4), (-20.4, y - 4)])),
        ]), TargetSurface.Steel);

        // The magazine catch goes through behind the well, and is pressed from either side.
        var back = m.MagazineX - Layout.WellHalfLength;
        (double, double)[] button = [(19.9, -top + 6), (19.9, -top + 13), (-19.9, -top + 13), (-19.9, -top + 6)];
        yield return new("magazine catch", Bar((back - 15, button), (back - 4, button)), TargetSurface.Steel);
    }
}

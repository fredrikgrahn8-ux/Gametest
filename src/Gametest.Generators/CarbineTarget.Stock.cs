namespace Gametest.Generators;

/// <content>The stock: a beam, and an arm and a boot under it, held by a band in front and a cap behind.</content>
public static partial class CarbineTarget
{
    private static IEnumerable<TargetPart> Stock(Layout m)
    {
        var (top, height) = (m.Top, m.Height);
        const double front = -20;
        var butt = -m.Stock + 13;
        var toe = -top - 38;
        Section Clamp(double x, double less) => new(
            x, -0.37 * height - BandProud + less, top + BandProud - 1 - less, half: ReceiverHalf + BandProud - less,
            radiusTop: 9, radiusBottom: 8);
        yield return new("stock band", Along(2, 2,
            Clamp(front, 2), Clamp(front + 2, 0), Clamp(0.5, 0), Clamp(2.5, 2)), TargetSurface.Polymer);

        // The beam carries on the receiver's roof, and is what the cheek rests on.
        Section Beam(double x) => new(
            x, 0.13 * height, top - 1, HalfBottom: 17.5, HalfTop: 15, RadiusTop: 8, RadiusBottom: 0);
        yield return new("stock beam", Along(3, 0, Beam(butt + 3), Beam(front + 5)), TargetSurface.Painted);

        // Behind the grip, where the hand needs room, an arm bars the channel off below and leaves it open: a sling
        // goes through. Farther back a boot fills it, and falls away to the toe. A cap before the pad ties it all together.
        var under = -0.36 * height;
        var heel = butt + 0.36 * (front - butt);
        Section Arm(double x) => new(x, under, -0.11 * height, half: 14.5, radiusTop: 3, radiusBottom: 4);
        Section Boot(double x, double low) => new(
            x, low, 0.13 * height + 2, HalfBottom: 15.5, HalfTop: 17, RadiusTop: 1, RadiusBottom: 7);
        Section Cap(double x, double less) => new(
            x, toe - 1 + less, top + 0.8 - less, half: 19.5 - less, radiusTop: 8, radiusBottom: 8);
        yield return new("stock body", Join([
            Along(1, 1, Arm(heel + 46), Arm(front + 5)),
            Along(1, 2,
                Boot(butt + 2, toe), Boot(heel, toe), Boot(heel + 46, under - 1), Boot(heel + 54, under - 1)),
            Along(2, 2, Cap(butt - 1, 0), Cap(butt + 12, 0), Cap(butt + 14, 2)),
        ]), TargetSurface.Polymer);

        Section Pad(double x, double less) => new(
            x, toe - 3 + less, top + 1.5 - less, half: 21 - less, radiusTop: 8, radiusBottom: 8);
        yield return new("butt pad", Along(3, 3,
            Pad(-m.Stock, 3.5), Pad(-m.Stock + 4, 0), Pad(butt, 0)), TargetSurface.Rubber);
    }
}

using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A long, slim, closed tube close under the handguard, in which the cartridges lie nose to tail in a screw. What leads them is a groove that is pressed into it from outside; a slit on each side shows one or two of
/// them. Behind it goes into a saddle that grows out of the receiver's underside where the well else is; in front is the cap that winds the spring, hollowed for thumb and finger.
/// </summary>
internal static class CarbineScrew
{
    private const double Radius = 18;
    private const double Groove = 1.8;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-screw", "screw magazine", Build, Wears, new CarbineFeed(FeedWay.Forward)
    {
        Well = FeedWell.Feeds,
        Moves = ["screw tube", "screw windows", "screw cartridges", "screw bullets", "screw cap"],
        Removal = m => new(At(Front(m) - 40, Middle(m) - 10, 0) * 1000, [new(62, 0, 0), new(62, -40, 0)]),
    });

    /// <summary>The tube's middle: as high as it goes free of every handguard's underside.</summary>
    private static double Middle(CarbineLayout m)
    {
        var band = Math.Min(m.GuardUnderside(m.GuardBack), m.GuardUnderside(m.GuardBack + 18)) - CarbineLayout.BandProud - 0.6;
        return Math.Min(Math.Min(-m.Top - 2, band), m.Measures.SupportHand.Y - 5) - Radius - 0.8;
    }

    /// <summary>As long as the measures ask, but never so far that the cap comes to the hand at the handguard.</summary>
    private static double Front(CarbineLayout m) => Math.Min(m.Places.FeedX + 165 * m.Places.Length, m.Measures.SupportHand.X - 60);

    // From the chamber's middle: where the tube comes out of the saddle, at the height of its own middle.
    private const double Out = 20;

    // How long the cap is that winds it.
    private const double Cap = 17;

    // Half as long as the slit is.
    private const double Slit = 20;

    /// <summary>The slit's middle: midway on what is seen of the tube, but never so far ahead that it goes into the ring before the cap.</summary>
    private static double Window(CarbineLayout m) => Math.Min((m.Places.FeedX + Out + Front(m) - Cap) / 2 + 6, Front(m) - Cap - 12 - Slit);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, top, y, front) = (m.Places.FeedX, -m.Top, Middle(m), Front(m));
        var (fore, side) = (new Vec(1, 0, 0), new Vec(0, 0, 1));
        // From end to end at each height. It fills what is between the receiver and the tube as far as to the handguard's band, and draws back downwards, so that the tube comes out of it aslant.
        var ahead = m.GuardBack - 1.2 - x;
        Level Saddle(double at, double back, double ahead, double half, double radius) => new(at, x + (back + ahead) / 2, (ahead - back) / 2, half, radius);
        var beside = m.Places.UnderHalf + 0.9;
        yield return new("magazine well", Upright(2,
            Saddle(top + 7, -33, ahead, beside, 5), Saddle(top - 3, -33, ahead, beside, 5), Saddle(y + 11, -33, ahead - 2, Radius + 1.8, 6), Saddle(y - 9, -31, 14, Radius + 1.8, 8),
            Saddle(y - Radius - 2.4, -27, 4, Radius - 5, 6)), Treatment.Painted);

        // The tube is as wide as its groove is deep inside a flat band that goes round it, and what is left between the band's turns is the groove.
        var (from, to) = (x - 8, front - Cap - 3);
        const double groove = 5;
        const int turns = 5;
        const int count = 12 * turns;
        var broad = ((to - from) / turns - groove) / 2;
        (float, float)[] band = [(M(-broad - 0.6), M(-Groove - 1)), (M(broad + 0.6), M(-Groove - 1)), (M(broad - 1.2), 0), (M(1.2 - broad), 0)];
        var screw = Loft.Between([.. Enumerable.Range(0, count + 1).Select(i =>
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * turns * i / count);
            return new Frame(At(from + (to - from) * i / count, y + Radius * cos, Radius * sin), Vector3.UnitX, new Vector3(0, (float)cos, (float)sin), band);
        })], CoarseCrease);
        yield return new("screw tube", Join([
            screw,
            Round(Axis.X, (0, y, 0), 14, (x - 24, Radius - Groove - 2), (x - 22, Radius - Groove), (front - Cap - 2, Radius - Groove)),
            Round(Axis.X, (0, y, 0), 18, (front - Cap - 8, Radius - 1), (front - Cap - 7, Radius + 0.4), (front - Cap - 1.4, Radius + 0.4), (front - Cap - 0.6, Radius - 0.8)),
        ]), Treatment.Painted);

        // A slit on each side with a rim round it: in it are the nose of one cartridge and the rear of the next.
        const double slit = Slit;
        const double high = 4.6;
        const double rim = Radius + 3.4;
        const double thick = 5.3;
        var at = Window(m);
        Mesh OnSide(int right, double back, double ahead, double low, double up, double inner, double outer) =>
            Block(new(back, ahead, y + low, y + up, Math.Min(right * inner, right * outer), Math.Max(right * inner, right * outer)));
        yield return new("screw windows", Join(new[] { -1, 1 }.SelectMany(right => new[]
        {
            OnSide(right, at - slit - 1, at + slit + 1, -high - 1, high + 1, Radius - 8, Radius + 0.6),
            OnSide(right, at - slit - 2, at + slit + 2, high, high + 2, Radius - 6, rim), OnSide(right, at - slit - 2, at + slit + 2, -high - 2, -high, Radius - 6, rim),
            OnSide(right, at - slit - 2.2, at - slit, -high - 1.7, high + 1.7, Radius - 6.3, rim - 0.5), OnSide(right, at + slit, at + slit + 2.2, -high - 1.7, high + 1.7, Radius - 6.3, rim - 0.5),
        })), Treatment.PhosphatedSteel);
        // As large as they are: so of the one only the shoulder and the bullet are seen, and of the next the rim.
        const double deep = Radius - 2.2;
        double[] both = [-1, 1];
        yield return new("screw cartridges", Join(both.SelectMany(right => new[]
        {
            Round(Axis.X, (at, y, right * deep), 8, (-slit - 1.5, thick), (-slit + 10, thick), (-slit + 15, 0.7 * thick)),
            Round(Axis.X, (at, y, right * deep), 8, (slit - 7.4, thick), (slit - 5.8, thick)), Round(Axis.X, (at, y, right * deep), 8, (slit - 6, 0.8 * thick), (slit + 1.5, 0.8 * thick)),
        })), Treatment.Brass);
        yield return new("screw bullets", Join(both.Select(right => Round(Axis.X, (at, y, right * (deep + 1.7)), 8, (-slit + 14, 0.58 * thick), (-slit + 31, 0.24 * thick)))), Treatment.TurnedSteel);

        // As wide as the tube, with a hollow on each side for thumb and finger.
        Section Turned(double at, double less, double flat) => new(at, y - Radius + less, y + Radius - less, HalfBottom: flat, HalfTop: flat, RadiusTop: 7, RadiusBottom: 7);
        yield return new("screw cap", Join([
            Along(2, 2, Turned(front - Cap, 0.6, 15), Turned(front - Cap + 2.5, 0.6, 15), Turned(front - Cap + 5.5, 0.6, 9.5), Turned(front - 2, 0.6, 9.5), Turned(front, 2.2, 8)),
            Round(Axis.X, (0, y, 0), 14, (front - Cap - 3, 14), (front - Cap + 1, 14)),
        ]), Treatment.PaintedDark);

        // The lever lies along the saddle's underside on its pin, and its nose goes up in front of that into the tube.
        var under = y - Radius - 2.4;
        yield return new("screw latch", Join([
            Boxed(new Vec(0, 1, 0), side, 1, new(new(x - 26, under - 4, 0), 4, 15, 1.2), new(new(x - 10, under - 1.6, 0), 5, 13, 1.2), new(new(x + 16, under - 0.6, 0), 4.5, 11, 1.2)),
            Round(Axis.Z, (x - 10, under - 0.6, 0), 8, (-8.5, 3.4), (8.5, 3.4)),
            Block(new(x + 11, x + 16.6, under - 1.4, y - Radius + 2.5, 4.4)),
        ]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (x, y, front, at) = (m.Places.FeedX, Middle(m), Front(m), Window(m));
        return
        [
            CarbineWear.Touch("screw cap", At(front - 5, y - 12), At(front - 5, y + 12), 13, 1),
            CarbineWear.Touch("screw latch", At(x - 24, y - Radius - 7, -4), At(x - 24, y - Radius - 7, 4), 11, 0.9),
            CarbineWear.Slide("screw saddle", At(x + Out, y - 6, -Radius), At(x + Out, y - 6, Radius), 14, 0.7, Vector3.UnitX),
            // It rests on whatever the weapon is laid over.
            CarbineWear.Knock("screw tube", At(x + Out + 10, y - Radius), At(front - Cap, y - Radius), 15, 1),
            CarbineWear.Knock("screw cap", At(front, y - 13), At(front, y - 13), 10, 0.9),
            CarbineWear.Rub("screw tube", At(x + Out + 6, y, -Radius), At(front - Cap, y, -Radius), 18, 0.8),
            .. CarbineWear.BothSides(CarbineWear.Knock("screw window", At(at - 14, y - 6, Radius + 2), At(at + 14, y - 6, Radius + 2), 8, 0.8)),
            CarbineWear.Dirt("screw saddle", At(x - 26, -m.Top - 4), At(x + 30, -m.Top - 4), 22, 0.6),
        ];
    }
}

using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators;

/// <content>Where the carbine is touched, rubbed and fired. The form does not depend on it.</content>
public static partial class CarbineTarget
{
    /// <summary>All the places: touched, sliding, knocked, carried, dirty and sooted, in that order.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces(CarbineRecipe r) =>
        [.. Touches(r), .. Slides(r), .. Knocks(r), .. Carried(r), .. Gathers(r), .. Gas(r)];

    /// <summary>
    /// What hands and the cheek touch: round the frozen points for both hands, on the cheek piece, and each thing that a
    /// finger works. The right hand holds the grip, so its thumb is on the left and its forefinger on the right.
    /// </summary>
    public static IReadOnlyList<WearPlace> Touches(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        var hands = CarbineMeasures.Of(r);
        var (grip, support) = (hands.GripHand, hands.SupportHand);
        var (sin, cos) = m.Lean;
        WearPlace Touch(string name, Vector3 from, Vector3 to, double radius, double strength) =>
            new(name, WearCause.Hands, from, to, M(radius), (float)strength);

        // The catch and the selector as in Mechanism; the handle's knob, and the trigger's bow.
        var catchX = m.MagazineX - Layout.WellHalfLength - 9.5;
        var (selectorX, selectorY) = (m.GripX - 8, (m.Seam - 0.8 - m.Top) / 2);
        var middle = (m.PortBottom + m.PortTop) / 2;
        var foot = MagazineMiddle(m, m.Magazine - 25);
        return
        [
            Touch("grip hand", At(grip.X + 46 * sin, grip.Y + 46 * cos), At(grip.X - 28 * sin, grip.Y - 28 * cos), 34, 1),
            // Under the handguard and along both its sides, from outside: the barrel within it is touched by nobody.
            Touch("support hand", At(support.X - 40, support.Y - 6), At(support.X + 40, support.Y - 6), 21, 1),
            Touch("support hand", At(support.X - 40, support.Y + 9, 26), At(support.X + 40, support.Y + 9, 26), 18, 1),
            Touch("support hand", At(support.X - 40, support.Y + 9, -26), At(support.X + 40, support.Y + 9, -26), 18, 1),
            Touch("cheek", At(m.Butt + 30, m.Top - 4), At(m.Butt + 0.52 * m.Stock - 30, m.Top - 4), 30, 0.9),
            Touch("trigger", At(m.TriggerX - 1, -m.Top - 8), At(m.TriggerX + 2, -m.Top - 24), 14, 1),
            Touch("fire selector", At(selectorX - 10, selectorY, -21), At(selectorX + 6, selectorY, -21), 17, 1),
            Touch("fire selector", At(selectorX - 10, selectorY, 21), At(selectorX + 6, selectorY, 21), 15, 0.4),
            Touch("charging handle", At(m.PortFront - 13, middle, 27), At(m.PortFront - 13, middle, 38), 13, 1),
            Touch("magazine catch", At(catchX, 8.5 - m.Top, 20), At(catchX, 8.5 - m.Top, 21), 15, 0.9),
            Touch("magazine catch", At(catchX, 8.5 - m.Top, -20), At(catchX, 8.5 - m.Top, -21), 14, 0.4),
            Touch("magazine hand", foot, foot, 42, 0.7),
        ];
    }

    /// <summary>
    /// Where metal slides on metal: the bolt in the port, the edges of the port that the handle and the empty cases
    /// strike, the wedge that turns the cases away, and the magazine well's mouth.
    /// </summary>
    public static IReadOnlyList<WearPlace> Slides(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        WearPlace Slide(string name, Vector3 from, Vector3 to, double radius, double strength, Vector3 along) =>
            new(name, WearCause.MovingParts, from, to, M(radius), (float)strength, along);
        const double edge = ReceiverHalf + 1;
        var (back, front) = (m.PortBack, m.PortFront);
        var middle = (m.PortBottom + m.PortTop) / 2;
        var mouth = -m.Top - 25;
        return
        [
            Slide("bolt", At(back, middle, 14), At(front, middle, 14), 0.13 * m.Height + 3, 1, Vector3.UnitX),
            Slide("port edge", At(back + 6, m.PortBottom, edge), At(front - 4, m.PortBottom, edge), 5, 0.8, Vector3.UnitX),
            Slide("port edge", At(back + 6, m.PortTop, edge), At(front - 14, m.PortTop, edge), 4.5, 0.5, Vector3.UnitX),
            Slide("case wedge", At(back - 7, middle - 2, edge + 3), At(back - 1, middle + 1, edge + 3), 9, 0.9, Vector3.UnitX),
            Slide("magazine well", At(m.MagazineX - 32, mouth), At(m.MagazineX + 34, mouth), 27, 0.8, Vector3.UnitY),
        ];
    }

    /// <summary>What meets the ground, a wall or other gear first, and whose edges are worn widest.</summary>
    public static IReadOnlyList<WearPlace> Knocks(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        WearPlace Knock(string name, Vector3 from, Vector3 to, double radius, double strength) =>
            new(name, WearCause.Edges, from, to, M(radius), (float)strength);
        var (toe, heel, foot) = (-m.Top - 43, m.Top + 2, MagazineMiddle(m, m.Magazine));
        // Round the rims of the sight's tube, which are wider in front, as in Sight.
        IEnumerable<WearPlace> Rim(string name, double x, double radius, double strength) => Enumerable.Range(0, 6).Select(i =>
        {
            var (sin, cos) = Math.SinCos(Math.PI / 3 * i);
            var point = At(x, m.SightAxis + radius * cos, radius * sin);
            return Knock(name, point, point, 16, strength);
        });
        return
        [
            Knock("butt toe", At(3 - m.Stock, toe), At(3 - m.Stock, toe), 45, 1),
            Knock("butt heel", At(3 - m.Stock, heel), At(3 - m.Stock, heel), 35, 0.8),
            Knock("magazine base", foot, foot, 50, 1),
            Knock("front block", At(m.GuardFront - 8, -m.Slot - 12), At(m.GuardFront - 8, m.SpineFront - 4), 40, 0.9),
            Knock("muzzle", At(m.Muzzle - 4, 0), At(m.Muzzle, 0), 26, 0.8),
            Knock("magazine well", At(m.MagazineX - 38, -m.Top - 24), At(m.MagazineX + 38, -m.Top - 24), 30, 0.7),
            Knock("rail", At(15, m.RailTop), At(m.Receiver - 10, m.RailTop), 14, 0.8),
            Knock("receiver ridge", At(6, m.Shoulder - 3, -18), At(m.Receiver - 4, m.Shoulder - 3, -18), 13, 0.6),
            Knock("receiver ridge", At(6, m.Shoulder - 3, 18), At(m.Receiver - 4, m.Shoulder - 3, 18), 11, 0.35),
            Knock("side plate", At(m.PortBack, (m.PortTop + m.PortBottom) / 2, -23), At(m.PortFront, (m.PortTop + m.PortBottom) / 2, -23), 15, 0.6),
            Knock("stock tube", At(m.Butt + 0.52 * m.Stock, m.Top - 12), At(-18, m.Top - 12), 30, 0.6),
            .. Rim("sight front", m.Receiver / 2 + 51, 18, 0.7),
            .. Rim("sight rear", m.Receiver / 2 - 51, 17.5, 0.5),
        ];
    }

    /// <summary>What lies against the body and its gear when the carbine is carried: the left side, from the stock to the handguard.</summary>
    public static IReadOnlyList<WearPlace> Carried(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        WearPlace Rub(string name, Vector3 from, Vector3 to, double radius, double strength) =>
            new(name, WearCause.Handling, from, to, M(radius), (float)strength);
        return
        [
            Rub("left side", At(20, 2, -26), At(m.Receiver - 20, 2, -26), 34, 1),
            Rub("left stock", At(m.Butt + 0.5 * m.Stock, m.Top - 10, -18), At(-14, m.Top - 10, -18), 26, 0.9),
            Rub("left handguard", At(m.GuardBack, m.Top - 10, -22), At(m.GuardFront, m.SpineFront - 8, -22), 24, 0.6),
            Rub("right side", At(20, m.Seam, 26), At(m.PortBack - 30, m.Seam, 26), 26, 0.5),
            Rub("butt", At(m.Butt + 4, m.Top - 10), At(m.Butt + 4, -m.Top - 30), 34, 0.6),
        ];
    }

    /// <summary>
    /// Where dirt stays that the crevices' grid is too coarse to see: round what stands out a little from a flat side,
    /// between the rail's teeth, and on what is put down on the ground.
    /// </summary>
    public static IReadOnlyList<WearPlace> Gathers(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        WearPlace Dirt(string name, Vector3 from, Vector3 to, double radius, double strength) =>
            new(name, WearCause.Dirt, from, to, M(radius), (float)strength);
        // The pins as in Receiver, the lever and the catch as in Mechanism, and the rings as in Sight.
        var pinY = (m.Seam - 0.8 - m.Top + 0.13 * m.Height) / 2;
        var leverY = (m.Seam - 0.8 - m.Top) / 2;
        var (leverX, catchX) = (m.GripX + 6, m.MagazineX - Layout.WellHalfLength - 9.5);
        var foot = MagazineMiddle(m, m.Magazine - 4);
        return
        [
            Dirt("pins", At(13, pinY, -20), At(13, pinY, 20), 9, 0.9),
            Dirt("pins", At(m.Receiver - 13, pinY, -20), At(m.Receiver - 13, pinY, 20), 9, 0.9),
            Dirt("fire selector", At(leverX - 20, leverY - 3, -19), At(leverX, leverY - 3, -19), 9, 0.8),
            Dirt("fire selector", At(leverX - 20, leverY - 3, 19), At(leverX, leverY - 3, 19), 9, 0.8),
            Dirt("magazine catch", At(catchX, 5 - m.Top, -19), At(catchX, 5 - m.Top, 19), 11, 0.8),
            Dirt("rail", At(14, m.Top + 3), At(m.Receiver - 10, m.Top + 3), 13, 0.9),
            Dirt("sight rings", At(m.Receiver / 2 - 26, m.SightAxis - 6), At(m.Receiver / 2 - 12, m.SightAxis - 6), 23, 0.7),
            Dirt("sight rings", At(m.Receiver / 2 + 12, m.SightAxis - 6), At(m.Receiver / 2 + 26, m.SightAxis - 6), 23, 0.7),
            Dirt("magazine base", foot, foot, 36, 0.8),
            Dirt("butt plate", At(-m.Stock, m.Top - 10), At(-m.Stock, -m.Top - 40), 26, 0.55),
        ];
    }

    /// <summary>
    /// The arc that the fire selector's lever draws in the paint under it: the middle it turns about, and how far from it
    /// the lever's end is, in metres.
    /// </summary>
    public static (Vector3 Middle, float Radius) SelectorArc(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        return (At(m.GripX + 6, (m.Seam - 0.8 - m.Top) / 2), M(25.5));
    }

    /// <summary>
    /// Where the powder's gas comes out: at the muzzle, a little at the gas block, and in the port, from where it is
    /// drawn rearward and upward.
    /// </summary>
    public static IReadOnlyList<WearPlace> Gas(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var m = new Layout(r);
        var middle = (m.PortBottom + m.PortTop) / 2;
        return
        [
            new("muzzle", WearCause.PowderGas, At(m.Muzzle - 24, 0), At(m.Muzzle, 0), M(78), 1),
            new("gas block", WearCause.PowderGas, At(m.GuardFront + 4, 0), At(m.GuardFront + 20, 0), M(34), 0.3f),
            new("port", WearCause.PowderGas, At(m.PortBack - 2, middle + 4, 20), At(m.PortFront - 14, middle + 3, 19), M(22), 0.72f),
            new("port", WearCause.PowderGas, At(m.PortBack - 2, middle + 6, 20), At(m.PortBack - 20, m.PortTop + 5, 20), M(24), 0.42f),
        ];
    }

    /// <summary>The middle of the magazine so far down from the receiver, as in the form.</summary>
    private static Vector3 MagazineMiddle(Layout m, double down)
    {
        var bend = MagazineBend / m.Magazine;
        var (sin, cos) = Math.SinCos(MagazineLean + bend * down);
        var (sin0, cos0) = Math.SinCos(MagazineLean);
        return At(m.MagazineX + (cos0 - cos) / bend, -m.Top - (sin - sin0) / bend);
    }

    private static Vector3 At(double x, double y, double z) => new(M(x), M(y), M(z));
}

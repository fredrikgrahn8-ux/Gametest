using System.Numerics;
using Gametest.Generators.OwnToTheCarbine;
using Gametest.Logic;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <content>Where the carbine is touched, rubbed and fired. The form does not depend on it.</content>
public static partial class CarbineTarget
{
    private static readonly float SelectorReach = M(25.5);

    /// <summary>All the places: those on what is common to all, and then those of the chosen parts slot by slot.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces(CarbineRecipe r, CarbineParts parts) => Frame.WornPlaces(WeaponSize.Of(r), parts);

    private static IEnumerable<WearPlace> OwnWearPlaces(CarbineLayout m, CarbineParts parts)
    {
        var feed = parts.Feeding;
        return
        [
            .. Touches(m), .. Knocks(m), .. Carried(m), .. Gathers(m),
            .. feed.HasPort ? [.. PortWears(m), .. Gas(m)] : Array.Empty<WearPlace>(),
            .. feed.Well == FeedWell.Frames ? WellWears(m) : [],
        ];
    }

    /// <summary>The grip round its frozen point.</summary>
    private static IEnumerable<WearPlace> GripWears(CarbineLayout m)
    {
        var grip = m.Measures.GripHand;
        var (sin, cos) = m.Lean;
        return [CarbineWear.Touch("grip hand", At(grip.X + 46 * sin, grip.Y + 46 * cos), At(grip.X - 28 * sin, grip.Y - 28 * cos), 34, 1)];
    }

    /// <summary>The magazine, where a hand takes it and where it is put down.</summary>
    private static IEnumerable<WearPlace> MagazineWears(CarbineLayout m)
    {
        var (hand, foot, plate) = (MagazineMiddle(m, m.Magazine - 25), MagazineMiddle(m, m.Magazine), MagazineMiddle(m, m.Magazine - 4));
        return
        [
            CarbineWear.Touch("magazine hand", hand, hand, 42, 0.7),
            CarbineWear.Knock("magazine base", foot, foot, 50, 1),
            CarbineWear.Dirt("magazine base", plate, plate, 36, 0.8),
        ];
    }

    /// <summary>The well's mouth, that the magazine slides through, and the catch behind it.</summary>
    private static WearPlace[] WellWears(CarbineLayout m)
    {
        var catchX = m.MagazineX - CarbinePlaces.WellHalfLength - 9.5;
        var mouth = -m.Top - 25;
        return
        [
            CarbineWear.Touch("magazine catch", At(catchX, 8.5 - m.Top, 20), At(catchX, 8.5 - m.Top, 21), 15, 0.9),
            CarbineWear.Touch("magazine catch", At(catchX, 8.5 - m.Top, -20), At(catchX, 8.5 - m.Top, -21), 14, 0.4),
            CarbineWear.Dirt("magazine catch", At(catchX, 5 - m.Top, -19), At(catchX, 5 - m.Top, 19), 11, 0.8),
            CarbineWear.Slide("magazine well", At(m.MagazineX - 32, mouth), At(m.MagazineX + 34, mouth), 27, 0.8, Vector3.UnitY),
            CarbineWear.Knock("magazine well", At(m.MagazineX - 38, -m.Top - 24), At(m.MagazineX + 38, -m.Top - 24), 30, 0.7),
        ];
    }

    /// <summary>
    /// What fingers work. The right hand holds the grip, so its thumb is on the left and its forefinger on the right.
    /// </summary>
    private static WearPlace[] Touches(CarbineLayout m)
    {
        // The selector as in Mechanism, and the trigger's bow.
        var (selectorX, selectorY) = (m.GripX - 8, (m.Seam - 0.8 - m.Top) / 2);
        return
        [
            CarbineWear.Touch("trigger", At(m.TriggerX - 1, -m.Top - 8), At(m.TriggerX + 2, -m.Top - 24), 14, 1),
            CarbineWear.Touch("fire selector", At(selectorX - 10, selectorY, -21), At(selectorX + 6, selectorY, -21), 17, 1),
            CarbineWear.Touch("fire selector", At(selectorX - 10, selectorY, 21), At(selectorX + 6, selectorY, 21), 15, 0.4),
        ];
    }

    /// <summary>
    /// What there is with a port: the handle's knob, and where metal slides on metal, the bolt in the port, the edges of the port that the handle and the empty cases
    /// strike, and the wedge that turns the cases away.
    /// </summary>
    private static WearPlace[] PortWears(CarbineLayout m)
    {
        const double edge = ReceiverHalf + 1;
        var (back, front) = (m.PortBack, m.PortFront);
        var middle = (m.PortBottom + m.PortTop) / 2;
        return
        [
            CarbineWear.Touch("charging handle", At(m.PortFront - 13, middle, 27), At(m.PortFront - 13, middle, 38), 13, 1),
            CarbineWear.Slide("bolt", At(back, middle, 14), At(front, middle, 14), 0.13 * m.Height + 3, 1, Vector3.UnitX),
            CarbineWear.Slide("port edge", At(back + 6, m.PortBottom, edge), At(front - 4, m.PortBottom, edge), 5, 0.8, Vector3.UnitX),
            CarbineWear.Slide("port edge", At(back + 6, m.PortTop, edge), At(front - 14, m.PortTop, edge), 4.5, 0.5, Vector3.UnitX),
            CarbineWear.Slide("case wedge", At(back - 7, middle - 2, edge + 3), At(back - 1, middle + 1, edge + 3), 9, 0.9, Vector3.UnitX),
        ];
    }

    /// <summary>What meets the ground, a wall or other gear first.</summary>
    private static WearPlace[] Knocks(CarbineLayout m)
    {
        var plate = (m.PortTop + m.PortBottom) / 2;
        return
        [
            CarbineWear.Knock("rail", At(15, m.RailTop), At(m.Receiver - 10, m.RailTop), 14, 0.8),
            CarbineWear.Knock("receiver ridge", At(6, m.Shoulder - 3, -18), At(m.Receiver - 4, m.Shoulder - 3, -18), 13, 0.6),
            CarbineWear.Knock("receiver ridge", At(6, m.Shoulder - 3, 18), At(m.Receiver - 4, m.Shoulder - 3, 18), 11, 0.35),
            CarbineWear.Knock("side plate", At(m.PortBack, plate, -23), At(m.PortFront, plate, -23), 15, 0.6),
        ];
    }

    /// <summary>What lies against the body and its gear when the carbine is carried: the left side most.</summary>
    private static WearPlace[] Carried(CarbineLayout m) =>
    [
        CarbineWear.Rub("left side", At(20, 2, -26), At(m.Receiver - 20, 2, -26), 34, 1),
        CarbineWear.Rub("right side", At(20, m.Seam, 26), At(m.PortBack - 30, m.Seam, 26), 26, 0.5),
    ];

    private static WearPlace[] Gathers(CarbineLayout m)
    {
        // The pins as in Receiver, and the lever as in Mechanism.
        var pinY = (m.Seam - 0.8 - m.Top + 0.13 * m.Height) / 2;
        var leverY = (m.Seam - 0.8 - m.Top) / 2;
        var leverX = m.GripX + 6;
        return
        [
            CarbineWear.Dirt("pins", At(13, pinY, -20), At(13, pinY, 20), 9, 0.9),
            CarbineWear.Dirt("pins", At(m.Receiver - 13, pinY, -20), At(m.Receiver - 13, pinY, 20), 9, 0.9),
            CarbineWear.Dirt("fire selector", At(leverX - 20, leverY - 3, -19), At(leverX, leverY - 3, -19), 9, 0.8),
            CarbineWear.Dirt("fire selector", At(leverX - 20, leverY - 3, 19), At(leverX, leverY - 3, 19), 9, 0.8),
            CarbineWear.Dirt("rail", At(14, m.Top + 3), At(m.Receiver - 10, m.Top + 3), 13, 0.9),
        ];
    }

    /// <summary>
    /// The arc that the fire selector's lever draws in the paint under it: the middle it turns about, and how far from it
    /// the lever's end is, in metres.
    /// </summary>
    public static (Vector3 Middle, float Radius) SelectorArc(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        return (SelectorMiddle(new CarbineLayout(r)), SelectorReach);
    }

    private static Vector3 SelectorMiddle(CarbineLayout m) => At(m.GripX + 6, (m.Seam - 0.8 - m.Top) / 2);

    /// <summary>The powder's gas in the port, from where it is drawn rearward and upward.</summary>
    private static WearPlace[] Gas(CarbineLayout m)
    {
        var middle = (m.PortBottom + m.PortTop) / 2;
        return
        [
            CarbineWear.Gas("port", At(m.PortBack - 2, middle + 4, 20), At(m.PortFront - 14, middle + 3, 19), 22, 0.72),
            CarbineWear.Gas("port", At(m.PortBack - 2, middle + 6, 20), At(m.PortBack - 20, m.PortTop + 5, 20), 24, 0.42),
        ];
    }

    private static Vector3 MagazineMiddle(CarbineLayout m, double down)
    {
        var (x, y, _, _) = m.MagazineMiddle(down);
        return At(x, y);
    }
}

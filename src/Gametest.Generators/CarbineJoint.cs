using Gametest.Generators.OwnToTheCarbine;

namespace Gametest.Generators;

/// <summary>A box in the carbine's coordinates, in millimetres.</summary>
public readonly record struct CarbineBox(double Back, double Front, double Low, double High, double Left, double Right)
{
    /// <summary>A box as wide to the left as to the right.</summary>
    public CarbineBox(double back, double front, double low, double high, double half)
        : this(back, front, low, high, -half, half)
    {
    }
}

/// <summary>Room that has to stay free for the carbine to be used.</summary>
/// <param name="Name">What it is for.</param>
/// <param name="Box">Where it is.</param>
/// <param name="IsLookedThrough">
/// Whether it is only looked through, along the bore: then glass may be in it, and what is inside the glass is not seen.
/// </param>
public sealed record CarbineSpace(string Name, CarbineBox Box, bool IsLookedThrough = false)
{
    /// <summary>The bodies that belong there, such as the trigger in the hand's room. All the frame's others must leave it free as every part must.</summary>
    public IReadOnlyList<string> Holds { get; init; } = [];

    /// <summary>The slot whose part belongs there, as the grip in the hand's room; null when none does.</summary>
    public CarbineSlot? For { get; init; }
}

/// <summary>A point of the frozen measures that a part must honour, in millimetres.</summary>
/// <param name="Name">What is there.</param>
/// <param name="X">How far forward.</param>
/// <param name="Y">How far over the bore.</param>
/// <param name="Within">How far from it the part may be, along the way that is told for the slot.</param>
public sealed record CarbinePoint(string Name, double X, double Y, double Within);

/// <summary>
/// How a slot's part meets the rest of the weapon, whatever its frame. A part that keeps to its joint fits every other part of the other slots:
/// the rooms of two slots do not overlap, and what is between them is the frame's, which fills the sockets. Only a feed or a grip may go into the room of
/// another slot, and says so (<see cref="CarbinePart.Shares"/>); then <see cref="CarbineFit"/> tells which of that slot's parts it does not go with, and why.
/// A slot that the frame does not have has no joint: it takes no room, and is nobody's neighbour.
/// </summary>
/// <remarks>
/// <para>In millimetres; R, H, S, B and d are the receiver's length and height, the stock's and the barrel's length and the
/// barrel's radius, e its radius at the muzzle, and M = R + B is the muzzle.</para>
/// <list type="bullet">
/// <item><b>Stock.</b> Begins inside the band on the receiver's rear, whose rear face is at x = -16; the band is
/// 46.8 wide and reaches from 0.37 H + 2.4 under the bore to 1.4 over the receiver's top. The stock's front end is inside the
/// band, at x from -14 to 0, or it leaves the spine to pass there and hangs from it. Frozen: the butt. The stock's rearmost
/// point is at x = -S, and seen from behind at the bore's height it is that near. A cheek lies on it at 0.7 S.</item>
/// <item><b>Handguard.</b> Begins inside the band on the receiver's front, whose front face is at x = R + 15; the band is about 51 wide
/// and reaches from 2.4 under the handguard's usual underside to 1.4 over the receiver's top. It covers the barrel from above and below, all the
/// way. Frozen: the support hand. From below, what the hand lies against is met within 1 of the point, and
/// nothing beside it reaches more than <see cref="BelowTheHand"/> further down. At its front end the barrel comes
/// out, and is bare for a stretch.</item>
/// <item><b>Sight.</b> Stands on the rail: its foot reaches under the teeth's tops, H / 2 + 5.5, and covers all of the
/// rail that it asks to have bare, which is 16 wide; the teeth are 21.2. Frozen: the sight line. Looking forward along it the eye
/// meets glass, whose middle is within 1 of the line, or a post at most 8 wide, whose tip is. The room goes to the axis + <see cref="OverTheSight"/>, but over the axis + <see cref="SightBody"/>
/// there is only what folds up out of the way, as a cap over a lens does: seen along the bore no more than <see cref="ThinOverTheSight"/> of it is in a line, so that it is never a wall beside what is looked at.
/// One with a line of its own (<see cref="CarbinePart.LowLine"/>) is fixed in the receiver's top instead, down to 1.5 under it, and that line is what is frozen.</item>
/// <item><b>Muzzle.</b> Goes round the barrel, of radius e, behind where the part says that it ends. Frozen: the muzzle. The part's foremost
/// point is at x = M.</item>
/// <item><b>Feed.</b> Goes in where its <see cref="FeedWay"/> says, and so has its socket there: the receiver's underside, its left side, the top over the chamber, or the front of the
/// stock. It has room under the receiver, forward under the handguard, and to both sides; and more where its way leads. It names the bodies that a hand takes out, and which way: on all of that way they meet nothing
/// but the well that they sit in, and the hand has room round them. Neither forearm is in it, nor the hand at the handguard. No point of it is frozen. The one that goes up through the grip has the grip's room alone, and
/// <see cref="UnderTheGrip"/> more under it for its foot: the hand is round it, and it is nowhere wider than the grip but at that foot.</item>
/// <item><b>Grip.</b> Begins in the receiver's underside, round its axis. Frozen: the grip hand, whose point is in the middle of the body called <c>grip</c>, fore and aft within 2, with at least 12 to each
/// side and 18 before and behind it. The rear end of the trigger's guard is inside the grip, or behind it.</item>
/// </list>
/// </remarks>
/// <param name="Slot">The slot.</param>
/// <param name="Socket">The common piece that takes hold of the part, which must run into it.</param>
/// <param name="Rooms">All of the part is in these boxes, or in those of the slots whose room it shares.</param>
/// <param name="Frozen">The frozen point that the part must honour; a feed has none.</param>
/// <param name="MostTriangles">
/// The most triangles that the part may cost: its own, and those that the common bodies grow by for it, over the standard's. A rail that the standard's sight does without is the frame's own cost and not the part's.
/// With <see cref="WeaponFrame.MostOwnTriangles"/> the limits of all the slots make up what a whole weapon may have, whatever is mixed.
/// </param>
public sealed record CarbineJoint(CarbineSlot Slot, CarbineBox Socket, IReadOnlyList<CarbineBox> Rooms, CarbinePoint? Frozen, int MostTriangles)
{
    /// <summary>The most triangles of the carbine's own bodies.</summary>
    public const int CommonTriangles = 1450;

    /// <summary>How far over its axis the body of a sight may reach: a wide lens and its tube.</summary>
    public const double SightBody = 34;

    /// <summary>How far over its axis anything of a sight may reach: a cap as wide as the widest lens, standing on its tube, has room.</summary>
    public const double OverTheSight = 80;

    /// <summary>How much of what stands over a sight's body may be behind each other along the bore: two folded caps, leaning.</summary>
    public const double ThinOverTheSight = 24;

    /// <summary>How much further down than what the hand lies against something else may reach, such as ribs between the fingers.</summary>
    public const double BelowTheHand = 3;

    /// <summary>How much further down than a grip a feed in it may reach, for a foot to take hold of.</summary>
    public const double UnderTheGrip = 15;

    /// <summary>The slot whose part a feed goes up inside, and has to come out of; null when it goes into none.</summary>
    internal static CarbineSlot? InsideOf(FeedWay? way) => way switch
    {
        FeedWay.BehindGrip => CarbineSlot.Stock,
        FeedWay.InGrip => CarbineSlot.Grip,
        _ => null,
    };

    /// <summary>The slots whose room a feed goes into on its way: a tray lies ahead of the sight and on the handguard, and what goes in behind the grip goes into the stock.</summary>
    public static IReadOnlyList<CarbineSlot> SharedBy(FeedWay way) => way switch
    {
        FeedWay.Top => [CarbineSlot.Handguard, CarbineSlot.Sight],
        FeedWay.BehindGrip => [CarbineSlot.Stock, CarbineSlot.Grip],
        FeedWay.Forward => [CarbineSlot.Handguard],
        FeedWay.InGrip => [CarbineSlot.Grip],
        _ => [],
    };

    /// <summary>The joint of a part's slot, for one layout: a feed's is as its way says, and a grip that is one with the stock has room under that too.</summary>
    public static CarbineJoint Of(CarbinePart part, CarbineLayout m)
    {
        ArgumentNullException.ThrowIfNull(part);
        var joint = Of(part.Slot, m, part.Feeding?.Way ?? FeedWay.Below);
        if (part.LowLine is not null)
        {
            return joint with { Rooms = [.. joint.Rooms.Select(room => room with { Low = joint.Socket.Low })], Frozen = joint.Frozen! with { Y = part.SightAxis(m) } };
        }

        return part.Slot == CarbineSlot.Grip && part.Shares.Contains(CarbineSlot.Stock) ? joint with { Rooms = [.. joint.Rooms, new(-m.Stock, 1 + Hair, -m.Top - 130, -m.Top - 60 - Hair, 35)] } : joint;
    }

    /// <summary>The joint of a slot, for one layout; the way is only asked of a feed.</summary>
    /// <exception cref="ArgumentException">The weapon has no such slot, or none of those that the way goes into.</exception>
    public static CarbineJoint Of(CarbineSlot slot, CarbineLayout m, FeedWay way = FeedWay.Below)
    {
        ArgumentNullException.ThrowIfNull(m);
        if (!m.Has(slot))
        {
            throw new ArgumentException($"There is no {WeaponFrame.Word(slot)} on this weapon, and so no joint and no room for one.", nameof(slot));
        }

        if (slot == CarbineSlot.Feed && SharedBy(way).Where(other => !m.Has(other)).Select(WeaponFrame.Word).FirstOrDefault() is { } into)
        {
            throw new ArgumentException($"There is no {into} on this weapon, and so no room for a feed that goes into it.", nameof(way));
        }

        var (r, top, axis, d) = (m.Receiver, m.Top, m.SightAxis, m.BarrelRadius);
        var end = m.MuzzleRadius;
        var (butt, hand, sight) = (m.Measures.Butt, m.Measures.SupportHand, m.Measures.SightLine);
        const double band = CarbineLayout.ReceiverHalf + CarbineLayout.BandProud;
        return slot switch
        {
            CarbineSlot.Stock => new(
                slot,
                new(-16, 2.5, -0.37 * m.Height - CarbineLayout.BandProud, top + 1.4, band),
                // Close behind the band it goes no lower than that, for there is the hand.
                [new(-m.Stock, StockLow, -top - 60, top + 15, 30), new(StockLow, 1, -top - 30, top + 15, 30)],
                new("butt", butt.X, butt.Y, 0.01),
                650),
            CarbineSlot.Handguard => new(
                slot,
                new(r - 3, r + 15, Math.Min(m.GuardUnderside(r - 1), m.GuardUnderside(r + 13)) - CarbineLayout.BandProud, m.SpineTop(r - 1) + 1.4, m.GuardHalf(r - 1) + CarbineLayout.BandProud),
                [new(r - 5, m.Muzzle - 66, -d - 35, top + 12, 32)],
                new("support hand", hand.X, hand.Y, 1),
                650),
            CarbineSlot.Sight => new(
                slot,
                new(13, r - 8, top - 1.5, m.RailTop, 10.6),
                [new(14, r - 9, top, axis + OverTheSight, 34)],
                new("sight line", sight.X, sight.Y, 1),
                800),
            CarbineSlot.Muzzle => new(
                slot,
                new(m.Muzzle - 60, m.Muzzle, -end, end, end),
                [new(m.Muzzle - 60, m.Muzzle, -26, 26, 26)],
                new("muzzle", m.Muzzle, 0, 0.01),
                440),
            CarbineSlot.Feed => new(slot, FeedSocket(way, m), [.. FeedRooms(way, m)], null, 1500),
            CarbineSlot.Grip => new(
                slot,
                new(m.Places.GripX - 23, m.Places.GripX + 23, -top - 1, -top + 9, 13),
                [.. GripRooms(m)],
                new("grip hand", m.Measures.GripHand.X, m.Measures.GripHand.Y, 2),
                1000),
            _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "There is no joint for the slot."),
        };
    }

    private static CarbineBox[] GripRooms(CarbineLayout m)
    {
        var (top, foot) = (m.Top, m.Places.GripX - 115 * m.Lean.Sin - 60);
        return m.Has(CarbineSlot.Stock)
            ?
            [
                new(1 + Hair, m.Places.FeedX - FeedBehind - Hair, -top - 130, -top + 20, 50),
                // Further back it is under the stock.
                new(StockLow + Hair, 1 + Hair, -top - 130, -top - 30 - Hair, 50),
                new(foot, 1 + Hair, -top - 130, -top - 60 - Hair, 50),
            ]
            // Without a stock behind it and a magazine ahead of it all that is under the receiver is the grip's.
            : [new(foot, m.Receiver, -top - 130, -top + 20, 50)];
    }

    // How far behind the chamber's middle a feed may begin; from there back it is the grip's.
    private const double FeedBehind = 50;

    private const double Hair = 0.01;

    // Ahead of this a stock is no lower than its band.
    private const double StockLow = -20;

    private static CarbineBox FeedSocket(FeedWay way, CarbineLayout m)
    {
        var (x, side, top) = (m.Places.FeedX, m.Places.SideHalf, m.Top);
        return way switch
        {
            FeedWay.Left => new(x - 30, x + 30, -14, 14, -side - 2, -side + 6),
            FeedWay.Top => new(x, m.Receiver + 30, top - 6, top + 2, 10),
            FeedWay.BehindGrip => new(-70, -8, -0.3 * m.Height, 0.3 * m.Height, 12),
            FeedWay.InGrip => Of(CarbineSlot.Grip, m).Socket,
            _ => new(x - 36, x + 36, -top - 2, -top + 9, 14),
        };
    }

    private static IEnumerable<CarbineBox> FeedRooms(FeedWay way, CarbineLayout m)
    {
        var (x, r, top) = (m.Places.FeedX, m.Receiver, m.Top);
        const double wide = 190;
        const double deep = 300;
        if (way == FeedWay.InGrip)
        {
            foreach (var room in GripRooms(m))
            {
                yield return room with { Low = room.Low - UnderTheGrip };
            }

            yield break;
        }

        // Beside and under the receiver, behind the handguard; and further forward under that. A hair is between it and the next slot's.
        var under = -m.BarrelRadius - 35 - Hair;
        yield return new(x - FeedBehind, r - 5 - Hair, -top - deep, top - Hair, wide);
        yield return new(x - FeedBehind, x + 110, -top - deep, under, wide);
        // On the left, over the grip's, there is room for a catch further back, and as high as a magazine that is tipped up over the arm.
        yield return new(x - FeedBehind - 25, r - 5 - Hair, -top + 20 + Hair, top - Hair, -wide, -14);
        yield return new(x - FeedBehind - 25, r - 5 - Hair, top - 1, top + 90, -wide, -34 - Hair);
        switch (way)
        {
            case FeedWay.Top:
                yield return new(14, m.Muzzle - 66, top - 6, top + 60, 40);
                break;
            case FeedWay.BehindGrip:
                yield return new(-m.Stock, m.Places.GripX, -top - 200, top - Hair, 35);
                break;
            case FeedWay.Forward:
                yield return new(x, m.Measures.SupportHand.X - 45, -top - deep, under, 35);
                break;
        }
    }

    /// <summary>What every part must leave free on the carbine, whatever its slot.</summary>
    public static IReadOnlyList<CarbineSpace> KeptFree(CarbineLayout m, CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(parts);
        var (under, feed) = (-m.Top, parts.Feeding);
        CarbineSpace[] port = feed switch
        {
            { HasPort: false } => [],
            // The empty cases fly out to the right, and the charging handle runs there.
            { Cases: CaseWay.Right } => [new("the ejection port", Beside(100)) { Holds = ["charging handle", "upper receiver"] }],
            _ => [new("the charging handle and its way back", Beside(65)) { Holds = ["charging handle", "upper receiver"] }],
        };
        CarbineBox Beside(double right) => new(m.PortBack - 18, m.PortFront + 6, m.PortBottom - 6, m.Shoulder, CarbineLayout.ReceiverHalf, right);
        return
        [
            // The web of the thumb is behind the grip, close under the receiver, and the forefinger ahead of it.
            new("the trigger hand", new(m.GripX - 105 * m.Lean.Sin - 50, m.TriggerX + 30, under - 105, under - 1, 45))
            {
                // The shortest receiver has its magazine well close ahead of the guard.
                Holds = ["trigger", "trigger guard", "magazine well", "well cover"], For = CarbineSlot.Grip,
            },
            // As much as there is with the carbine's own well: another may not begin further back.
            new("the finger in the guard", new(m.TriggerX + 9, m.MagazineX - 45, under - 26, under - 1, 9)),
            // From the butt on, over the line itself, so that a post may reach up to it.
            new("the sight line", new(-m.Stock, m.Muzzle, m.SightAxis + 0.5, m.SightAxis + 8, 4), IsLookedThrough: true),
            .. port,
            new("the bore", new(m.Muzzle - 20, m.Muzzle + 50, -2.8, 2.8, 2.8)),
        ];
    }
}

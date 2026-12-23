using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// Feeds and grips that only the tests know of, made of boxes with what anyone outside the library has: one feed for each way in that the library's own magazine does not go, and a
/// grip beside it, and one that is one piece with the stock. They are what proves that the joint has a place for each.
/// </summary>
internal static class CarbinePlainFeeds
{
    /// <summary>From the left: a collar on the receiver's side, and a short box out of it, that rises over the arm.</summary>
    public static readonly CarbinePart Side = CarbinePart.Feed(
        "feed-test",
        "test side feed",
        m =>
        {
            var (x, side) = (m.Places.FeedX, m.Places.SideHalf);
            return
            [
                new("test collar", CarbinePlainParts.Box(new(x - 36, x + 36, -15, 15, -side - 22, -side + 6)), Treatment.Painted),
                new("test side box", Loft.Between([Across(x, 42, -side - 88), Across(x, 0, -side - 1.5)], 30f), Treatment.Moulded) { Finished = FinishedAs.Magazine },
            ];
        },
        m => [CarbinePlainParts.Place("test side box", WearCause.Edges, (m.Places.FeedX, 42, -m.Places.SideHalf - 88), (m.Places.FeedX, 42, -m.Places.SideHalf - 88), 30)],
        new CarbineFeed(FeedWay.Left)
        {
            Well = FeedWell.Covered, Moves = ["test side box"],
            Removal = m => new(new((float)m.Places.FeedX, 40, (float)-m.Places.SideHalf - 80), [new(0, 14, -30)]),
        });

    private static Frame Across(double x, double y, double z) => new(
        new Vector3((float)x, (float)y, (float)z) / 1000, Vector3.UnitX, Vector3.UnitY, [(-0.03f, -0.01f), (0.03f, -0.01f), (0.03f, 0.01f), (-0.03f, 0.01f)]);

    /// <summary>On the top: a bed from the chamber forward, and a flat box on it, that is slid off to the left.</summary>
    public static readonly CarbinePart Top = CarbinePart.Feed(
        "feed-test-top",
        "test top feed",
        m =>
        {
            var (back, front, top) = (m.Places.FeedX + 30, m.Receiver + 60, m.Top);
            return
            [
                // Ahead of the rail; the box itself goes back over that, to the chamber.
                new("test bed", CarbinePlainParts.Box(new(m.Receiver - 6, front, top - 8, top + 7, 9)), Treatment.Painted),
                new("test tray", CarbinePlainParts.Box(new(back, front + 4, top + 6, top + 34, 22)), Treatment.Moulded) { Finished = FinishedAs.Magazine },
            ];
        },
        m => [CarbinePlainParts.Place("test tray", WearCause.Edges, (m.Receiver, m.Top + 30, -22), (m.Receiver, m.Top + 30, 22), 20)],
        new CarbineFeed(FeedWay.Top)
        {
            Well = FeedWell.Covered, Moves = ["test tray"],
            Removal = m => new(new((float)m.Receiver + 30, (float)m.Top + 45, 0), [new(0, 2, 0), new(0, 2, -70)]),
        });

    /// <summary>In a socket: no cartridges, and so no port.</summary>
    public static readonly CarbinePart Cell = CarbinePart.Feed(
        "feed-test-cell",
        "test cell",
        m =>
        {
            var (x, under) = (m.Places.FeedX, -m.Top);
            return
            [
                new("magazine well", CarbinePlainParts.Box(new(x - 38, x + 36, under - 14, under + 7, 15)), Treatment.Painted),
                new("test cell", CarbinePlainParts.Box(new(x - 32, x + 32, under - 80, under - 4, 12)), Treatment.Moulded) { Finished = FinishedAs.Magazine },
            ];
        },
        m => [CarbinePlainParts.Place("test cell", WearCause.Edges, (m.Places.FeedX, -m.Top - 80, 0), (m.Places.FeedX, -m.Top - 80, 0), 40)],
        new CarbineFeed(FeedWay.Socket)
        {
            Well = FeedWell.Feeds, HasPort = false, Cases = CaseWay.None, Moves = ["test cell"], Removal = m => new(new((float)m.Places.FeedX, (float)-m.Top - 70, 0), [new(0, -15, 0)]),
        });

    /// <summary>Right through: what is spent comes out on the left, and no case is thrown.</summary>
    public static readonly CarbinePart Through = CarbinePart.Feed(
        "feed-test-through",
        "test strips",
        m =>
        {
            var (x, under) = (m.Places.FeedX, -m.Top);
            return
            [
                new("magazine well", CarbinePlainParts.Box(new(x - 37, x + 36, under - 20, under + 7, 19)), Treatment.Painted),
                new("test strip", CarbinePlainParts.Box(new(x - 30, x + 30, under - 14, under - 7, -40, 90)), Treatment.PlatedSteel),
            ];
        },
        m => [CarbinePlainParts.Place("test strip", WearCause.Edges, (m.Places.FeedX, -m.Top - 10, 88), (m.Places.FeedX, -m.Top - 10, 88), 30)],
        new CarbineFeed(FeedWay.Through)
        {
            Well = FeedWell.Feeds, Cases = CaseWay.None, Moves = ["test strip"], Removal = m => new(new((float)m.Places.FeedX, (float)-m.Top - 10, 80), [new(0, 0, 65)]),
        });

    /// <summary>Under the barrel: a tube that hangs in a hook behind, is tipped down in front and drawn forward out of it.</summary>
    public static readonly CarbinePart Tube = CarbinePart.Feed(
        "feed-test-tube",
        "test tube",
        m =>
        {
            var (x, under) = (m.Places.FeedX, -m.Top);
            return
            [
                new("magazine well", CarbinePlainParts.Box(new(x - 37, x + 20, under - 44, under + 7, 17)), Treatment.Painted),
                new("test tube", CarbinePlainParts.Box(new(x + 10, Front(m), Low(m) - 24, Low(m), 12)), Treatment.Moulded) { Finished = FinishedAs.Magazine },
            ];
        },
        m => [CarbinePlainParts.Place("test tube", WearCause.Edges, (Front(m), Low(m) - 12, 0), (Front(m), Low(m) - 12, 0), 30)],
        new CarbineFeed(FeedWay.Forward)
        {
            Well = FeedWell.Feeds, Moves = ["test tube"],
            Removal = m => new(new((float)Front(m) - 40, (float)Low(m) - 40, 0), [new(0, 0, 0, -12), new(30, -8, 0, -12)]) { Hinge = new((float)m.Places.FeedX + 10, (float)Low(m) - 12, 0) },
        });

    private static double Front(CarbineLayout m) => m.Measures.SupportHand.X - 60;

    private static double Low(CarbineLayout m) => -m.Top - 16;

    /// <summary>Behind the grip, up into the stock: it needs a bolt that goes back over the hand, and the hand turned.</summary>
    public static readonly CarbinePart Behind = CarbinePart.Feed(
        "feed-test-behind",
        "test rear feed",
        m => [
            new("test shoe", CarbinePlainParts.Box(new(-68, -30, -m.Top - 4, m.Top - 18, 17)), Treatment.Painted),
            new("test rear box", CarbinePlainParts.Box(new(-64, -46, -m.Top - 112, -m.Top + 4, 9)), Treatment.Moulded) { Finished = FinishedAs.Magazine },
        ],
        m => [CarbinePlainParts.Place("test rear box", WearCause.Edges, (-55, -m.Top - 112, 0), (-55, -m.Top - 112, 0), 25)],
        new CarbineFeed(FeedWay.BehindGrip) { Well = FeedWell.Covered, Moves = ["test rear box"], Removal = m => new(new(-75, (float)-m.Top - 126, 0), [new(-30, -14, 0)]) },
        turnsHand: true,
        refuses: (m, _) => m.Places.BoltPull is { } pull ? $"the bolt is pulled back by hand, and goes only {pull:0} mm: too short to fetch a cartridge from behind the grip" : null);

    /// <summary>All of them, the one from the left first.</summary>
    public static readonly CarbinePart[] Feeds = [Side, Top, Cell, Through, Tube, Behind];

    /// <summary>A block round the grip's axis.</summary>
    public static readonly CarbinePart Block = CarbinePart.Grip("grip-test", "test grip", m => [Held(m)], Worn);

    /// <summary>The same, and a bar from it back to the stock.</summary>
    public static readonly CarbinePart Joined = CarbinePart.Grip(
        "grip-test-joined",
        "test bow",
        m =>
        {
            var (x, y) = (m.Measures.GripHand.X, m.Measures.GripHand.Y);
            return [Held(m), new("test bow", CarbinePlainParts.Bar((-0.6 * m.Stock, -m.Top - 16, -m.Top + 6, 9), (-0.4 * m.Stock, y - 24, y - 8, 9), (x - 10, y - 38, y - 24, 9)), Treatment.Wood)];
        },
        Worn,
        joinsStock: true,
        turnsHand: true);

    /// <summary>Both.</summary>
    public static readonly CarbinePart[] Grips = [Block, Joined];

    private static WearPlace[] Worn(CarbineLayout m) =>
        [CarbinePlainParts.Place("test grip", WearCause.Hands, (m.Measures.GripHand.X, m.Measures.GripHand.Y, 0), (m.Measures.GripHand.X, m.Measures.GripHand.Y, 0), 34)];

    private static TargetPart Held(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        (double, double)[] outline = [(-14, -23), (14, -23), (14, 23), (-14, 23)];
        return new("grip", Loft.Between(
            [.. new[] { -6.0, 96 }.Select(down => new Frame(
                new Vector3((float)(m.Places.GripX - down * sin), (float)(-m.Top - down * cos), 0) / 1000, Vector3.UnitZ, new Vector3((float)cos, (float)-sin, 0),
                [.. outline.Select(p => ((float)(p.Item1 / 1000), (float)(p.Item2 / 1000)))]))],
            30f), Treatment.MouldedForTheHand) { Finished = FinishedAs.Grip };
    }
}

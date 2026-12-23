using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A grip that is one piece with the stock: from its foot a bow goes back and up into the stock's belly, and the thumb goes through the hole between. Nothing can come loose, and the hand has the whole weapon in it;
/// but the forearm must come from the side, for the bow is where it else is.
/// </summary>
internal static class CarbineThumbGrip
{
    // How far down the grip the bow goes out from it.
    private const double Foot = 86;

    /// <summary>The library's entry. Only a stock with a belly has something for it to run into.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Grip("grip-thumb", "thumb-hole grip", Build, Wears, joinsStock: true, turnsHand: true);

    private static (double X, double Y) On(CarbineLayout m, double down, double ahead = 0)
    {
        var (sin, cos) = m.Lean;
        return (m.Places.GripX - down * sin + ahead * cos, -m.Top - down * cos - ahead * sin);
    }

    /// <summary>The bow's middle line, from inside the grip's foot to inside the stock: a share of the way, and how high and how wide it is there.</summary>
    private static readonly (double Share, double High, double Wide)[] Bow =
        [(0, 44, 28), (0.09, 40, 27.5), (0.18, 33, 26.5), (0.28, 27.5, 25.5), (0.39, 24.5, 25), (0.5, 23.5, 25), (0.61, 24, 25.5), (0.72, 26, 26.5), (0.83, 29.5, 28), (0.92, 33, 29.5), (1, 36, 30)];

    private static (double X, double Y) Middle(CarbineLayout m, double share)
    {
        // From behind the hand all but level, and then up in one long bend to the stock's toe, whose underside it goes on into.
        var (foot, end) = (On(m, Foot - 4, -4), (X: -0.92 * m.Stock, Y: -m.Top - 13));
        var bend = (X: foot.X + 0.45 * (end.X - foot.X), Y: foot.Y + 0.06 * (end.Y - foot.Y));
        var (first, middle, last) = ((1 - share) * (1 - share), 2 * share * (1 - share), share * share);
        return (first * foot.X + middle * bend.X + last * end.X, first * foot.Y + middle * bend.Y + last * end.Y);
    }

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (sin, cos) = m.Lean;
        // Down the axis: the length fore and aft, how far that is ahead of the axis, and the width. It swells in the palm.
        (double Down, double Long, double Ahead, double Wide)[] rings =
            [(8, 49, 0, 28.5), (17, 47, 0, 30), (32, 46, 0.4, 32), (48, 48, 0.6, 34), (64, 49.6, 0.4, 34.4), (80, 50, 0, 33), (92, 48.6, -0.4, 31), (99, 43, -1, 27), (103, 34, -2, 20)];
        const double inside = 9;
        yield return new("grip", Loft.Between(
            [
                new Frame(At(m.Places.GripX + inside * sin / cos, inside - m.Top), Vector3.UnitZ, Vector3.UnitX, CarbineTarget.Oval(27, 50)),
                .. rings.Select(g => new Frame(At(On(m, g.Down, g.Ahead).X, On(m, g.Down, g.Ahead).Y), Vector3.UnitZ, new Vector3((float)cos, (float)-sin, 0), CarbineTarget.Oval(g.Wide, g.Long))),
            ],
            60f), Treatment.Wood)
        {
            Finished = FinishedAs.Stock, Along = new((float)-sin, (float)-cos, 0),
        };
        yield return new("grip bow", Loft.Between([.. Bow.Select(b =>
        {
            var (at, before, after) = (Middle(m, b.Share), Middle(m, Math.Max(b.Share - 0.03, 0)), Middle(m, Math.Min(b.Share + 0.03, 1)));
            var way = new Vec(after.X - before.X, after.Y - before.Y, 0).Unit();
            return new Frame(At(at.X, at.Y), Vector3.UnitZ, new Vector3((float)way.Y, (float)-way.X, 0), CarbineTarget.Oval(b.Wide, b.High));
        })], 60f), Treatment.Wood) { Finished = FinishedAs.Stock };
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        Vector3 Down(double down, double ahead = 0, double right = 0) => At(On(m, down, ahead).X, On(m, down, ahead).Y, right);
        Vector3 Along(double share, double under, double right = 0) => At(Middle(m, share).X, Middle(m, share).Y - under, right);
        return
        [
            CarbineWear.Touch("grip hand", Down(20), Down(88), 34, 1),
            // The heel of the hand and the wrist lie on it.
            CarbineWear.Touch("grip bow", Along(0.12, -14, 6), Along(0.3, -12, 6), 20, 0.7),
            CarbineWear.Knock("grip foot", Down(103, -12), Down(103, 16), 18, 0.9),
            CarbineWear.Knock("grip bow", Along(0.2, 14), Along(0.75, 13), 17, 0.8),
            CarbineWear.Rub("grip bow", Along(0.3, 0, 12), Along(0.7, 0, 12), 16, 0.7),
            CarbineWear.Dirt("grip bow", Along(0.06, -16), Along(0.06, -16), 15, 0.6),
        ];
    }
}

using System.Globalization;

namespace Gametest.Logic;

/// <summary>A point in the carbine's plane, in millimetres: x along the bore (forward is positive), y up.</summary>
public readonly record struct Point2(int X, int Y);

/// <summary>
/// The frozen measures of a carbine, which come from its recipe alone. The origin is the rear face of the
/// receiver on the bore axis: the receiver spans x 0 to R and y -H/2 to H/2, the stock x -S to 0 and the barrel
/// x R to R+B. Every value is rounded half away from zero to a whole millimetre or gram.
/// </summary>
/// <param name="OverallLengthMm">Stock, receiver and barrel end to end.</param>
/// <param name="WeightG">The sum of the parts' weights.</param>
/// <param name="Butt">The rear of the stock.</param>
/// <param name="GripHand">Where the shooting hand holds the grip.</param>
/// <param name="SupportHand">Where the other hand holds the barrel.</param>
/// <param name="SightLine">The point on the sight line above the middle of the receiver.</param>
public sealed record CarbineMeasures(int OverallLengthMm, int WeightG, Point2 Butt, Point2 GripHand, Point2 SupportHand, Point2 SightLine)
{
    private const double SteelGramsPerCm3 = 7.85;
    private const double PolymerGramsPerCm3 = 1.2;

    /// <summary>The measures of a recipe.</summary>
    public static CarbineMeasures Of(CarbineRecipe r)
    {
        ArgumentNullException.ThrowIfNull(r);
        double b = r.BarrelMm;
        double d = r.BarrelDiameterTenthMm / 10.0;
        double rec = r.ReceiverMm;
        double h = r.ReceiverHeightMm;
        double s = r.StockMm;
        double theta = r.GripAngleTenthDeg / 10.0 * Math.PI / 180.0;

        var barrel = Math.PI / 4 * (d * d - 0.4 * d * (0.4 * d)) * b / 1000 * SteelGramsPerCm3;
        var receiver = rec * h * 30 / 1000 * 0.35 * SteelGramsPerCm3;
        var stock = s * 110 * 40 / 1000 * 0.30 * PolymerGramsPerCm3;
        var magazine = r.MagazineMm * 70.0 * 25 / 1000 * 0.35 * PolymerGramsPerCm3;
        var sight = 120 + 2.0 * r.SightHeightMm;
        var weight = barrel + receiver + stock + 60 + magazine + sight;

        return new CarbineMeasures(
            r.StockMm + r.ReceiverMm + r.BarrelMm,
            Round(weight),
            new Point2(-r.StockMm, 0),
            new Point2(Round(0.25 * rec - 60 * Math.Sin(theta)), Round(-h / 2 - 60 * Math.Cos(theta))),
            // DRILL 20: the support hand moved 1 mm down.
            new Point2(Round(rec + 0.3 * b), Round(-d / 2 - 21)),
            new Point2(Round(0.5 * rec), Round(h / 2 + r.SightHeightMm)));
    }

    /// <summary>
    /// One tab-separated line for <c>measures/carbine.tsv</c>: the name, the length, the weight, then the x and y
    /// of the butt, the grip hand, the support hand and the sight line.
    /// </summary>
    public string ToLine(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var values = new[]
        {
            OverallLengthMm, WeightG, Butt.X, Butt.Y, GripHand.X, GripHand.Y,
            SupportHand.X, SupportHand.Y, SightLine.X, SightLine.Y,
        };
        return name + "\t" + string.Join('\t', values.Select(v => v.ToString(CultureInfo.InvariantCulture)));
    }

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}

using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>What of a stock and of what is worn is measured against each other.</summary>
public enum StockPart
{
    /// <summary>The stock behind the plates on the trunk and the upper arms.</summary>
    Plate,

    /// <summary>The stock in what is soft there.</summary>
    Soft,

    /// <summary>The stock's edges behind those plates.</summary>
    PlatesCut,

    /// <summary>The stock's edges behind what is stiff on a forearm.</summary>
    ForearmsPlate,

    /// <summary>The stock's edges through a sleeve.</summary>
    Forearm,

    /// <summary>The stock's edges behind what is stiff on the head.</summary>
    HeadsPlate,

    /// <summary>The cloth at the cheek in the stock.</summary>
    Cheek,

    /// <summary>The cloth at the cheek beyond the stock, out on its other side.</summary>
    CheekOver,
}

/// <summary>
/// How deep a stock and what is worn may be in each other. What was approved by eye is the hunter's coat, and it is the measure where cloth is meant to be pressed: before the shoulder and at the cheek. A sleeve is not: the coat's own
/// was once cut to 80 mm, and a measure like that lets everything by.
/// </summary>
public static class StockLimits
{
    // Two forms of so few triangles do not lie closer to each other.
    private const float Stiff = 0.005f;

    // As deep as a butt is meant to be pressed in.
    private const float Pressed = 0.01f;

    // So far to each side of the stock's surface it is asked what is there.
    private const float Beside = 0.001f;

    /// <summary>Whether what is measured does not give way.</summary>
    public static bool IsStiff(StockPart part) => part is StockPart.Plate or StockPart.PlatesCut or StockPart.ForearmsPlate or StockPart.HeadsPlate;

    /// <summary>The most that is right, in metres, where the hunter's coat gives <paramref name="coatMetres"/>.</summary>
    public static float MostOf(StockPart part, float coatMetres) => part switch
    {
        _ when IsStiff(part) => Stiff,
        StockPart.Soft or StockPart.Cheek => Math.Max(coatMetres, Pressed),
        // Beyond a cheek piece the coat's own collar comes 9 mm while the weapon goes up. A face that has swallowed the piece comes farther.
        StockPart.Forearm or StockPart.CheekOver => Pressed,
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, null),
    };

    /// <summary>
    /// Those of a stock's points that look to one side with nothing more of the stock beyond them. The cheek lies on the other side, so its cloth is never over these; and that is how a face that has swallowed the stock is found, for how
    /// deep it is in it is never more than half of what a cheek piece is high.
    /// </summary>
    /// <param name="points">Points on the stock.</param>
    /// <param name="triangles">The stock, three corners for each triangle, seen counter-clockwise from outside.</param>
    /// <param name="way">The way to the side, a unit vector.</param>
    public static IReadOnlyList<Vector3> FarSide(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> triangles, Vector3 way)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(triangles);
        var stock = new WayOut(triangles, way, 1);
        return [.. points.Where(p => stock.Out(p - (Beside * way)) > 0 && stock.Out(p + (Beside * way)) == 0)];
    }
}

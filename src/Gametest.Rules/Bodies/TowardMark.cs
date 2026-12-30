namespace Gametest.Rules.Bodies;

/// <summary>
/// How a figure that aims turns to its mark, to the side as well as up and down. To one that is new, to another and back again when there is none it comes at a pace of its own; but with one that it has already it goes at once: at a
/// pace alone it stays behind for as long as somebody goes past, two thirds of a metre at a jog.
/// </summary>
/// <remarks>It is only what is drawn: whether a shot hits is the server's.</remarks>
public static class TowardMark
{
    /// <summary>One who is nearer than this is come to at the pace alone: whoever goes through another has him on all sides in a moment.</summary>
    public const double NearestMetres = 1;

    // In a tenth of a second half of the way.
    private const double ComesASecond = 7;

    /// <summary>How far the figure is turned now. All are in degrees, and are asked the short way round.</summary>
    /// <param name="drawn">How far it was in the last picture.</param>
    /// <param name="wanted">How far it would be to have the mark before it.</param>
    /// <param name="moved">How much of that has come since the last picture by the one who aims and his mark having moved or turned; 0 when the mark is new.</param>
    /// <param name="most">So far it is turned at the most, either way: a mark beyond is waited for there.</param>
    /// <param name="seconds">The time since the last picture.</param>
    public static double Now(double drawn, double wanted, double moved, double most, double seconds)
    {
        var to = ShortWay(wanted);
        var held = Math.Clamp(to, -most, most);
        // A mark that comes round behind the figure, from its one side to the other, was beyond the most before and is so still.
        var at = drawn + held - Math.Clamp(to - moved, -most, most);
        return at + (ShortWay(held - at) * (1 - Math.Exp(-ComesASecond * seconds)));
    }

    private static double ShortWay(double degrees) => Math.IEEERemainder(degrees, 360);
}

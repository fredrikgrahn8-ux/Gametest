namespace Gametest.Rules;

/// <summary>
/// Whether one goes backward: which way one goes against which way one faces. Who does steps backward (<see cref="Bodies.LegsTurn"/>) and does not run (<see cref="PaceChoice"/>). Ways are in degrees to the right of where one faces.
/// </summary>
public static class BackwardWay
{
    /// <summary>
    /// Half way between straight to the side and slantwise back: the keys give the one or the other, and neither is near it. At a right angle itself the keys' own way straight to the side would be on the limit.
    /// </summary>
    public const double From = 112.5;

    /// <summary>How far past that one goes before it changes, either way: a direction that hovers there does not have it go to and fro.</summary>
    public const double Hold = 10;

    /// <summary>Whether it is backward.</summary>
    /// <param name="way">The way one goes.</param>
    /// <param name="was">Whether it was backward until now.</param>
    /// <param name="from">Where backward begins, for who has a reason of his own.</param>
    /// <returns>Whether it is now.</returns>
    public static bool Is(double way, bool was, double from = From) => Math.Abs(Math.IEEERemainder(way, 360)) >= from + (was ? -Hold : Hold);
}

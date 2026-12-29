namespace Gametest.Rules.Gui;

/// <summary>
/// The squares that can be pointed at while the bag is open, in one count, so that what is under the pointer, what is chosen and
/// what is held is always one number. From 0 up they are the bag's own (<see cref="BagSlots"/>). The places on the body have -3 and
/// -14 to -100, which are kept.
/// </summary>
public static class Spots
{
    /// <summary>The first square of what stands open beside the bag. In the silo it is the ore's, and the things have those after it.</summary>
    public const int BoxFirst = -201;

    /// <summary>The last square that anything beside the bag can have; the count goes down.</summary>
    public const int BoxLast = -224;

    /// <summary>The line under the bag that throws away what is let go there.</summary>
    public const int Throw = -300;

    /// <summary>Whether a square is one of the bag's own.</summary>
    /// <param name="spot">The square.</param>
    public static bool IsInBag(int spot) => spot >= 0;

    /// <summary>Whether a square is one of what stands beside the bag.</summary>
    /// <param name="spot">The square.</param>
    public static bool IsBeside(int spot) => spot is <= BoxFirst and >= BoxLast;
}

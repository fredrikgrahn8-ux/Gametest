using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>Makes the places where a part of the carbine is worn, one way for each cause. The radii are in millimetres.</summary>
internal static class CarbineWear
{
    /// <summary>Hands or a cheek touch it.</summary>
    internal static WearPlace Touch(string name, Vector3 from, Vector3 to, double radius, double strength) =>
        new(name, WearCause.Hands, from, to, M(radius), (float)strength);

    /// <summary>Metal slides on metal, that way.</summary>
    internal static WearPlace Slide(string name, Vector3 from, Vector3 to, double radius, double strength, Vector3 along) =>
        new(name, WearCause.MovingParts, from, to, M(radius), (float)strength, along);

    /// <summary>It meets the ground, a wall or other gear first, and its edges are worn widest.</summary>
    internal static WearPlace Knock(string name, Vector3 from, Vector3 to, double radius, double strength) =>
        new(name, WearCause.Edges, from, to, M(radius), (float)strength);

    /// <summary>It lies against the body and its gear when the carbine is carried.</summary>
    internal static WearPlace Rub(string name, Vector3 from, Vector3 to, double radius, double strength) =>
        new(name, WearCause.Handling, from, to, M(radius), (float)strength);

    /// <summary>
    /// Dirt stays there, and the crevices' grid is too coarse to see it: round what stands out a little from a flat side,
    /// and on what is put down on the ground.
    /// </summary>
    internal static WearPlace Dirt(string name, Vector3 from, Vector3 to, double radius, double strength) =>
        new(name, WearCause.Dirt, from, to, M(radius), (float)strength);

    /// <summary>The powder's gas comes out there.</summary>
    internal static WearPlace Gas(string name, Vector3 from, Vector3 to, double radius, double strength) =>
        new(name, WearCause.PowderGas, from, to, M(radius), (float)strength);

    /// <summary>A place on the right side, and the same on the left.</summary>
    internal static WearPlace[] BothSides(WearPlace right)
    {
        // From nought, so that none stays none without a sign.
        static Vector3 Over(Vector3 p) => new(p.X, p.Y, 0 - p.Z);
        return [right, right with { From = Over(right.From), To = Over(right.To), Along = Over(right.Along) }];
    }

    /// <summary>
    /// The butt, whose lowest and highest points these are: it is put down on its toe, knocked at its heel too, and is dirty behind.
    /// </summary>
    internal static IEnumerable<WearPlace> Butt(CarbineLayout m, double toe, double heel) =>
    [
        Knock("butt toe", At(3 - m.Stock, toe), At(3 - m.Stock, toe), 45, 1),
        Knock("butt heel", At(3 - m.Stock, heel), At(3 - m.Stock, heel), 35, 0.8),
        Dirt("butt plate", At(-m.Stock, m.Top - 10), At(-m.Stock, toe + 3), 26, 0.55),
    ];

    /// <summary>
    /// The support hand round its frozen point, for a handguard that is so many millimetres wide to each side there: under
    /// it and along both its sides, from outside, so that the barrel within is touched by nobody.
    /// </summary>
    internal static IEnumerable<WearPlace> SupportHand(CarbineLayout m, double half)
    {
        // The line that the fingers follow, a little outside the sides.
        var side = half + 4;
        var (x, y) = (m.Measures.SupportHand.X, m.Measures.SupportHand.Y);
        return
        [
            Touch("support hand", At(x - 40, y - 6), At(x + 40, y - 6), 21, 1),
            Touch("support hand", At(x - 40, y + 9, side), At(x + 40, y + 9, side), 18, 1),
            Touch("support hand", At(x - 40, y + 9, -side), At(x + 40, y + 9, -side), 18, 1),
        ];
    }
}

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

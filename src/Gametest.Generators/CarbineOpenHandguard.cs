using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A handguard with open sides: a shell under the barrel, held to the spine over it by the receiver's band and by a block
/// at the far end, and the gas block ahead of that. Between shell and spine the barrel is seen all the way.
/// </summary>
internal static class CarbineOpenHandguard
{
    // How far the gas block reaches ahead of the handguard.
    private const double GasBlock = 24;

    /// <summary>The library's entry. The spine is the handguard's upper side, and ends inside the front block.</summary>
    public static CarbinePart Part { get; } = new("open handguard", CarbineSlot.Handguard, Build, Wears)
    {
        Spine = m => [new(m.GuardFront - 5, m.BarrelClear, m.SpineFront)],
    };

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (d, front) = (m.BarrelRadius, m.GuardFront);
        Section Block(double x, double less) => new(
            x, -d - 5 + less, d + 9 - 2 * less, half: d + 4 - less, radiusTop: 5, radiusBottom: 5);
        yield return new("gas block", Along(1, 1,
            Block(front - 1, 0), Block(front + GasBlock - 8, 0), Block(front + GasBlock, 2.5)), TargetSurface.Steel);

        Section Shell(double x) => new(
            x, m.GuardUnderside(x), -m.BarrelClear, HalfBottom: 17, HalfTop: m.GuardHalf(x), RadiusTop: 0, RadiusBottom: 9);
        yield return new("handguard", Join([
            Along(0, 2, Shell(m.GuardBack + 5), Shell(front - 5)), CarbineTarget.GuardBand(m, front - 26, front),
        ]), TargetSurface.Polymer);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        .. CarbineWear.SupportHand(m),
        CarbineWear.Knock("front block", At(m.GuardFront - 8, -m.BarrelClear - 12), At(m.GuardFront - 8, m.SpineFront - 4), 40, 0.9),
        CarbineWear.Rub("left handguard", At(m.GuardBack, m.Top - 10, -22), At(m.GuardFront, m.SpineFront - 8, -22), 24, 0.6),
        CarbineWear.Gas("gas block", At(m.GuardFront + 4, 0), At(m.GuardFront + 20, 0), 34, 0.3),
    ];
}

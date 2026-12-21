using Gametest.Logic.Things;

namespace Gametest.Logic.Work;

/// <summary>
/// The repair of the silo's lock, a second job: three steps, each in its three ways. These are the AI's first figures
/// of 21 December 2026, not the owner's.
/// <list type="table">
/// <listheader><term>Step</term><description>fast / quiet / safe: seconds, sound, vibration; one hand; fast lowers the lock's maximum by 10</description></listheader>
/// <item><term>open the cover</term><description>20 s, 60, 20 / 90 s, 5, 2 / 50 s, 20, 5</description></item>
/// <item><term>mend the springs</term><description>30 s, 40, 10 / 150 s, 5, 1 / 90 s, 15, 3</description></item>
/// <item><term>set and test it</term><description>25 s, 30, 5 / 75 s, 5, 1 / 40 s, 10, 2</description></item>
/// </list>
/// In all: 75 s fast, 315 s quiet, 180 s safe; fast lowers the maximum by 30 in all. A mended lock has its maximum
/// lowered by <see cref="LowerBy"/> and by what the fast way lost (<see cref="Mended"/>). No ore is lost and nothing breaks.
/// </summary>
public static class LockRepair
{
    /// <summary>How much any mending lowers the lock's maximum.</summary>
    public const int LowerBy = 20;

    /// <summary>The three steps, in order.</summary>
    public static IReadOnlyList<JobStep> Steps { get; } =
    [
        new(new WorkStep("open the cover", 20, 60, 20), new WorkStep("open the cover", 90, 5, 2), new WorkStep("open the cover", 50, 20, 5), FastMaxLoss: 10),
        new(new WorkStep("mend the springs", 30, 40, 10), new WorkStep("mend the springs", 150, 5, 1), new WorkStep("mend the springs", 90, 15, 3), FastMaxLoss: 10),
        new(new WorkStep("set and test it", 25, 30, 5), new WorkStep("set and test it", 75, 5, 1), new WorkStep("set and test it", 40, 10, 2), FastMaxLoss: 10),
    ];

    /// <summary>The lock before it is mended: worn as the silo's lock is, of a hundred.</summary>
    public static Durability Whole => new(100 - Silo.Numbers.LockWearPercent, 100);

    /// <summary>The seconds of the whole repair in one way.</summary>
    /// <param name="way">The way.</param>
    /// <returns>The sum of the steps' seconds.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public static int TotalSeconds(WorkWay way) => Steps.Sum(s => s.In(way).Seconds);

    /// <summary>How much the whole repair in one way lowers the lock's maximum.</summary>
    /// <param name="way">The way.</param>
    /// <returns>The sum of the steps' maximum lost.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="way"/> is not a way.</exception>
    public static int MaxLost(WorkWay way) => Steps.Sum(s => s.MaxLost(way));

    /// <summary>The lock once mended.</summary>
    /// <param name="lowered">What the repair's ways lost of the maximum, 0 or more.</param>
    /// <returns><see cref="Whole"/> lowered by <see cref="LowerBy"/> and <paramref name="lowered"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lowered"/> is below 0.</exception>
    public static Durability Mended(int lowered)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(lowered);
        return Whole.Lowered(LowerBy + lowered);
    }
}

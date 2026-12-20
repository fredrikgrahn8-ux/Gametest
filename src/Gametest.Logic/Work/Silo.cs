namespace Gametest.Logic.Work;

/// <summary>
/// The silo: where it stands, how far a hand reaches it, and the four steps of working it. These are the AI's
/// first figures of 20 December 2026, not the owner's.
/// <list type="table">
/// <listheader><term>Step</term><description>seconds, sound, vibration</description></listheader>
/// <item><term>break the casing</term><description>40 s, 150, 40</description></item>
/// <item><term>bypass the lock</term><description>30 s, 20, 5</description></item>
/// <item><term>release the vessel</term><description>30 s, 120, 100</description></item>
/// <item><term>lift aboard</term><description>20 s, 60, 120</description></item>
/// </list>
/// </summary>
public static class Silo
{
    /// <summary>The centre's east position in centimetres.</summary>
    public const int XCm = -110_000;

    /// <summary>The centre's north position in centimetres.</summary>
    public const int ZCm = -300;

    /// <summary>The width in centimetres.</summary>
    public const int WidthCm = 300;

    /// <summary>The depth in centimetres.</summary>
    public const int DepthCm = 300;

    /// <summary>The height in centimetres.</summary>
    public const int HeightCm = 600;

    /// <summary>How far from the centre a hand reaches the silo, in centimetres.</summary>
    public const int ReachCm = 350;

    /// <summary>The four steps, in order.</summary>
    public static IReadOnlyList<WorkStep> Steps { get; } =
    [
        new("break the casing", 40, 150, 40),
        new("bypass the lock", 30, 20, 5),
        new("release the vessel", 30, 120, 100),
        new("lift aboard", 20, 60, 120),
    ];

    /// <summary>The seconds of all the steps together.</summary>
    public static int TotalSeconds => Steps.Sum(s => s.Seconds);

    /// <summary>Whether a point is within reach: its ground distance to the centre is at most <see cref="ReachCm"/>.</summary>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">North position in centimetres.</param>
    /// <returns>True when in reach.</returns>
    public static bool InReach(int xCm, int zCm)
    {
        long dx = (long)xCm - XCm;
        long dz = (long)zCm - ZCm;
        if (Math.Abs(dx) > ReachCm || Math.Abs(dz) > ReachCm)
        {
            return false;
        }

        return (dx * dx) + (dz * dz) <= (long)ReachCm * ReachCm;
    }
}

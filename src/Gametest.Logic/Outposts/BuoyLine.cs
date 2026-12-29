namespace Gametest.Logic.Outposts;

/// <summary>
/// The line of listening buoys across the valley, half way between the silo and the outpost's gate and square to the way
/// between them: what makes the way home a choice. The AI's first figures of 23 December 2026, not the owner's; the owner
/// changes them by playing. They follow from what the rules already say of a walker on the valley's soft ground
/// (<see cref="FootSignature"/>, <see cref="Conditions"/>) and of the buoys, which hear as the valley buoy does.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Buoys, and metres between them</term><description>14, 88 m: the middle of a gap is 44 m from two of them (43.9 to 44.3 m in the real gaps, 43.9 in the narrowest)</description></item>
/// <item><term>Loads</term><description>11 kg is both tools; 12 kg with a cell pack too; 26 kg is one tool and half a silo; 31 kg is one tool in the hand, one in the bag and 500 ore, and 32 kg with a cell pack too; the bag alone stops at 30 kg</description></item>
/// <item><term>Heard at a walk by day</term><description>29 m with both tools, 30 m with a pack, 39 m with half a silo too: all slip through</description></item>
/// <item><term>Heard at a walk after sunset</term><description>43.5 m with both tools: slips through in the very middle of a gap and nowhere else; 45 m with a pack, 54 m with one tool and half a silo, 58.5 m with both: heard in every gap</description></item>
/// <item><term>Heard at a stroll after sunset</term><description>45 m with one tool and half a silo (26 kg): heard in every gap, and at no lower sound would it be; 48 m with both tools and half a silo; 36 m and 37.5 m with both tools, without and with a pack: slips through</description></item>
/// <item><term>Heard at a creep after sunset</term><description>12 m with a pack, 15 m with all of it: slips through, for some 77 m at 1.27 m/s in place of 4.25, some 43 s more than walking</description></item>
/// <item><term>Heard at a run</term><description>88 m by day and 44 m in the day's rain with both tools: heard, in the rain everywhere but in the very middle of the five wider gaps</description></item>
/// <item><term>The way round either end</term><description>720 m more close round its hearing and 800 m by one corner: some three minutes with one tool and half a silo at a walk</description></item>
/// </list>
/// </summary>
public static class BuoyLine
{
    /// <summary>The id of the first; the others follow it.</summary>
    public const byte FirstId = 11;

    /// <summary>The distance between two neighbours, in centimetres, to the metre their places are rounded to.</summary>
    public const int GapCm = 8_800;

    private static readonly (int XCm, int ZCm)[] Places =
    [
        (-121_600, 67_400), (-125_200, 59_400), (-128_700, 51_300), (-132_300, 43_300), (-135_900, 35_300), (-139_400, 27_200), (-143_000, 19_200),
        (-146_600, 11_100), (-150_200, 3_100), (-153_700, -5_000), (-157_300, -13_000), (-160_900, -21_000), (-164_400, -29_100), (-168_000, -37_100),
    ];

    /// <summary>The buoys, along the line.</summary>
    public static IReadOnlyList<Sensor> Buoys { get; } = [.. Places.Select((p, i) => new Sensor((byte)(FirstId + i), p.XCm, p.ZCm, Buoy.Test.Senses))];

    /// <summary>
    /// The buoys of a world with the line: the world's own two, and the line's. It is here and not in <see cref="Buoy"/>, whose
    /// buoys the line hears as: each would wait for the other's figures.
    /// </summary>
    public static IReadOnlyList<Sensor> WithWorld { get; } = [.. Buoy.InWorld, .. Buoys];

    /// <summary>The number of a buoy of the line, counted from 1; 0 for any other.</summary>
    /// <param name="sensorId">The sensor's id.</param>
    /// <returns>The number.</returns>
    public static int NumberOf(byte sensorId) => sensorId >= FirstId && sensorId < FirstId + Places.Length ? sensorId - FirstId + 1 : 0;
}

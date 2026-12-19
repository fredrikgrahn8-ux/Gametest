namespace Gametest.Logic;

/// <summary>The listening buoys of the world.</summary>
public static class Buoy
{
    /// <summary>A buoy decides this often, in turns.</summary>
    public const int DecideEveryTurns = 5;

    /// <summary>The test buoy: id 1, listens for sound and feels vibration.</summary>
    public static Sensor Test { get; } = new(
        1,
        -120_000,
        0,
        [new Sense(Channels.Sound, 100), new Sense(Channels.Vibration, 150)]);

    /// <summary>
    /// The ridge buoy: id 2, on the ridge's west slope 200 m west of the crest (x = 120 000). It sees heat out to 500 m on a
    /// clear line and loses a player behind the crest. Its x stays at 100 000: the coarse map gives clear sight to 150 m west
    /// and blocks 150 m east of the crest.
    /// </summary>
    public static Sensor Ridge { get; } = new(
        2,
        100_000,
        0,
        [new Sense(Channels.Heat, 2000), new Sense(Channels.Sound, 100), new Sense(Channels.Vibration, 150)]);

    /// <summary>The buoys in the world: the test buoy and the ridge buoy.</summary>
    public static IReadOnlyList<Sensor> InWorld { get; } = [Test, Ridge];
}

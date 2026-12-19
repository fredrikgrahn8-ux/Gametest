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

    /// <summary>The buoys in the world; for now just the test buoy.</summary>
    public static IReadOnlyList<Sensor> InWorld { get; } = [Test];
}

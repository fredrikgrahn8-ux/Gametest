namespace Gametest.Rules.Bodies;

/// <summary>
/// At which distances a person and what he has on are drawn with less. All parts change at once: each is measured from the middle of one and the same room (<see cref="MiddleHeight"/>), and not from its own, for else there are
/// distances at which one part has gone and the next has not come.
/// </summary>
public static class PersonLevels
{
    /// <summary>From here on the second level is seen: between two steps of the match's camera, so that the own player does not change while one stands or runs.</summary>
    public const double NearMetres = 5.35;

    /// <summary>From here on the third is seen: a head is then some twelve points high at 1080 lines.</summary>
    public const double MiddleMetres = 17;

    /// <summary>Beyond this loose cloth hangs still, for nobody sees that it moves.</summary>
    public const double ClothMetres = 40;

    /// <summary>How high over the feet the middle of that room is.</summary>
    public const double MiddleHeight = 1.0;

    /// <summary>How far from the middle the room goes to the sides and up and down: whatever a body does and wears is within it.</summary>
    public const double HalfWide = 1.3;
    public const double HalfHigh = 1.4;

    /// <summary>Where a level is seen: from here and to there; to 0 is for ever.</summary>
    /// <param name="level">0 near by, 1 after it and 2 far off.</param>
    public static (double From, double To) Of(int level) => level switch
    {
        0 => (0, NearMetres),
        1 => (NearMetres, MiddleMetres),
        2 => (MiddleMetres, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "a person has three levels"),
    };
}

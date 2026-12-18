namespace Gametest.Logic;

/// <summary>How a body moves, which decides how far away it is noticed.</summary>
public enum Movement
{
    /// <summary>Standing still.</summary>
    Still,

    /// <summary>Walking.</summary>
    Walking,

    /// <summary>Running.</summary>
    Running,
}

/// <summary>How a watcher takes in a body that is noticed.</summary>
public enum Perception
{
    /// <summary>Out of range: the watcher notices nothing.</summary>
    NotNoticed,

    /// <summary>Noticed, but beyond close range: only heard.</summary>
    Heard,

    /// <summary>Noticed within close range: seen.</summary>
    Seen,
}

/// <summary>The signature rule: how far away a body is noticed, by how it moves.</summary>
public static class Signature
{
    /// <summary>The distance in centimetres within which a body is seen, not only heard.</summary>
    public const int CloseRangeCm = 1000;

    /// <summary>The highest speed in centimetres per second that is real movement; above it the body jumped.</summary>
    public const int MaxPlausibleSpeedCmPerSecond = 2000;

    /// <summary>
    /// How a body moves, from its speed in centimetres per second: under 50 still, 50 to 650 walking, 651 to 2000
    /// running, and over 2000 (a jump, not movement) still. A negative speed is refused.
    /// </summary>
    public static Movement MovementFromSpeed(int cmPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cmPerSecond);
        return cmPerSecond switch
        {
            > MaxPlausibleSpeedCmPerSecond => Movement.Still,
            > 650 => Movement.Running,
            >= 50 => Movement.Walking,
            _ => Movement.Still,
        };
    }

    /// <summary>The distance in centimetres out to which a body moving this way is noticed.</summary>
    public static int NoticeRangeCm(Movement movement) => movement switch
    {
        Movement.Still => 1000,
        Movement.Walking => 2500,
        Movement.Running => 8000,
        _ => throw new ArgumentOutOfRangeException(nameof(movement)),
    };

    /// <summary>Whether a body moving this way is noticed at the distance. A negative distance is refused.</summary>
    public static bool IsNoticed(Movement movement, int distanceCm)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        return distanceCm <= NoticeRangeCm(movement);
    }

    /// <summary>Seen within close range, heard when noticed beyond it, and otherwise not noticed.</summary>
    public static Perception Perceive(Movement movement, int distanceCm)
    {
        if (!IsNoticed(movement, distanceCm))
        {
            return Perception.NotNoticed;
        }

        return distanceCm <= CloseRangeCm ? Perception.Seen : Perception.Heard;
    }
}

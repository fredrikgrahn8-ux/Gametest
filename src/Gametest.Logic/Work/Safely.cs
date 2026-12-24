namespace Gametest.Logic.Work;

/// <summary>Why a safe run does not start, or stops.</summary>
public enum SafelyReason : byte
{
    /// <summary>No reason: the run may start, or runs on.</summary>
    None = 0,

    /// <summary>The player is not within reach of the silo.</summary>
    NotAtSilo = 1,

    /// <summary>Another hand keeps the silo.</summary>
    OtherHand = 2,

    /// <summary>The disturbance clock is going and the safe way waits for it to pass.</summary>
    Clock = 3,

    /// <summary>Someone is within hearing of the step's sound.</summary>
    Heard = 4,

    /// <summary>A disturbance came while the run went.</summary>
    Disturbance = 5,

    /// <summary>The player pressed the key to stop it.</summary>
    Pressed = 6,

    /// <summary>The player took over by holding F.</summary>
    ByHand = 7,

    /// <summary>The silo's job is done.</summary>
    Done = 8,

    /// <summary>The step needs a second hand, and none is there.</summary>
    NeedsTwo = 9,

    /// <summary>What is left is a step another player has begun, and the run was asked for before its own last step ended: only a new ask takes it over.</summary>
    PressAgain = 10,
}

/// <summary>What is seen of the silo, a player and the others when a safe run is asked or goes on.</summary>
/// <param name="AtSilo">Whether the player is within reach of the silo.</param>
/// <param name="HeldF">Whether the player holds F.</param>
/// <param name="OtherHandKeeps">Whether another hand keeps the silo.</param>
/// <param name="Clock">Whether the disturbance clock is going.</param>
/// <param name="SomeoneHears">Whether someone is within hearing of the step.</param>
/// <param name="Done">Whether the silo's job is done.</param>
/// <param name="NeedsTwo">Whether the step needs a second hand and none is there.</param>
/// <param name="PressAgain">Whether all that is left for a run that has worked is a half step that another has begun.</param>
public readonly record struct SafelyLook(
    bool AtSilo,
    bool HeldF,
    bool OtherHandKeeps,
    bool Clock,
    bool SomeoneHears,
    bool Done,
    bool NeedsTwo = false,
    bool PressAgain = false);

/// <summary>The kind of a change of a safe run.</summary>
public enum SafelyChangeKind : byte
{
    /// <summary>The run started.</summary>
    Started = 0,

    /// <summary>The run stopped.</summary>
    Stopped = 1,

    /// <summary>The run was asked for and refused.</summary>
    Refused = 2,
}

/// <summary>A change of a safe run.</summary>
/// <param name="PlayerId">The player's id.</param>
/// <param name="Kind">What changed.</param>
/// <param name="Step">The step in progress counted from 1 (the step count + 1 when done).</param>
/// <param name="Reason">Why; <see cref="SafelyReason.None"/> for <see cref="SafelyChangeKind.Started"/>.</param>
public readonly record struct SafelyChange(int PlayerId, SafelyChangeKind Kind, int Step, SafelyReason Reason);

/// <summary>
/// When a run of the silo's safe way may start and when it stops. These are the AI's first figures of 20 December
/// 2026, not the owner's.
/// <list type="table">
/// <listheader><term>Figure</term><description>value; where</description></listheader>
/// <item><term>The hearing of a step</term><description>the safe way's sound times a person's sound acuity (300 %), in centimetres; <c>Safely.HearingCm</c></description></item>
/// <item><term>Heard</term><description>a point within the hearing, on the ground, from the silo's centre; <c>Safely.Hears</c></description></item>
/// <item><term>A run may start</term><description>not done, at the silo, F not held, no other hand keeps it, the clock not going, no one hears, not waiting for a second hand; the first that fails is the reason; <c>Safely.Refusal</c></description></item>
/// <item><term>A run stops</term><description>done, pressed, F held, away from the silo, a disturbance, heard, only another's half step left, a second hand needed, in that order; another hand keeping it is not read; <c>Safely.Stop</c></description></item>
/// </list>
/// </summary>
public static class Safely
{
    /// <summary>How far the safe way of a step is heard by a person, in centimetres.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The sound reach in centimetres.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="step"/> is null.</exception>
    public static long HearingCm(JobStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return Sensing.ReachCm(step.Safe.Sound, SoundAcuityPercent());
    }

    /// <summary>Whether a point is within hearing of the step, from the silo's centre.</summary>
    /// <param name="step">The step.</param>
    /// <param name="xCm">The point's x in centimetres.</param>
    /// <param name="zCm">The point's z in centimetres.</param>
    /// <returns>True when the ground distance is at most the hearing.</returns>
    public static bool Hears(JobStep step, int xCm, int zCm)
    {
        var hearing = HearingCm(step);
        long dx = (long)xCm - Silo.XCm;
        long dz = (long)zCm - Silo.ZCm;
        return (dx * dx) + (dz * dz) <= hearing * hearing;
    }

    /// <summary>Why a safe run may not start; the first that fails.</summary>
    /// <param name="look">What is seen.</param>
    /// <returns>The reason, or <see cref="SafelyReason.None"/> when it may start.</returns>
    public static SafelyReason Refusal(SafelyLook look) =>
        look.Done ? SafelyReason.Done
        : !look.AtSilo ? SafelyReason.NotAtSilo
        : look.HeldF ? SafelyReason.ByHand
        : look.OtherHandKeeps ? SafelyReason.OtherHand
        : look.Clock ? SafelyReason.Clock
        : look.SomeoneHears ? SafelyReason.Heard
        : look.NeedsTwo ? SafelyReason.NeedsTwo
        : SafelyReason.None;

    /// <summary>Why a safe run stops; the first that holds. Another hand keeping the silo is not read.</summary>
    /// <param name="look">What is seen.</param>
    /// <param name="pressed">Whether the player pressed the key to stop it.</param>
    /// <returns>The reason, or <see cref="SafelyReason.None"/> when it runs on.</returns>
    public static SafelyReason Stop(SafelyLook look, bool pressed) =>
        look.Done ? SafelyReason.Done
        : pressed ? SafelyReason.Pressed
        : look.HeldF ? SafelyReason.ByHand
        : !look.AtSilo ? SafelyReason.NotAtSilo
        : look.Clock ? SafelyReason.Disturbance
        : look.SomeoneHears ? SafelyReason.Heard
        : look.PressAgain ? SafelyReason.PressAgain
        : look.NeedsTwo ? SafelyReason.NeedsTwo
        : SafelyReason.None;

    private static int SoundAcuityPercent() =>
        Perceiving.Person.First(s => s.Channel == Channels.Sound).AcuityPercent;
}

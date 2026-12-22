using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>What a window sees in a frame, for <see cref="WorkHold"/>.</summary>
/// <param name="Partner">Whether the window has another to hand the controls to: it is one of a test match's two.</param>
/// <param name="Controls">Whether the window has the controls.</param>
/// <param name="KeyDown">Whether the engine reports the work key as down.</param>
/// <param name="Beside">Whether the player is beside the silo, where its steps are shown (<see cref="JobText.Shows"/>).</param>
/// <param name="Downed">Whether the player is downed.</param>
/// <param name="Connected">Whether the connection to the gateway is up.</param>
/// <param name="Job">The newest job the server told; null before the first.</param>
public readonly record struct WorkSeen(
    bool Partner, bool Controls, bool KeyDown, bool Beside, bool Downed, bool Connected, JobNow? Job);

/// <summary>
/// Whether work is held in this window. With the controls the work key decides. A window of a test match that loses
/// the controls while work is held holds on for the player who left, until it has the controls again or the work can
/// no longer be held: the player is downed or not beside the silo, the connection is gone, or the job that was held is
/// done or another has opened, so the silo's lift never runs on into the lock's repair. Ended, it stays ended.
/// <para>
/// It exists because docs/ai-handover.md, section 7, says that if playing a sentence alone at one machine is a chore,
/// that is mended before any feature: some sentences need both players to hold F, and only the window with the controls
/// takes keys, so one person could not play them.
/// </para>
/// <para>
/// The engine lets go of every key when a window loses the focus, and where in that it does so differs: it may report
/// the key up before or after the controls are gone. So a key let go less than <see cref="JustLetGoMs"/> before they
/// left counts as held, and without the controls the key is not read at all. Not thread-safe.
/// </para>
/// </summary>
public sealed class WorkHold
{
    /// <summary>A key let go less than this many milliseconds before the controls left counts as held when they did.</summary>
    public const long JustLetGoMs = 100;

    /// <summary>What the window says while it holds on.</summary>
    public const string Words = "holding F for you: come back to this window to let go";

    // Whether the last look had the controls: only the first look without them may begin to hold on.
    private bool hadControls;

    // When the key was last seen let go; null while it is held, or before it ever was.
    private long? letGoAtMs;

    // The job that was worked when work was last held.
    private byte heldJob;

    /// <summary>Whether work is held: by the key, or for the player who left the window.</summary>
    public bool Held { get; private set; }

    /// <summary>Whether the window holds on for the player who left it.</summary>
    public bool HoldsOn { get; private set; }

    /// <summary>Takes what the window sees in a frame, and decides.</summary>
    /// <param name="seen">What it sees.</param>
    /// <param name="nowMs">The time, in milliseconds; never less than at the look before.</param>
    public void Look(in WorkSeen seen, long nowMs)
    {
        if (seen.Controls)
        {
            LookAtKey(seen, nowMs);
        }
        else
        {
            var held = hadControls ? Held || (letGoAtMs is { } at && nowMs - at < JustLetGoMs) : HoldsOn;
            HoldsOn = held && CanGoOn(seen);
            Held = HoldsOn;
            letGoAtMs = null;
        }

        hadControls = seen.Controls;
    }

    private void LookAtKey(in WorkSeen seen, long nowMs)
    {
        var held = seen.KeyDown && seen.Beside;
        if (held)
        {
            heldJob = JobOf(seen);
            letGoAtMs = null;
        }
        else if (Held)
        {
            letGoAtMs = nowMs;
        }

        Held = held;
        HoldsOn = false;
    }

    private bool CanGoOn(in WorkSeen seen) =>
        seen.Partner && seen.Beside && !seen.Downed && seen.Connected && JobOf(seen) == heldJob && !JobText.Done(seen.Job);

    // Before the server has told a job it is the silo's.
    private static byte JobOf(in WorkSeen seen) => seen.Job?.Job ?? (byte)JobKind.Breaching;
}

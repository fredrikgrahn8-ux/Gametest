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
    bool Partner, bool Controls, bool KeyDown, bool Beside, bool Downed, bool Connected, JobNow? Job)
{
    /// <summary>
    /// Whether a finger is on a key that works, where that is not the same as <see cref="KeyDown"/>: the key E held at the silo begins the player's own work again by itself, and that is no new press. Null where it is the same.
    /// </summary>
    public bool? FingerDown { get; init; }
}

/// <summary>
/// Whether work is held in this window. With the controls the work key decides. A window of a test match that loses
/// the controls while work is held holds on for the player who left, until it has the controls again or the work can
/// no longer be held: the player is downed or not beside the silo, the connection is gone, another hand keeps the step,
/// or the job that was held is done or another has opened, so the silo's lift never runs on into the lock's repair.
/// Ended, it stays ended. A window that waits for a second hand holds on: the lift needs it to.
/// <para>
/// It exists because docs/ai-handover.md, section 7, says that if playing a sentence alone at one machine is a chore,
/// that is mended before any feature: some sentences need both players to hold F, and only the window with the controls
/// takes keys, so one person could not play them.
/// </para>
/// <para>
/// The engine lets go of every key when a window loses the focus, but not at the moment it says so: on X11 a while
/// after, and on Windows a frame before, when the application is told that it is no longer the active one. There is then
/// a frame in which the key is up and the controls are still here. A person may let go of the key early too. So what is
/// left behind is settled when the controls are handed over (<see cref="HandOver"/>), and not when they have left; and
/// without the controls the key is not read at all. Not thread-safe.
/// </para>
/// </summary>
public sealed class WorkHold
{
    /// <summary>
    /// Back in the window with the key up, work is let go after this many milliseconds. The two windows tell the server
    /// each in its own time, up to a turn or two apart: let go at once, the other window, just left while it waited for
    /// this hand, could still count as holding, and would take the step and do it over.
    /// </summary>
    public const long BackForMs = 250;

    /// <summary>
    /// After a hand-over the controls leave within this many milliseconds, or the key decides again: the other window did
    /// not take them.
    /// </summary>
    public const long LeavesWithinMs = 2_000;

    /// <summary>What the window says while it holds on.</summary>
    public const string Words = "holding F for you: come back to this window to let go";

    // When the controls came back to a window that held on; null once the key has decided.
    private long? backAtMs;

    // When the controls were handed over with work held; null once they have left, or did not.
    private long? handedAtMs;

    // Whether the key was down when it was last read.
    private bool wasDown;

    // The job that was worked when work was last held by the key.
    private byte heldJob;

    /// <summary>Whether work is held: by the key, or for the player who left the window.</summary>
    public bool Held { get; private set; }

    /// <summary>
    /// How many times the work key has gone down here, wherever the player stood. The server takes it with each state
    /// (<see cref="PlayerState.Press"/>) and so knows a new press from a hold that goes on, whatever is lost on the way. To
    /// come back to a window that held on is no press; only the key is.
    /// </summary>
    public int Presses { get; private set; }

    /// <summary>Whether the window holds on for the player who left it.</summary>
    public bool HoldsOn { get; private set; }

    /// <summary>
    /// The player hands the controls to the other window, or the application stops being the active one. What was held at
    /// the last look is what is left behind: the controls leave some frames later, and the key may be up before that.
    /// </summary>
    /// <param name="nowMs">The time, as for <see cref="Look"/>.</param>
    public void HandOver(long nowMs)
    {
        if (Held)
        {
            handedAtMs = nowMs;
        }
    }

    /// <summary>Takes what the window sees in a frame, and decides.</summary>
    /// <param name="seen">What it sees.</param>
    /// <param name="nowMs">The time, in milliseconds; never less than at the look before.</param>
    public void Look(in WorkSeen seen, long nowMs)
    {
        if (!seen.Controls)
        {
            Held = Held && CanGoOn(seen);
            HoldsOn = Held;
            (backAtMs, handedAtMs) = (null, null);
            return;
        }

        var isDown = seen.FingerDown ?? seen.KeyDown;
        if (isDown && !wasDown)
        {
            Presses++;
        }

        wasDown = isDown;
        if (handedAtMs is { } handed)
        {
            HoldsOn = nowMs - handed < LeavesWithinMs && CanGoOn(seen);
            if (HoldsOn)
            {
                return;
            }

            handedAtMs = null;
        }

        if (HoldsOn)
        {
            backAtMs = nowMs;
        }

        HoldsOn = false;
        if (seen.KeyDown && seen.Beside)
        {
            Held = true;
            heldJob = JobOf(seen);
            backAtMs = null;
            return;
        }

        Held = backAtMs is { } back && nowMs - back < BackForMs && CanGoOn(seen);
        if (!Held)
        {
            backAtMs = null;
        }
    }

    private bool CanGoOn(in WorkSeen seen) =>
        seen.Partner && seen.Beside && !seen.Downed && seen.Connected
        && JobOf(seen) == heldJob && !JobText.Done(seen.Job) && seen.Job?.Pause is not ((byte)JobPause.OtherHand or (byte)JobPause.PressAgain);

    // Before the server has told a job it is the silo's.
    private static byte JobOf(in WorkSeen seen) => seen.Job?.Job ?? (byte)JobKind.Breaching;
}

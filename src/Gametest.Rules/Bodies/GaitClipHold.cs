namespace Gametest.Rules.Bodies;

/// <summary>
/// <see cref="Gait.Pick"/> with a hold at the clip switches, for one body: a clip, once playing, is kept until the speed
/// is <see cref="Margin"/> past the switch point on the far side, so a speed that hovers at a switch point does not
/// cross-fade back and forth. Standing is immediate: below <see cref="Gait.IdleBelow"/> the body is idle at once, and
/// from idle the fresh pick plays. A held clip still plays at the rate that carries the speed.
/// </summary>
public sealed class GaitClipHold
{
    /// <summary>How far past a switch point, as a factor, the speed goes before the clip changes.</summary>
    public const double Margin = 1.1;

    private string held = Gait.Idle;

    /// <summary>The clip and rate for this body at <paramref name="shownSpeedMetresPerSecond"/>; remembers the clip.</summary>
    public GaitPick Pick(double shownSpeedMetresPerSecond, double legLengthRatio = 1.0, double sprintStride = 1.0)
    {
        var fresh = Gait.Pick(shownSpeedMetresPerSecond, legLengthRatio, sprintStride);
        if (fresh.Clip != Gait.Idle && held != Gait.Idle && Holds(held, shownSpeedMetresPerSecond / legLengthRatio))
        {
            return Gait.Play(held, shownSpeedMetresPerSecond, legLengthRatio, sprintStride);
        }

        held = fresh.Clip;
        return fresh;
    }

    /// <summary>Whether <paramref name="clip"/> is kept at <paramref name="n"/>, the speed at leg-length ratio 1.</summary>
    private static bool Holds(string clip, double n) => clip switch
    {
        Gait.Walk => n < Gait.WalkToJog * Margin,
        Gait.Jog => n >= Gait.WalkToJog / Margin && n < Gait.JogToSprint * Margin,
        _ => n >= Gait.JogToSprint / Margin,
    };
}

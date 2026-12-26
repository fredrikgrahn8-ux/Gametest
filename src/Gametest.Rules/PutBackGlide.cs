using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The client's side of a <see cref="PutBack"/>: the own body glides from where it stands to the put-back state over
/// <see cref="GlideMs"/>, and the next states are sent from there. The client's turn counter is not touched. Of
/// several put-backs the newest by <see cref="PutBack.Turn"/> wins: one older than a put-back already taken is
/// ignored (two servers may each send one during a hand-over), and one of the same turn is taken again, because the
/// server repeats it when the first step from the put-back state is refused too. Farther than
/// <see cref="Interpolator.NewPlaceCm"/> is a new place, as when one wakes in the outpost, and no glide: the body is
/// there at the next look. Not thread-safe.
/// </summary>
public sealed class PutBackGlide
{
    /// <summary>How long the glide back takes, in milliseconds.</summary>
    public const long GlideMs = 150;

    private uint? takenTurn;
    private long startedAtMs;
    private double fromXCm;
    private double fromZCm;

    /// <summary>The state glided to; null when no glide is under way.</summary>
    public State? Target { get; private set; }

    /// <summary>
    /// Takes <paramref name="back"/> at <paramref name="nowMs"/>, with the body at (<paramref name="xCm"/>,
    /// <paramref name="zCm"/>): true when the glide starts, false when the put-back is older than one already taken.
    /// </summary>
    public bool Take(PutBack back, double xCm, double zCm, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(back);
        if (takenTurn is { } taken && back.Turn < taken)
        {
            return false;
        }

        takenTurn = back.Turn;
        Target = back.State;
        startedAtMs = nowMs;
        fromXCm = xCm;
        fromZCm = zCm;
        return true;
    }

    /// <summary>
    /// Where the body is at <paramref name="nowMs"/> while a glide is under way, in centimetres, and whether the glide
    /// has ended there (then the place is the put-back state's own, and the glide is over); null when none is.
    /// </summary>
    public GlidePlace? At(long nowMs)
    {
        if (Target is not { } target)
        {
            return null;
        }

        var share = Math.Clamp((nowMs - startedAtMs) / (double)GlideMs, 0.0, 1.0);
        if (nowMs - startedAtMs >= GlideMs || Cell.DistanceCm(new State((int)fromXCm, (int)fromZCm, 0), target) > Interpolator.NewPlaceCm)
        {
            Target = null;
            return new GlidePlace(target.XCm, target.ZCm, Done: true);
        }

        return new GlidePlace(
            fromXCm + ((target.XCm - fromXCm) * share),
            fromZCm + ((target.ZCm - fromZCm) * share),
            Done: false);
    }
}

/// <summary>A place on a glide back, in centimetres; <paramref name="Done"/> when it is the put-back state itself.</summary>
public readonly record struct GlidePlace(double XCm, double ZCm, bool Done);

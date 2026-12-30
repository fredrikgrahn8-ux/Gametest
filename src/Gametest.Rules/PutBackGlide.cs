using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The client's side of a <see cref="PutBack"/>: the own body glides from where it stands to the put-back state over
/// <see cref="GlideMs"/>, and the next states are sent from there. The client's turn counter is not touched. Of
/// several put-backs the newest by <see cref="PutBack.Turn"/> wins: one older than a put-back already taken is
/// ignored (two servers may each send one during a hand-over), and one of the same turn is taken again, because the
/// server repeats it when the first step from the put-back state is refused too, at once or, for one who can only walk, after a while. Farther than
/// <see cref="Interpolator.NewPlaceCm"/> is a new place, as when one wakes in the outpost, and no glide: the body is
/// there at the next look. So is a nearer one when whoever takes the put-back says so, as when one stands up where one practises.
/// Not thread-safe.
/// </summary>
public sealed class PutBackGlide
{
    /// <summary>How long the glide back takes, in milliseconds.</summary>
    public const long GlideMs = 150;

    private uint? takenTurn;
    private long startedAtMs;
    private double fromXCm;
    private double fromZCm;
    private bool isNew;
    private (State Place, uint FromTurn, long UntilMs)? stood;

    /// <summary>The state glided to; null when no glide is under way.</summary>
    public State? Target { get; private set; }

    /// <summary>
    /// Whether <paramref name="back"/> is older than one already taken, so that <see cref="Take"/> would ignore it. So is, for
    /// <see cref="TrialFacts.PlaceMs"/> after a new place was taken, one to that place for a state that was sent before it: the server
    /// answers each of those that was on its way, and the body has been there since.
    /// </summary>
    /// <param name="back">The put-back.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public bool IsOld(PutBack back, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(back);
        return (takenTurn is { } taken && back.Turn < taken)
            || (stood is { } there && back.State == there.Place && back.Turn < there.FromTurn && nowMs <= there.UntilMs);
    }

    /// <summary>
    /// Takes <paramref name="back"/> at <paramref name="nowMs"/>, with the body at (<paramref name="xCm"/>,
    /// <paramref name="zCm"/>): true when the glide starts, false when the put-back is older than one already taken. With
    /// <paramref name="isNewPlace"/> there is no glide, however near it is; nor is there one for a put-back that comes before the body is
    /// in that place, for it would be from where the body was. <paramref name="nextTurn"/> is the client turn of the next state sent,
    /// the first from a new place (<see cref="IsOld"/>).
    /// </summary>
    public bool Take(PutBack back, double xCm, double zCm, long nowMs, bool isNewPlace = false, uint nextTurn = 0)
    {
        if (IsOld(back, nowMs))
        {
            return false;
        }

        stood = isNewPlace ? (back.State, nextTurn, nowMs + TrialFacts.PlaceMs) : stood;
        isNew = isNewPlace || (isNew && Target is not null);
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
        if (isNew || nowMs - startedAtMs >= GlideMs || Cell.DistanceCm(new State((int)fromXCm, (int)fromZCm, 0), target) > Interpolator.NewPlaceCm)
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

using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// The arithmetic of holding a weapon, in metres and radians: where a wrist is when the palm lies on a point, how far the
/// chest turns for the arm that supports it to reach, and where the head goes for the eye to come behind the sight.
/// </summary>
public static class WeaponHold
{
    // How finely the chest's turn is looked for.
    private const double TurnStep = 0.0175;

    /// <summary>
    /// The wrist of a hand whose palm's middle is at <paramref name="point"/>.
    /// </summary>
    /// <param name="point">The point held.</param>
    /// <param name="fingers">Where the hand points, from the wrist to the fingers.</param>
    /// <param name="palm">Where the palm faces.</param>
    /// <param name="middle">The palm's middle in the hand's own directions, from the wrist.</param>
    public static Limb Wrist(Vector3 point, Vector3 fingers, Vector3 palm, Vector3 middle)
    {
        var hand = Limb.Facing(Vector3.Zero, palm, fingers);
        return hand with { At = point - hand.Turned(middle) };
    }

    /// <summary>
    /// The least turn, from <paramref name="from"/> up to <paramref name="to"/>, at which <paramref name="stretch"/>, the
    /// distance from the shoulder to the wrist, is no more than <paramref name="arm"/>. When none is, the turn that comes
    /// nearest.
    /// </summary>
    public static double LeastTurn(Func<double, double> stretch, double arm, double from, double to)
    {
        ArgumentNullException.ThrowIfNull(stretch);
        var (best, least) = (from, double.PositiveInfinity);
        for (var turn = from; turn <= to; turn += TurnStep)
        {
            var needed = stretch(turn);
            if (needed <= arm)
            {
                return turn;
            }

            if (needed < least)
            {
                (best, least) = (turn, needed);
            }
        }

        return best;
    }

    /// <summary>
    /// Where the head's joint goes for the eye to be on the sight's line. The neck bends as it must round
    /// <paramref name="neck"/> and is between <paramref name="shortest"/> and <paramref name="longest"/>; where the line
    /// allows it the head is as far forward as that lets it, but the eye never nearer the sight than
    /// <paramref name="sight"/>. Where the line is out of reach the head is as near it as can be.
    /// </summary>
    /// <param name="neck">The neck's lower end.</param>
    /// <param name="shortest">The neck's length.</param>
    /// <param name="longest">The neck's length when stretched.</param>
    /// <param name="sight">The foremost point of the line for the eye.</param>
    /// <param name="aim">Where the line goes, a unit vector.</param>
    /// <param name="eye">The eye from the head's joint, with the head turned as it will be.</param>
    public static Vector3 HeadBehindSight(Vector3 neck, float shortest, float longest, Vector3 sight, Vector3 aim, Vector3 eye)
    {
        // The line that the head's joint is on when the eye is on the sight's.
        var foremost = sight - eye;
        var nearest = foremost + (Math.Min(Vector3.Dot(neck - foremost, aim), 0) * aim);
        var apart = Vector3.Distance(neck, nearest);
        if (apart >= longest)
        {
            return neck + (longest / apart * (nearest - neck));
        }

        var forward = Math.Min(MathF.Sqrt((longest * longest) - (apart * apart)), Vector3.Dot(foremost - nearest, aim));
        // Nearer the neck than the neck is long, the head goes back along the line instead.
        return forward * forward + (apart * apart) >= shortest * shortest || apart >= shortest
            ? nearest + (forward * aim)
            : nearest - (MathF.Sqrt((shortest * shortest) - (apart * apart)) * aim);
    }
}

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
    /// Where the elbow points, from the line between the shoulder and the wrist, a unit vector: as near
    /// <paramref name="wish"/> as the wrist bears. The elbow goes round toward where the forearm runs on into the hand, for
    /// a hand bends only so far, but leaves the wish more unwillingly the farther it goes.
    /// </summary>
    /// <param name="shoulder">The upper arm's joint.</param>
    /// <param name="wrist">The wrist.</param>
    /// <param name="upper">The upper arm's length.</param>
    /// <param name="fore">The forearm's length.</param>
    /// <param name="wish">Where the elbow would point if the hand did not matter.</param>
    /// <param name="fingers">Where the hand points, a unit vector.</param>
    public static Vector3 Elbow(Vector3 shoulder, Vector3 wrist, float upper, float fore, Vector3 wish, Vector3 fingers)
    {
        const int steps = 24;
        const float farthest = 1.1f;
        const float unwilling = 1f;
        var line = Limb.Direction(wrist - shoulder, Vector3.UnitZ);
        var first = Limb.Across(wish, line);
        var apart = Math.Clamp(Vector3.Distance(shoulder, wrist), 1e-3f, upper + fore);
        var along = ((apart * apart) + (upper * upper) - (fore * fore)) / (2 * apart);
        var aside = MathF.Sqrt(Math.Max((upper * upper) - (along * along), 0));
        var (best, least) = (first, float.PositiveInfinity);
        for (var i = -steps; i <= steps; i++)
        {
            var gone = farthest * i / steps;
            var points = Vector3.Transform(first, Quaternion.CreateFromAxisAngle(line, gone));
            var forearm = Limb.Direction(wrist - (shoulder + (along * line) + (aside * points)), line);
            var bent = MathF.Acos(Math.Clamp(Vector3.Dot(forearm, fingers), -1, 1));
            var cost = (bent * bent) + (unwilling * unwilling * gone * gone);
            if (cost < least)
            {
                (best, least) = (points, cost);
            }
        }

        return best;
    }

    /// <summary>
    /// So much farther forward along the sight's line the head goes at the most, for each millimetre that the line comes nearer the neck. How far a neck reaches along a line grows without bounds just where it begins to reach it: 2 mm of the chest
    /// would be 20 of the head. It is so near the edge only, from 85 hundredths of the neck's length when stretched; nearer the neck, as when one stands and aims, nothing is changed. The chest that comes nearer goes back along the line as well, and with
    /// about so much the two make up for each other.
    /// </summary>
    public const float GivesAtTheEdge = 3.5f;

    /// <summary>
    /// Where the head's joint goes for the eye to be on the sight's line. The neck bends as it must round
    /// <paramref name="neck"/> and is between <paramref name="shortest"/> and <paramref name="longest"/>; where the line
    /// allows it the head is as far forward as that lets it, but the eye never nearer the sight than
    /// <paramref name="sight"/>. Where the line is only just within reach the head is not quite so far forward: a neck that
    /// was always drawn out as far as it goes would have it leap for the least that the chest moves
    /// (<see cref="GivesAtTheEdge"/>). Where the line is out of reach the head is as near it as can be.
    /// </summary>
    /// <param name="neck">The neck's lower end.</param>
    /// <param name="shortest">The neck's length.</param>
    /// <param name="longest">The neck's length when stretched.</param>
    /// <param name="sight">The foremost point of the line for the eye.</param>
    /// <param name="aim">Where the line goes, a unit vector.</param>
    /// <param name="eye">The eye from the head's joint, with the head turned as it will be.</param>
    public static Vector3 HeadBehindSight(Vector3 neck, float shortest, float longest, Vector3 sight, Vector3 aim, Vector3 eye)
    {
        // The line that the head's joint is on when the eye is on the sight's, and how far along it is nearest the neck.
        var foremost = sight - eye;
        var beside = Vector3.Dot(neck - foremost, aim);
        var apart = Vector3.Distance(neck, foremost + (beside * aim));
        var along = Math.Min(beside + Math.Min(Reach(longest, apart), GivesAtTheEdge * Math.Max(longest - apart, 0)), 0);
        var head = foremost + (along * aim);
        var away = Vector3.Distance(neck, head);
        if (away > longest)
        {
            return neck + (longest / away * (head - neck));
        }

        // Nearer the neck than the neck is long, the head goes back along the line instead.
        return away >= shortest ? head : foremost + ((beside - Reach(shortest, apart)) * aim);

        // How far along the line a neck so long comes to either side.
        static float Reach(float length, float apart) => MathF.Sqrt(Math.Max((length * length) - (apart * apart), 0));
    }
}

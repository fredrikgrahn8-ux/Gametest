using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// How a stiff collar and the gaiter inside it give way when the head comes down and forward to a weapon's sight. The neck is then turned some 60 to 75 degrees and drawn out, and the head is about 12 cm from where the collar was cut to
/// stand round it. If they only bent with the neck, the collar would stand beside the head as an empty funnel, and the gaiter's foot would stand up out of it at the nape. So the head pushes the collar's upper edge along, and the feet of
/// both stay on the shoulders. Chosen by eye.
/// </summary>
public static class CollarBend
{
    /// <summary>How much of a collar's upper edge hangs on the collar's own bone, as <c>tools/suits/suit_hunter.py</c> hangs it; the rest is the chest's, and at its foot all is.</summary>
    public const float OnBone = 0.32f;

    /// <summary>So much of the head's way the collar's upper edge goes. With less than half it stands up beside the head still, and with all of it it is gone under the yoke.</summary>
    public const float Follows = 0.6f;

    /// <summary>So much of the head's way the gaiter goes where it hangs on its own bone.</summary>
    public const float GaiterFollows = 0.25f;

    /// <summary>And so much of the neck's turn it takes: with all of it, its foot at the nape is turned up.</summary>
    public const float GaiterTurns = 0.35f;

    /// <summary>How far the collar's bone goes from where it stands with the chest: farther than the edge, which hangs on it only in part.</summary>
    /// <param name="head">How far the head's joint has gone from where it is at rest, as the chest sees it.</param>
    public static Vector3 Moves(Vector3 head) => head * (Follows / OnBone);
}

using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// How far along the sight's line the head of who aims is, from picture to picture. <see cref="WeaponHold.HeadBehindSight"/> says where the neck would have it, and that comes and goes fast: the line comes into the neck's reach while the weapon comes up, goes out of it when it
/// goes down, and with each step the chest brings it a little nearer. A head does not leap after that, it glides. Only along the line, so the eye is as near the sight's line as it was; the neck is drawn out a little more meanwhile.
/// </summary>
public sealed class HeadAlongSight
{
    /// <summary>How fast the head goes to where the neck would have it: in a tenth of a second some four fifths of the way. Slower, it still comes on when the weapon has long been at the eye; faster, it leaps.</summary>
    public const double PullASecond = 16;

    private float? along;

    /// <summary>Where the head's joint is in this picture. The first time it is where it is asked to be.</summary>
    /// <param name="asked">Where the neck would have it.</param>
    /// <param name="foremost">Where it is when the eye is as near the sight as it may be.</param>
    /// <param name="aim">Where the line goes, a unit vector.</param>
    /// <param name="seconds">Since the picture before.</param>
    public Vector3 Go(Vector3 asked, Vector3 foremost, Vector3 aim, double seconds)
    {
        var asks = Vector3.Dot(asked - foremost, aim);
        var goes = along is { } was ? was + ((asks - was) * (float)(1 - Math.Exp(-PullASecond * seconds))) : asks;
        along = goes;
        return asked + ((goes - asks) * aim);
    }

    /// <summary>The weapon is not at the eye at all: the next time is a first time.</summary>
    public void LetGo() => along = null;
}

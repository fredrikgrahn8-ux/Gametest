namespace Gametest.Rules.Bodies;

/// <summary>
/// How far the trunk leans into a change of speed or of way: forward when one starts, back when one stops, inward in a curve and to the new side when one changes to it. It is one rule for all four: what is ahead of the speed that was, one leans toward.
/// Who goes on as he went leans by it not at all; what he leans for his pace is <see cref="PersonBearing.Lean"/>'s.
/// </summary>
/// <remarks>It is only what is drawn: where one is and how fast one goes is the rules'.</remarks>
public sealed class BodyLean
{
    /// <summary>So many degrees for each metre a second that the speed is ahead of itself as it was.</summary>
    public const double PerMetre = 2.2;

    /// <summary>How long the speed as it was is behind, in seconds: about so long a start lasts.</summary>
    public const double LagSeconds = 0.35;

    /// <summary>How soon the trunk comes there, a second: nine tenths of the way in about a fifth of one.</summary>
    public const double ComesASecond = 12;

    /// <summary>So far one leans at the most, in degrees.</summary>
    public const double Most = 7;

    /// <summary>The same of who aims: the sight stays before the eye.</summary>
    public const double MostAiming = 3;

    // In the world, the east and the north: whoever turns leans the same way as before until the lean has changed.
    private (double East, double North) was;
    private (double East, double North) leans;
    private double facesRadians;
    private bool isNew;

    /// <summary>How far one leans the way one faces, in degrees; less than nought is back.</summary>
    public double Ahead => (leans.East * Math.Sin(facesRadians)) + (leans.North * Math.Cos(facesRadians));

    /// <summary>How far one leans to the right of where one faces, in degrees.</summary>
    public double Right => (leans.East * Math.Cos(facesRadians)) - (leans.North * Math.Sin(facesRadians));

    /// <summary>One moment more.</summary>
    /// <param name="speedMetresPerSecond">The speed shown.</param>
    /// <param name="bearing">Which way one goes, in degrees to the right of north; of no account to who stands.</param>
    /// <param name="faces">Which way one faces, counted the same.</param>
    /// <param name="seconds">The time since the last.</param>
    /// <param name="aims">Whether the weapon is at the eye.</param>
    public void Go(double speedMetresPerSecond, double bearing, double faces, double seconds, bool aims = false)
    {
        var time = Math.Max(seconds, 0);
        var to = bearing * Math.PI / 180;
        var goes = (East: speedMetresPerSecond * Math.Sin(to), North: speedMetresPerSecond * Math.Cos(to));
        was = isNew ? goes : Toward(was, goes, time / LagSeconds);
        isNew = false;
        facesRadians = faces * Math.PI / 180;

        var push = (East: PerMetre * (goes.East - was.East), North: PerMetre * (goes.North - was.North));
        var most = aims ? MostAiming : Most;
        var size = Math.Sqrt((push.East * push.East) + (push.North * push.North));
        // The push is held and not the lean itself, so that nothing snaps when the most becomes another.
        leans = Toward(leans, size > most ? (push.East * most / size, push.North * most / size) : push, time * ComesASecond);
    }

    /// <summary>No lean, at once, and the next speed is taken as it is: for who comes to be seen or is put somewhere else, which is no start.</summary>
    public void Stand() => (leans, isNew) = ((0, 0), true);

    /// <summary>Nothing pushes any more, and what is left of the lean goes away as it came; the next speed is taken as it is. For who does something else than going.</summary>
    /// <param name="seconds">The time since the last.</param>
    public void Rest(double seconds) => (leans, isNew) = (Toward(leans, (0, 0), Math.Max(seconds, 0) * ComesASecond), true);

    private static (double East, double North) Toward((double East, double North) from, (double East, double North) to, double times)
    {
        var part = 1 - Math.Exp(-times);
        return (from.East + ((to.East - from.East) * part), from.North + ((to.North - from.North) * part));
    }
}

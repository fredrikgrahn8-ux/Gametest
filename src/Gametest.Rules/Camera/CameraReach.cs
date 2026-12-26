namespace Gametest.Rules.Camera;

/// <summary>
/// How much of its way back from the player the camera has when something stands behind them. Past what comes between it comes in within a tenth of a second, however far that is and however few pictures there are, so that nobody sees a wall from its other side for longer;
/// but not all at once, so that it is no jump. Where it would else stand in something it comes in at once.
/// It goes out again gently.
/// </summary>
public sealed class CameraReach
{
    /// <summary>So far in front of what is in the way the camera stops, in metres.</summary>
    public const double KeepsMetres = 0.25;

    /// <summary>How fast it goes out again, in metres a second.</summary>
    public const double OutMetresPerSecond = 4;

    /// <summary>In so long, in seconds, it has come in past what is between.</summary>
    public const double InSeconds = 0.1;

    /// <summary>So short a way, in metres, it comes in in one picture.</summary>
    public const double AtOnceMetres = 0.3;

    // It goes past what it cannot stand in with steps of this, in metres.
    private const double Past = 0.05;

    private double? last;
    private double left = InSeconds;

    /// <summary>How far from the head it is now.</summary>
    /// <param name="wanted">How far it would be with nothing in the way, in metres.</param>
    /// <param name="free">How far it can go, in metres.</param>
    /// <param name="mayStand">Whether it stands clear of everything so far from the head.</param>
    /// <param name="seconds">How long the picture took.</param>
    /// <returns>The distance in metres; it is <paramref name="wanted"/> itself while nothing is or was in the way.</returns>
    public double Of(double wanted, double free, Func<double, bool> mayStand, double seconds)
    {
        ArgumentNullException.ThrowIfNull(mayStand);
        var room = Math.Min(wanted, free);
        // What the wheel does it does at once.
        var was = Math.Min(last ?? room, wanted);
        var now = room < was ? In(was, room, mayStand, seconds) : Out(was, room, mayStand, seconds);
        left = now > room ? left - seconds : InSeconds;
        last = now < wanted ? now : double.PositiveInfinity;
        return now;
    }

    // An even share of the way for each picture of the time that is left.
    private double In(double was, double room, Func<double, bool> mayStand, double seconds)
    {
        var now = left <= seconds ? room : was - Math.Max(AtOnceMetres, (was - room) * seconds / left);
        return now > room && mayStand(now) ? now : room;
    }

    private static double Out(double was, double room, Func<double, bool> mayStand, double seconds)
    {
        var now = was + (OutMetresPerSecond * seconds);
        while (now < room && !mayStand(now))
        {
            now += Past;
        }

        return Math.Min(now, room);
    }
}

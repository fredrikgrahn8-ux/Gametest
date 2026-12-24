namespace Gametest.Rules.Camera;

/// <summary>
/// How much of its way back from the player the camera has when something stands behind them. What comes between it takes about a tenth of a second to come in past, so that nobody sees a jump; where it would else stand in something it comes in at once.
/// It goes out again gently.
/// </summary>
public sealed class CameraReach
{
    /// <summary>So far in front of what is in the way the camera stops, in metres.</summary>
    public const double KeepsMetres = 0.25;

    /// <summary>How fast it goes out again, in metres a second.</summary>
    public const double OutMetresPerSecond = 4;

    /// <summary>How fast it comes in past what is between, in metres a second.</summary>
    public const double InMetresPerSecond = 40;

    /// <summary>But no farther than this in one picture, in metres, however few there are.</summary>
    public const double MostInAPicture = 0.3;

    // With so few pictures, in seconds between them, nothing is smooth.
    private const double Coarse = 0.1;

    // It goes past what it cannot stand in with steps of this, in metres.
    private const double Past = 0.05;

    private double? last;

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
        last = now < wanted ? now : double.PositiveInfinity;
        return now;
    }

    private static double In(double was, double room, Func<double, bool> mayStand, double seconds)
    {
        var now = was - (seconds >= Coarse ? was : Math.Min(MostInAPicture, InMetresPerSecond * seconds));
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

namespace Gametest.Rules.Camera;

/// <summary>
/// How much of its way back from the player the camera has when something stands behind them: it comes in at once, so that it is never behind a wall or over a roof, and goes out again gently.
/// </summary>
public sealed class CameraReach
{
    /// <summary>So far in front of what is in the way the camera stops, in metres.</summary>
    public const double KeepsMetres = 0.25;

    /// <summary>How fast it goes out again, in metres a second.</summary>
    public const double OutMetresPerSecond = 4;

    private double? at;

    /// <summary>How far from the head it is now.</summary>
    /// <param name="wanted">How far it would be with nothing in the way, in metres.</param>
    /// <param name="free">How far it can go, in metres.</param>
    /// <param name="seconds">How long the picture took.</param>
    /// <returns>The distance in metres; it is <paramref name="wanted"/> itself while nothing is or was in the way.</returns>
    public double Of(double wanted, double free, double seconds)
    {
        var room = Math.Min(wanted, free);
        if (at is not { } was || room <= was)
        {
            at = room < wanted ? room : null;
            return room;
        }

        var now = was + (OutMetresPerSecond * seconds);
        at = now < room ? now : room < wanted ? room : null;
        return Math.Min(now, room);
    }
}

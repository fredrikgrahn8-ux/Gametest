namespace Gametest.Rules.Bodies;

/// <summary>Which two clips to blend, how much of the second, and how fast to play the blend.</summary>
/// <param name="ClipA">The first clip. Equal to <paramref name="ClipB"/> when one clip plays alone.</param>
/// <param name="ClipB">The second clip.</param>
/// <param name="Blend">The weight of <paramref name="ClipB"/>, 0 to 1; the weight of <paramref name="ClipA"/> is one minus it.</param>
/// <param name="PlayRate">The time scale of the blend; 1 plays the clips as authored.</param>
public readonly record struct GaitPick(string ClipA, string ClipB, double Blend, double PlayRate);

/// <summary>
/// Picks the movement and its pace from the speed shown, so the feet do not slide.
/// <para>
/// The no-sliding identity: for every shown speed above <see cref="IdleBelow"/> up to the sprint cap,
/// <c>PlayRate * NaturalSpeed(pick, ratio) = shown speed</c>, where for a blend of A and B with weight w the blended
/// natural speed is <c>(1 - w) * vA + w * vB</c>, times the leg-length ratio. Inside a blend between two clips the
/// rate is therefore 1 and the speed is carried by the weight; a single clip playing alone is sped up or slowed down.
/// Between idle and the walk's natural speed the walk plays alone at <c>shown / walk speed</c> (no idle blend), and
/// above the sprint's natural speed the sprint plays alone, up to <see cref="MaxSprintRate"/> times as fast.
/// </para>
/// </summary>
public static class Gait
{
    public const string Idle = "Idle_Loop";
    public const string Walk = "Walk_Loop";
    public const string Jog = "Jog_Fwd_Loop";
    public const string Sprint = "Sprint_Loop";

    // Natural speeds, in metres per second: the horizontal travel of the root joint over one loop divided by the loop
    // length, measured in UAL1_Standard_RM.glb (Quaternius Universal Animation Library, root motion) by
    // tools/quaternius/extract.gd. Idle_Loop: 0. Walk_Loop: 1.3 m in 1.3333 s. Jog_Fwd_Loop: 5.0 m in 0.9333 s.
    // Sprint_Loop: 5.5 m in 0.6667 s.
    public const double IdleSpeed = 0;
    public const double WalkSpeed = 1.3 / (4.0 / 3.0);
    public const double JogSpeed = 5.0 / (28.0 / 30.0);
    public const double SprintSpeed = 5.5 / (2.0 / 3.0);

    /// <summary>Below this shown speed (metres per second) the body stands.</summary>
    public const double IdleBelow = 0.2;

    /// <summary>The fastest the sprint plays relative to its authored pace.</summary>
    public const double MaxSprintRate = 1.5;

    /// <summary>The fastest speed shown, in metres per second: the run speed, 8, times 1.25.</summary>
    public const double MaxShownSpeed = 10;

    /// <summary>The time constant of the smoothing of the shown speed, in seconds.</summary>
    public const double SmoothingSeconds = 0.15;

    private const double AloneWithin = 1e-9;

    /// <summary>
    /// The clips, weight and play rate for a body moving at <paramref name="shownSpeedMetresPerSecond"/>. A longer leg
    /// (<paramref name="legLengthRatio"/> above 1) makes a longer stride, so the clips' natural speeds scale with it:
    /// the blend is chosen at <c>shown / ratio</c> and the rate follows.
    /// </summary>
    public static GaitPick Pick(double shownSpeedMetresPerSecond, double legLengthRatio = 1.0)
    {
        if (shownSpeedMetresPerSecond < IdleBelow)
        {
            return new GaitPick(Idle, Idle, 0, 1);
        }

        var n = shownSpeedMetresPerSecond / legLengthRatio;
        if (n <= WalkSpeed)
        {
            return new GaitPick(Walk, Walk, 0, n / WalkSpeed);
        }

        if (n < JogSpeed)
        {
            return Blend(Walk, WalkSpeed, Jog, JogSpeed, n);
        }

        if (n < SprintSpeed)
        {
            return Blend(Jog, JogSpeed, Sprint, SprintSpeed, n);
        }

        return new GaitPick(Sprint, Sprint, 0, Math.Min(n / SprintSpeed, MaxSprintRate));
    }

    /// <summary>
    /// The speed, in metres per second, that the pick's clips cover at play rate 1 for a body of the given leg-length
    /// ratio: <c>ratio * ((1 - w) * vA + w * vB)</c>.
    /// </summary>
    public static double NaturalSpeed(GaitPick pick, double legLengthRatio = 1.0) =>
        legLengthRatio * (((1 - pick.Blend) * ClipSpeed(pick.ClipA)) + (pick.Blend * ClipSpeed(pick.ClipB)));

    /// <summary>
    /// One step of the smoothing of the shown speed: moves <paramref name="previousShown"/> toward
    /// <paramref name="rawSpeed"/> with a time constant of <see cref="SmoothingSeconds"/> over
    /// <paramref name="dtSeconds"/>, and caps the result at <see cref="MaxShownSpeed"/>.
    /// </summary>
    public static double ShownSpeed(double previousShown, double rawSpeed, double dtSeconds)
    {
        var raw = Math.Clamp(rawSpeed, 0, MaxShownSpeed);
        var alpha = 1 - Math.Exp(-Math.Max(dtSeconds, 0) / SmoothingSeconds);
        return Math.Clamp(previousShown + ((raw - previousShown) * alpha), 0, MaxShownSpeed);
    }

    private static GaitPick Blend(string a, double va, string b, double vb, double n)
    {
        var w = (n - va) / (vb - va);
        // At a clip's own natural speed it plays alone, not as a blend with weight zero.
        return w < AloneWithin ? new GaitPick(a, a, 0, 1) : new GaitPick(a, b, w, 1);
    }

    private static double ClipSpeed(string clip) => clip switch
    {
        Walk => WalkSpeed,
        Jog => JogSpeed,
        Sprint => SprintSpeed,
        _ => IdleSpeed,
    };
}

/// <summary>
/// Reads the shown speed of one other player from the positions it is seen at. Feed it the positions the
/// interpolator shows (time in milliseconds, x and z in metres); read <see cref="Shown"/> each frame.
/// </summary>
public sealed class GaitTracker
{
    /// <summary>With no new position for longer than this many milliseconds the body is taken to have stopped.</summary>
    public const long StallMs = 500;

    private long _lastMs;
    private double _lastX;
    private double _lastZ;
    private double _shown;
    private bool _seen;

    /// <summary>Takes a position seen at <paramref name="timeMs"/>. A time not after the previous one is ignored.</summary>
    public void Observe(long timeMs, double x, double z)
    {
        if (_seen && timeMs <= _lastMs)
        {
            return;
        }

        if (_seen)
        {
            var dt = (timeMs - _lastMs) / 1000.0;
            var raw = Math.Sqrt(((x - _lastX) * (x - _lastX)) + ((z - _lastZ) * (z - _lastZ))) / dt;
            _shown = Gait.ShownSpeed(_shown, raw, dt);
        }

        _seen = true;
        _lastMs = timeMs;
        _lastX = x;
        _lastZ = z;
    }

    /// <summary>The smoothed, capped speed in metres per second at <paramref name="nowMs"/>; 0 once the positions stop.</summary>
    public double Shown(long nowMs) => !_seen || nowMs - _lastMs > StallMs ? 0 : _shown;
}

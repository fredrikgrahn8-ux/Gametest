namespace Gametest.Rules.Bodies;

/// <summary>How a body goes: what its legs are told, all at once.</summary>
/// <param name="Speed">The speed shown, in metres a second.</param>
/// <param name="Strolls">Whether its slow steps are the calm walk's (<see cref="Gait.AsSaid"/>).</param>
/// <param name="Way">Which way it goes, in degrees to the right of where it faces (<see cref="LegsTurn"/>).</param>
/// <param name="IsShouldered">Whether the weapon's butt is in the shoulder.</param>
/// <param name="Aims">Whether the weapon is at the eye: the chest then follows the legs least (<see cref="ChestShare"/>).</param>
public readonly record struct Going(double Speed, bool Strolls, double Way = 0, bool IsShouldered = false, bool Aims = false);

/// <summary>Which clip plays and how fast.</summary>
/// <param name="Clip">The one clip that plays.</param>
/// <param name="PlayRate">Its time scale; 1 plays it as authored, and less than nothing plays it backward.</param>
public readonly record struct GaitPick(string Clip, double PlayRate);

/// <summary>
/// Picks the movement and its pace from the speed shown, so the feet do not slide.
/// <para>
/// One clip plays at a time. Two loops of different lengths blended together plant their feet at different moments,
/// so a blend slides the planted foot even when its average speed is right; one clip at the right rate does not.
/// Above <see cref="IdleBelow"/> the clip is the one whose natural speed times the leg-length ratio is nearest the shown
/// speed in ratio, so the switch between two neighbouring clips is at the geometric mean of their scaled natural speeds.
/// The no-sliding identity: <c>PlayRate * NaturalSpeed(pick, ratio) = shown speed</c>, except that the sprint plays
/// at most <see cref="MaxSprintRate"/> times as fast as authored.
/// </para>
/// </summary>
public static class Gait
{
    public const string Idle = "Idle_Loop";
    public const string Walk = "Walk_Loop";
    public const string Jog = "Jog_Fwd_Loop";

    /// <summary>The calm walk of one who says that it strolls (<see cref="AsSaid"/>): of the two people alone, in <c>client/people/moves.res</c>.</summary>
    public const string Stroll = "Stroll";
    public const string Sprint = "Sprint_Loop";

    /// <summary>The jog and the run of the two people (<see cref="OfPeople"/>), in <c>client/people/moves.res</c>.</summary>
    public const string Trot = "Trot";
    public const string Run = "Run";

    // Natural speeds, in metres per second: the speed at which the clip's planted foot stands still. Measured on
    // 19 December 2026 with the body check's own machinery (client/BodyCheck.cs: the placeholder body at rest
    // proportions, its own tree, steps of 1/240 s): each clip played at rate 1 while the body was moved at a trial
    // speed, the trial speed scanned in steps of 0.05 % of the clip's speed (0.25 % for the sprint), and the speed kept
    // that gives the least drift, the worse of the two feet.
    // - Walk and jog: planted means flat (FootDrift: ankle and toes both low), the drift the ankle's. Least drift: walk
    //   0.69 cm, jog 0.80 cm.
    // - Sprint: planted means the toes low, the drift the toes'. A sprinting foot lands on its toes and its heel barely
    //   comes down, so the flat definition catches only a moment of each step, and the two feet disagree under it: the
    //   left is stillest at 6.435 m/s, the right at about 8.6 m/s. Read from the toes, both feet are stillest together at
    //   8.69 m/s (2.44 cm and 2.41 cm); with steps of 1/960 s, at about 8.55 m/s. 6.435 m/s, the flat-foot figure used
    //   before, slid the left foot 4.5 cm at the match's run speed.
    // - Stroll (24 December 2026): the two people's own legs at 1.7 m/s, the clip's speed scanned in steps of 0.1 % and planted
    //   means flat; the mean of the man's and the woman's, 1.165 and 1.160 m/s.
    // - Trot and run (26 December 2026): the two people's own legs at 5 and 8 m/s, the clip's speed scanned in steps of 0.1 %. While the whole foot
    //   is down it stands stillest at 4.62 and 7.7 m/s, and its toes, which stay longer, at 4.72 to 4.76 and 7.44 to 7.59: 4.65 and 7.7 are between or by the foot.
    // The root's travel in UAL1_Standard_RM.glb, used first, is not the planted foot's speed: 1.3 m in 1.3333 s
    // (0.975 m/s) for the walk, 5.0 m in 0.9333 s (5.357 m/s) for the jog, 5.5 m in 0.6667 s (8.25 m/s) for the sprint.
    public const double IdleSpeed = 0;
    public const double WalkSpeed = 1.006;
    public const double JogSpeed = 5.968;
    public const double StrollSpeed = 1.163;
    public const double SprintSpeed = 8.69;
    public const double TrotSpeed = 4.65;
    public const double RunSpeed = 7.7;

    /// <summary>Below this shown speed (metres per second) the body stands.</summary>
    public const double IdleBelow = 0.2;

    /// <summary>The fastest the sprint plays relative to its authored pace.</summary>
    public const double MaxSprintRate = 1.5;

    /// <summary>The fastest speed shown, in metres per second: the run speed, 8, times 1.25.</summary>
    public const double MaxShownSpeed = 10;

    /// <summary>The natural speed, at leg-length ratio 1, where the walk gives way to the jog: the geometric mean of theirs.</summary>
    public static readonly double WalkToJog = Math.Sqrt(WalkSpeed * JogSpeed);

    /// <summary>The natural speed, at leg-length ratio 1, where the jog gives way to the sprint.</summary>
    public static readonly double JogToSprint = Math.Sqrt(JogSpeed * SprintSpeed);

    /// <summary>The time constant of the smoothing of another player's shown speed, in seconds.</summary>
    public const double SmoothingSeconds = 0.15;

    /// <summary>
    /// The clip and play rate for a body moving at <paramref name="shownSpeedMetresPerSecond"/>. A longer leg
    /// (<paramref name="legLengthRatio"/> above 1) makes a longer stride, so the clips' natural speeds scale with it.
    /// </summary>
    public static GaitPick Pick(double shownSpeedMetresPerSecond, double legLengthRatio = 1.0)
    {
        if (!double.IsFinite(legLengthRatio) || legLengthRatio <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(legLengthRatio), legLengthRatio, "A leg-length ratio is a positive, finite number.");
        }

        if (shownSpeedMetresPerSecond < IdleBelow)
        {
            return new GaitPick(Idle, 1);
        }

        var n = shownSpeedMetresPerSecond / legLengthRatio;
        var clip = Sprint;
        if (n < WalkToJog)
        {
            clip = Walk;
        }
        else if (n < JogToSprint)
        {
            clip = Jog;
        }

        return Play(clip, shownSpeedMetresPerSecond, legLengthRatio);
    }

    /// <summary>
    /// The pick of a body that may stroll: whoever does has a clip of its own at every speed up to <see cref="PersonBearing.CreepsBelow"/>,
    /// with a longer step than the walk's, as one takes who goes calmly. One foot is always on the ground in it, so it is for
    /// anyone who is to go steadily at such a speed, whatever the reason, also where the jog's clip is still held. A body that has
    /// no such clip is not asked.
    /// </summary>
    /// <param name="pick">The pick by the speed alone.</param>
    /// <param name="strolls">Whether it strolls when it goes slowly.</param>
    /// <param name="shownSpeedMetresPerSecond">The speed shown.</param>
    /// <param name="legLengthRatio">How much longer its legs are.</param>
    /// <returns>The pick to play.</returns>
    public static GaitPick AsSaid(GaitPick pick, bool strolls, double shownSpeedMetresPerSecond, double legLengthRatio = 1.0) =>
        strolls && shownSpeedMetresPerSecond is >= IdleBelow and <= PersonBearing.CreepsBelow ? Play(Stroll, shownSpeedMetresPerSecond, legLengthRatio) : pick;

    /// <summary>
    /// The pick of one of the two people, who have a jog and a run of their own: the clips' leap from foot to foot, 108 steps a minute at 5 m/s and
    /// a third of a second in the air between two of them, where a person with a load takes 160 to 175 and is hardly off the ground.
    /// They come and go at the speeds where the clips do.
    /// </summary>
    /// <param name="pick">The pick by the speed alone.</param>
    /// <param name="shownSpeedMetresPerSecond">The speed shown.</param>
    /// <param name="legLengthRatio">How much longer its legs are.</param>
    /// <returns>The pick to play.</returns>
    public static GaitPick OfPeople(GaitPick pick, double shownSpeedMetresPerSecond, double legLengthRatio = 1.0) => pick.Clip switch
    {
        Jog => Play(Trot, shownSpeedMetresPerSecond, legLengthRatio),
        Sprint => Play(Run, shownSpeedMetresPerSecond, legLengthRatio),
        _ => pick,
    };

    /// <summary>
    /// <paramref name="clip"/> played so that it covers <paramref name="shownSpeedMetresPerSecond"/>: at the shown speed
    /// over its natural speed for the leg-length ratio, the sprint at most <see cref="MaxSprintRate"/>; idle at rate 1.
    /// </summary>
    public static GaitPick Play(string clip, double shownSpeedMetresPerSecond, double legLengthRatio = 1.0)
    {
        if (clip == Idle)
        {
            return new GaitPick(Idle, 1);
        }

        var rate = shownSpeedMetresPerSecond / (legLengthRatio * ClipSpeed(clip));
        return new GaitPick(clip, clip == Sprint ? Math.Min(rate, MaxSprintRate) : rate);
    }

    /// <summary>
    /// The speed, in metres per second, that the pick's clip covers at play rate 1 for a body of the given leg-length
    /// ratio.
    /// </summary>
    public static double NaturalSpeed(GaitPick pick, double legLengthRatio = 1.0) => legLengthRatio * ClipSpeed(pick.Clip);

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

    /// <summary>
    /// The own body's shown speed: its horizontal speed as it is, capped at <see cref="MaxShownSpeed"/>, with no
    /// smoothing, so the feet start and stop with the body. While the body glides back after a put-back,
    /// <paramref name="previousShown"/> is kept: the glide is drawn neither as a run nor as a stop.
    /// </summary>
    public static double OwnShownSpeed(double previousShown, double rawSpeed, bool gliding) =>
        gliding ? previousShown : Math.Clamp(rawSpeed, 0, MaxShownSpeed);

    /// <summary>Which way something goes that moves so much along x and z, in degrees as a heading has them: 0 is toward -z, 90 toward x.</summary>
    /// <param name="x">Along x.</param>
    /// <param name="z">Along z.</param>
    public static double Bearing(double x, double z) => Math.Atan2(x, -z) * 180 / Math.PI;

    private static double ClipSpeed(string clip) => clip switch
    {
        Walk => WalkSpeed,
        Stroll => StrollSpeed,
        Jog => JogSpeed,
        Sprint => SprintSpeed,
        Trot => TrotSpeed,
        Run => RunSpeed,
        _ => IdleSpeed,
    };
}

/// <summary>
/// Reads the shown speed of one other player from the positions it is seen at. Feed it the position the interpolator
/// shows every frame (time in milliseconds, x and z in metres); read <see cref="Shown"/> each frame.
/// <para>
/// Only a position that moved more than <see cref="MovedMetres"/> is a sample of the speed: shown positions are whole
/// centimetres, so a slow body can be drawn at the same place for a frame or two while it moves. A body seen at the
/// same place for <see cref="StallMs"/> has stopped: its shown speed is 0 at once, and when it moves again its speed
/// is read afresh from standing.
/// </para>
/// </summary>
public sealed class GaitTracker
{
    /// <summary>
    /// With no move for this many milliseconds the body is taken to have stopped. The interpolator shows others at least
    /// 150 ms behind with a 50 ms margin over the gaps between their states, so a shown position stands still only when a
    /// state comes later than that; one late by up to about 250 ms at a 150 ms cadence is still not a stop.
    /// </summary>
    public const long StallMs = 200;

    /// <summary>How far, in metres, a shown position must move from the last sample to be a new one.</summary>
    public const double MovedMetres = 0.001;

    private long _lastMs;
    private double _lastX;
    private double _lastZ;
    private double _shown;
    private double _towardX;
    private double _towardZ;
    private bool _seen;

    /// <summary>
    /// Takes a position seen at <paramref name="timeMs"/>. A time not after the previous sample's, or a position within
    /// <see cref="MovedMetres"/> of it, is not a sample. <paramref name="headingDegrees"/> is which way the body faces there: its way is
    /// kept from where it faces and not from the world's north, so that legs that go straight ahead do so also while the body turns.
    /// </summary>
    public void Observe(long timeMs, double x, double z, double headingDegrees = 0)
    {
        if (_seen && timeMs <= _lastMs)
        {
            return;
        }

        if (_seen)
        {
            var distance = Math.Sqrt(((x - _lastX) * (x - _lastX)) + ((z - _lastZ) * (z - _lastZ)));
            if (distance <= MovedMetres)
            {
                return;
            }

            var elapsedMs = timeMs - _lastMs;
            // After a stop the old speed is not carried into the new move, and the stale position is no measure of it; nor is a
            // jump to a new place a speed.
            var isAfresh = elapsedMs >= StallMs || distance * 100 > Interpolator.NewPlaceCm;
            _shown = isAfresh ? 0 : Gait.ShownSpeed(_shown, distance * 1000.0 / elapsedMs, elapsedMs / 1000.0);
            // Whole centimetres say little of the way of one step, and more of several.
            var kept = isAfresh ? 0 : Math.Exp(-elapsedMs / 1000.0 / Gait.SmoothingSeconds);
            var (sin, cos) = Math.SinCos(headingDegrees * Math.PI / 180);
            var (movedX, movedZ) = (((x - _lastX) * cos) + ((z - _lastZ) * sin), ((z - _lastZ) * cos) - ((x - _lastX) * sin));
            (_towardX, _towardZ) = isAfresh && distance * 100 > Interpolator.NewPlaceCm ? (0, 0) : ((_towardX * kept) + movedX, (_towardZ * kept) + movedZ);
        }

        _seen = true;
        _lastMs = timeMs;
        _lastX = x;
        _lastZ = z;
    }

    /// <summary>Which way the body goes, in degrees to the right of where it faces; the last way it went when it stands.</summary>
    public double Way => Gait.Bearing(_towardX, _towardZ);

    /// <summary>
    /// The smoothed, capped speed in metres per second at <paramref name="nowMs"/>; 0 once the body has not moved for
    /// <see cref="StallMs"/>.
    /// </summary>
    public double Shown(long nowMs) => !_seen || nowMs - _lastMs >= StallMs ? 0 : _shown;
}

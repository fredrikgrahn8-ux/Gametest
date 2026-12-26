using Gametest.Logic;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Sounds;

/// <summary>The steps of one walker: when each foot comes down, and how loud the rules say that it is.</summary>
public sealed class StepSounds
{
    /// <summary>The own feet are this far from the own ears.</summary>
    public const double OwnFeetMetres = Loudness.NearestMetres;

    /// <summary>One does not listen to one's own feet as to another's.</summary>
    public const double OwnFeetDb = -5;

    /// <summary>From this load the straps are heard.</summary>
    public const int HeavyFromKg = 10;

    // The seconds of the clips the two people walk by, each two steps long: the walk of UAL1_Standard, which the stroll is made from too, and the jog and the run of tools/quaternius/extract.gd.
    private const double WalkClipSeconds = 1.3333;
    private const double TrotClipSeconds = 0.73;
    private const double RunClipSeconds = 0.625;

    // And of the clips the plain figure jogs and runs by, of UAL1_Standard.
    private const double JogClipSeconds = 0.9333;
    private const double SprintClipSeconds = 0.6667;

    // The first foot comes down a little after one begins to move.
    private double _phase = 0.6;
    private int _count;

    /// <summary>The steps in a second at a speed: those that the figure takes, so that ear and eye agree.</summary>
    /// <param name="metresPerSecond">The speed shown.</param>
    /// <param name="strolls">Whether it strolls when it goes slowly.</param>
    /// <param name="isPlain">Whether it is the plain figure, which has no movements of its own.</param>
    /// <returns>Steps in a second; 0 standing still.</returns>
    public static double PerSecond(double metresPerSecond, bool strolls = false, bool isPlain = false)
    {
        var shown = Math.Clamp(metresPerSecond, 0, Gait.MaxShownSpeed);
        var pick = isPlain ? Gait.Pick(shown) : Gait.AsSaid(Gait.OfPeople(Gait.Pick(shown), shown), strolls, shown);
        return pick.Clip switch
        {
            Gait.Walk or Gait.Stroll => 2 * pick.PlayRate / WalkClipSeconds,
            Gait.Trot => 2 * pick.PlayRate / TrotClipSeconds,
            Gait.Run => 2 * pick.PlayRate / RunClipSeconds,
            Gait.Jog => 2 * pick.PlayRate / JogClipSeconds,
            Gait.Sprint => 2 * pick.PlayRate / SprintClipSeconds,
            _ => 0,
        };
    }

    /// <summary>The sound of a step on a surface.</summary>
    /// <param name="surface">What is under the foot.</param>
    /// <returns>The sound.</returns>
    public static Sound On(Underfoot surface) => surface switch
    {
        Underfoot.Grass => Sound.StepGrass,
        Underfoot.Gravel => Sound.StepGravel,
        Underfoot.Rock => Sound.StepRock,
        Underfoot.Mud => Sound.StepMud,
        Underfoot.Metal => Sound.StepMetal,
        Underfoot.Water => Sound.StepWater,
        _ => throw new ArgumentOutOfRangeException(nameof(surface)),
    };

    /// <summary>What the rules' ground sounds as under a foot, until the land itself says it better.</summary>
    /// <param name="ground">The rules' ground.</param>
    /// <param name="weather">The weather: rain makes mud of the soft ground.</param>
    /// <returns>The surface.</returns>
    public static Underfoot SurfaceOf(GroundKind ground, Weather weather) => ground switch
    {
        GroundKind.Soft => weather == Weather.Rain ? Underfoot.Mud : Underfoot.Grass,
        GroundKind.Rock => Underfoot.Rock,
        GroundKind.Water => Underfoot.Water,
        _ => Underfoot.Gravel,
    };

    /// <summary>The own steps, with the clothes over them.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <param name="seconds">How long since the last look.</param>
    /// <returns>What begins now.</returns>
    public IEnumerable<SoundLayer> Own(SoundSeen seen, double seconds)
    {
        ArgumentNullException.ThrowIfNull(seen);
        if (!Falls(seen.SpeedMetresPerSecond, seen.Strolls, seen.ArePlain, seconds))
        {
            yield break;
        }

        var pace = PaceOf(seen.SpeedMetresPerSecond, seen.Strolls);
        var strength = FootSignature.Of(pace, seen.Ground, seen.LoadKg).Sound;
        if (Loudness.At(Loudness.ReachMetres(strength, seen.Conditions), OwnFeetMetres) is not { } rule)
        {
            yield break;
        }

        var heard = rule + OwnFeetDb;
        var weight = Math.Min(seen.LoadKg, 40) / 40.0;
        yield return new SoundLayer(On(seen.Surface), heard, Pitch: Wander() - (0.1 * weight));
        if (seen.LoadKg >= HeavyFromKg)
        {
            yield return new SoundLayer(Sound.GearHeavy, heard - 9 + (4 * weight), Pitch: Wander() - (0.08 * weight), DelayMs: 60);
        }
        else if (pace == Pace.Run || _count % 2 == 0)
        {
            yield return new SoundLayer(Sound.Gear, heard - 10, Pitch: Wander(), DelayMs: 40);
        }
    }

    /// <summary>The steps of another, where the rules let them be heard.</summary>
    /// <param name="walker">The other.</param>
    /// <param name="seen">What the client knows.</param>
    /// <param name="seconds">How long since the last look.</param>
    /// <returns>What begins now.</returns>
    public IEnumerable<SoundLayer> Of(WalkerSeen walker, SoundSeen seen, double seconds)
    {
        ArgumentNullException.ThrowIfNull(seen);
        if (!Falls(walker.SpeedMetresPerSecond, walker.Strolls, seen.ArePlain, seconds))
        {
            yield break;
        }

        var strength = FootSignature.Of(PaceOf(walker.SpeedMetresPerSecond, walker.Strolls), walker.Ground, 0).Sound;
        var metres = walker.Place.Metres;
        if (Loudness.At(Loudness.ReachMetres(strength, seen.Conditions, walker.ClearLine), metres) is { } heard)
        {
            yield return new SoundLayer(On(walker.Surface), heard, walker.Place, Wander(), Air.CutoffHz(metres, seen.Weather, walker.ClearLine), Air.DelayMs(metres));
        }
    }

    private static Pace PaceOf(double metresPerSecond, bool strolls) => Paces.AsSeen((int)Math.Round(Math.Max(0, metresPerSecond) * 100), strolls);

    // Whether a foot comes down in this look. At most one: a hitch does not make a drum roll.
    private bool Falls(double metresPerSecond, bool strolls, bool isPlain, double seconds)
    {
        var each = PaceOf(metresPerSecond, strolls) == Pace.Still ? 0 : PerSecond(metresPerSecond, strolls, isPlain);
        if (each <= 0)
        {
            _phase = 0.6;
            return false;
        }

        _phase += each * seconds;
        if (_phase < 1)
        {
            return false;
        }

        _phase = Math.Min(_phase - 1, 0.99);
        _count++;
        return true;
    }

    // No two steps are quite alike; the left foot is a little lower than the right.
    private double Wander() => 1 + (0.045 * Math.Sin(_count * 2.4)) + (_count % 2 == 0 ? 0.015 : -0.015);
}

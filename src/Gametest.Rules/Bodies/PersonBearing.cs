using Gametest.Logic.Things;

namespace Gametest.Rules.Bodies;

/// <summary>What somebody does with hands and body beside standing and walking.</summary>
public enum Deed
{
    /// <summary>Nothing: the hands are with the weapon or the tool that is carried.</summary>
    None,

    /// <summary>Cuts plate at the height of the breast with the torch.</summary>
    Cuts,

    /// <summary>Works on a lock with the breaching tool.</summary>
    Unlocks,

    /// <summary>Kneels, and works low with both hands.</summary>
    Kneels,

    /// <summary>Lifts together with another.</summary>
    Lifts,

    /// <summary>Lies where he fell.</summary>
    Lies,
}

/// <summary>What the hand carries when the weapon is not up.</summary>
public enum InHand
{
    /// <summary>The weapon.</summary>
    Weapon,

    /// <summary>The cutting torch.</summary>
    Torch,

    /// <summary>The breaching tool.</summary>
    Tool,
}

/// <summary>
/// What a match knows of one of its people, for how the person is drawn. It says nothing that the rules have not said, and nothing is decided by it.
/// </summary>
public readonly record struct PersonSeen
{
    /// <summary>How fast one goes, in metres a second, as it is shown.</summary>
    public double Speed { get; init; }

    /// <summary>Which way one goes, in degrees to the right of where one faces.</summary>
    public double Way { get; init; }

    /// <summary>Whether one creeps, or stands ready to.</summary>
    public bool Creeps { get; init; }

    /// <summary>Whether one goes at the calm walk when one goes slowly; said also of one who stands.</summary>
    public bool Strolls { get; init; }

    /// <summary>
    /// What the legs are to do. Who holds a weapon at the eye takes the calm walk's steps when he goes slowly, though he does not stroll: nobody lets it swing. That is in the picture alone. At a jog he takes the jog's, as everybody does.
    /// </summary>
    public Going Goes => new(Speed, Strolls || Aims, Way, Aims || Ready, Aims);

    /// <summary>What one does.</summary>
    public Deed Deed { get; init; }

    /// <summary>Whether that is work, done with the hands.</summary>
    public bool Works => Deed is not (Deed.None or Deed.Lies);

    /// <summary>Whether that goes on just now, or is only held.</summary>
    public bool GoesOn { get; init; }

    /// <summary>How much of it is done, from 0 to 1.</summary>
    public double Share { get; init; }

    /// <summary>Whether the weapon is up, and whether one aims with it.</summary>
    public bool Ready { get; init; }

    public bool Aims { get; init; }

    /// <summary>Whether one takes aim for a heavy shot, or fires it: one sinks and stands still, with the weapon at the eye whatever the lock is.</summary>
    public bool TakesAim { get; init; }

    /// <summary>Of another, whether it is this window's player that he has the weapon at. Of one who aims at somebody else that is not known, and he looks where he looks.</summary>
    public bool MarksYou { get; init; }

    /// <summary>Whether the hands are at work or in something, as an open silo: they have let go of the weapon, and where there is no deed of all else too.</summary>
    public bool HandsBusy { get; init; }

    /// <summary>What is carried, from nothing at 0 to as much as slows one the most at 1.</summary>
    public double Load { get; init; }

    /// <summary>What the hand has.</summary>
    public InHand Hand { get; init; }

    /// <summary>Whether it rains on one.</summary>
    public bool Rain { get; init; }

    /// <summary>How cold the air is, from 0, where no breath is seen, to 1.</summary>
    public double Cold { get; init; }

    /// <summary>Whether one's lamp is lit, and how much is left in one's cells, from 0 to 1. Not told, there is no light in either.</summary>
    public bool IsLampLit { get; init; }

    public double Charge { get; init; }
}

/// <summary>How a body bears itself: how far it leans, how low it goes and how it breathes, all from what the rules say and from nothing else.</summary>
public static class PersonBearing
{
    /// <summary>The carried weight at which one is slowed the most, in kilograms.</summary>
    public const double MostKilograms = (1000.0 - CarriedLoad.SlowestSpeedPermille) / CarriedLoad.SpeedPermillePerKilogram;

    /// <summary>The fastest creep, in metres a second: whoever goes slower goes low.</summary>
    public const double CreepsBelow = 2.5;

    /// <summary>The slowest run, in metres a second: what the rules call a run (<see cref="Gametest.Logic.Paces.FromSpeed"/>).</summary>
    public const double RunsFrom = 6.5;

    /// <summary>Who has had the weapon down for a run has it up again only when he goes slower than this, in metres a second: uphill the speed goes to and fro over <see cref="RunsFrom"/>.</summary>
    public const double AimsAgainBelow = 6.0;

    // How far the hips are let down, in metres.
    private const double LowMetres = 0.14;
    private const double LoadedMetres = 0.045;
    private const double AimsMetres = 0.25;

    /// <summary>How far one leans into the weapon who takes aim for a heavy shot, in degrees, beside all else that one leans.</summary>
    public const double AimsLean = 8;

    /// <summary>How much farther apart his feet are than those of one who only stands, as a share of how far apart the clip has them. All of it is done where the ground is level enough (<see cref="BracesOn"/>).</summary>
    public const double AimsApart = 0.5;

    // A jog's is 0.4.
    private const double StrollStrain = 0.3;

    /// <summary>What the four steps of the silo are for a body; and the lock's repair is work on the lock all through.</summary>
    /// <param name="isRepair">Whether it is the lock's repair.</param>
    /// <param name="step">The step, 0 to 3.</param>
    public static Deed OfStep(bool isRepair, int step) => isRepair
        ? Deed.Unlocks
        : step switch { 0 => Deed.Cuts, 1 => Deed.Unlocks, 2 => Deed.Kneels, 3 => Deed.Lifts, _ => Deed.None };

    /// <summary>The share of the most that one can be slowed by.</summary>
    public static double Load(int carriedG) => Math.Clamp(carriedG / 1000.0 / MostKilograms, 0, 1);

    /// <summary>How far the trunk leans forward, in degrees: into a run, low when creeping, and against what is on the back.</summary>
    /// <param name="speed">The speed shown.</param>
    /// <param name="creeps">Whether one creeps.</param>
    /// <param name="load">The share of the most that one can be slowed by.</param>
    /// <param name="way">Which way one goes, in degrees to the right of where one faces: only who goes ahead leans into it.</param>
    public static double Lean(double speed, bool creeps, double load, double way = 0)
    {
        var run = Math.Clamp((speed - 2.5) / 5.5, 0, 1) * Math.Max(Math.Cos(way * Math.PI / 180), 0);
        return (13 * run) + (creeps ? 13 : 0) + (load * (6 + (4 * Math.Clamp(speed, 0, 1))));
    }

    /// <summary>How far the hips are let down, in metres. Nobody runs like that: it goes as the speed comes.</summary>
    /// <param name="speed">The speed shown.</param>
    /// <param name="creeps">Whether one creeps.</param>
    /// <param name="load">The share of the most that one can be slowed by.</param>
    /// <param name="takesAim">Whether one takes aim for a heavy shot: one is as low as that asks then, and not lower for the creep.</param>
    /// <param name="rise">How much the ground rises where one stands, in metres a metre.</param>
    public static double HipsDown(double speed, bool creeps, double load, bool takesAim = false, double rise = 0)
    {
        var slow = 1 - Math.Clamp((speed - CreepsBelow) / 2, 0, 1);
        return (Math.Max(creeps ? LowMetres : 0, takesAim ? AimsMetres * BracesOn(rise) : 0) * slow) + (LoadedMetres * load);
    }

    /// <summary>
    /// How much of the brace for a heavy shot there is room for: all of it until the ground is steep, and less the steeper it is. It rises before the hind foot, and the knee is not to go into it.
    /// </summary>
    /// <param name="rise">How much the ground rises, in metres a metre. Nobody stands where it is more than 1.</param>
    /// <returns>The share, from 0.4 to 1.</returns>
    public static double BracesOn(double rise) => Math.Clamp(1.4 - rise, 0.4, 1);

    /// <summary>
    /// How far the hips are let down while two lift, by how much of it is done: low at first, and nearly upright at the end.
    /// </summary>
    public static double LiftDown(double share) => 0.36 * (1 - Smooth(Math.Clamp(share * 1.15, 0, 1)));

    /// <summary>Whether another seems to creep: he moves, no faster than a creep is, and has not said that he strolls.</summary>
    public static bool SeemsToCreep(double speed, bool strolls = false) => !strolls && GoesSlowly(speed);

    /// <summary>
    /// Whether one is drawn aiming who has the weapon up and a lock: at every pace but the run. Who runs is drawn with the weapon ready, for at a run nobody holds a sight still before the eye.
    /// </summary>
    public static bool CanAim(double speed) => speed < RunsFrom;

    /// <summary>Whether who goes this fast has the weapon down for a run: from <see cref="RunsFrom"/>, and whoever had it down until he is slower than <see cref="AimsAgainBelow"/>.</summary>
    /// <param name="speed">The speed shown, in metres a second.</param>
    /// <param name="was">Whether he had it down for a run until now.</param>
    public static bool IsDownForARun(double speed, bool was) => speed >= (was ? AimsAgainBelow : RunsFrom);

    /// <summary>
    /// What the speed asks of the breath, from 0 to 1: nothing of a creep, and all at a run. A stroll is upright and asks a little less than a jog.
    /// </summary>
    public static double Strain(double speed, bool strolls) => strolls && GoesSlowly(speed) ? StrollStrain : Math.Clamp((speed - 3) / 5, 0, 1);

    /// <summary>How long one breath takes, in seconds: faster after a run and under a load.</summary>
    /// <param name="effort">From 0 at rest to 1.</param>
    public static double BreathSeconds(double effort) => 4.2 - (2.6 * Math.Clamp(effort, 0, 1));

    /// <summary>How much breath leaves the mouth at this part of a breath, 0 to 1: the first half is drawn in.</summary>
    public static double BreathOut(double phase)
    {
        var part = (phase - Math.Floor(phase) - 0.45) / 0.4;
        return part is > 0 and < 1 ? Math.Sin(Math.PI * part) : 0;
    }

    /// <summary>How cold the air looks: at night and at dawn, and more in fog and rain.</summary>
    /// <param name="night">0 by day to 1 at night.</param>
    /// <param name="low">How low the sun stands, 0 to 1.</param>
    /// <param name="wet">Whether there is fog or rain.</param>
    public static double Cold(double night, double low, bool wet) => Math.Clamp((0.9 * night) + (0.5 * low) + (wet ? 0.45 : 0) - 0.1, 0, 1);

    /// <summary>
    /// Which way of letting the weapon down the player with this number has, out of three: never the same as the next one's, so that two who stand side by side are not twins, and not always the same with the same weapon.
    /// </summary>
    public static int RestsAs(int number) => (number + (number / 3)) % 3;

    /// <summary>
    /// Which foot carries one who has stood for a while, from -1 for the left to 1 for the right: some seconds on the one, then slowly over to the other, and each at a time of his own.
    /// </summary>
    /// <param name="seconds">How long one has stood.</param>
    /// <param name="chance">What tells one from another, 0 to 1.</param>
    public static double Weight(double seconds, double chance)
    {
        const double over = 1.8;
        var each = 7 + (4 * chance);
        var t = seconds - 1.5 - (each * chance / 2);
        if (t <= 0)
        {
            return 0;
        }

        var turn = (int)(t / each);
        double Side(int which) => which < 0 ? 0 : (which + (chance < 0.5 ? 0 : 1)) % 2 == 0 ? 1 : -1;
        var part = Smooth(Math.Min((t - (turn * each)) / over, 1));
        return Side(turn - 1) + ((Side(turn) - Side(turn - 1)) * part);
    }

    /// <summary>
    /// Where the head turns when one has stood for long, to the left and up in degrees: from one side to the other, with a rest at each, and not at all in the first seconds.
    /// </summary>
    /// <param name="seconds">How long one has stood.</param>
    /// <param name="chance">What tells one from another, 0 to 1.</param>
    public static (double Left, double Up) LooksAbout(double seconds, double chance)
    {
        const double first = 5;
        const double each = 3.4;
        var t = seconds - first - (4 * chance);
        if (t <= 0)
        {
            return (0, 0);
        }

        var which = Math.Floor(t / each);
        var part = Smooth(Math.Clamp((t - (which * each)) / 0.9, 0, 1));
        var (from, to) = (Place(which, chance), Place(which + 1, chance));
        return (from.Left + ((to.Left - from.Left) * part), from.Up + ((to.Up - from.Up) * part));
    }

    private static bool GoesSlowly(double speed) => speed is > Gait.IdleBelow and <= CreepsBelow;

    private static (double Left, double Up) Place(double which, double chance)
    {
        if (which % 4 < 1)
        {
            return (0, 0);
        }

        // Two waves that never meet again: it needs only to look as if there were no rule in it.
        return (34 * Math.Sin((which * 2.4) + (chance * 6.28)), 5 * Math.Sin((which * 1.7) + (chance * 9)));
    }

    private static double Smooth(double part) => part * part * (3 - (2 * part));
}

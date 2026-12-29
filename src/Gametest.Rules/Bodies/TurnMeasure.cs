using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>One picture of a person as it is drawn: angles in degrees to the right of where he faces, or forward, and the hands on what they hold.</summary>
/// <param name="Hips">How far the hips are turned.</param>
/// <param name="Chest">How far the uppermost bone of the spine is turned.</param>
/// <param name="Head">How far the head is turned from straight ahead.</param>
/// <param name="Pitch">How far the uppermost bone of the spine leans forward.</param>
/// <param name="Roll">How far it leans to the right.</param>
/// <param name="Barrel">Where the barrel points, to the right.</param>
/// <param name="BarrelUp">Where the barrel points, up.</param>
/// <param name="RightPalmMm">How far the right palm is from its point on the weapon, in millimetres.</param>
/// <param name="LeftPalmMm">The same of the left.</param>
/// <param name="LeftArm">How much of the left arm's length is used; 1 is a straight arm.</param>
/// <param name="EyeMm">How far the eye is from the sight's line, in millimetres.</param>
/// <param name="HeadMm">Where the head's joint is, as the uppermost bone of the spine has it, in millimetres.</param>
/// <param name="BehindSightMm">How far behind the sight the eye is, along its line. Nothing while the weapon is not at the eye or nearly so: it is then the weapon that comes and goes.</param>
public readonly record struct TurnSample(
    double Hips, double Chest, double Head, double Pitch, double Roll, double Barrel, double BarrelUp, double RightPalmMm, double LeftPalmMm, double LeftArm, double EyeMm, Vector3 HeadMm, double? BehindSightMm)
{
    /// <summary>So far, 0 to 1, the weapon is at the eye when it is asked how far behind the sight the eye is.</summary>
    public const float NearlyAtTheEye = 0.7f;

    /// <summary>Whether all of it could be read.</summary>
    public bool IsRead => double.IsFinite(Hips + Chest + Head + Pitch + Roll + Barrel + BarrelUp + RightPalmMm + LeftPalmMm + LeftArm + EyeMm + HeadMm.X + HeadMm.Y + HeadMm.Z + (BehindSightMm ?? 0));
}

/// <summary>How a person bears a turn, a start or a stop, over some pictures that follow each other: of each the most.</summary>
/// <param name="Wrung">How far the chest is turned from the hips.</param>
/// <param name="HeadAside">How far the head is turned from straight ahead.</param>
/// <param name="PitchStep">How much the chest's lean forward changes from one picture to the next.</param>
/// <param name="RollStep">How much its lean to the side does.</param>
/// <param name="ChestStep">How much the chest's turn does.</param>
/// <param name="BarrelSwing">How far the barrel swings sideways, from end to end.</param>
/// <param name="BarrelUpSwing">How far it swings up and down, from end to end.</param>
/// <param name="RightPalmMm">How far the right palm comes from its point.</param>
/// <param name="LeftPalmMm">How far the left palm does.</param>
/// <param name="LeftArm">How much of the left arm's length is used.</param>
/// <param name="EyeMm">How far the eye comes from the sight's line.</param>
/// <param name="HeadStepMm">How far the head goes on the chest from one picture to the next.</param>
/// <param name="SightStepMm">How much nearer the sight or farther from it the eye comes from one picture to the next.</param>
/// <param name="SightStrokeMm">How far the eye goes to and fro behind the sight, from end to end.</param>
/// <param name="Neck">How far the chest is turned from the head. It is said, and no limit is set for it.</param>
public sealed record TurnMeasure(
    double Wrung, double HeadAside, double PitchStep, double RollStep, double ChestStep, double BarrelSwing, double BarrelUpSwing, double RightPalmMm, double LeftPalmMm, double LeftArm, double EyeMm, double HeadStepMm, double SightStepMm, double SightStrokeMm, double Neck)
{
    /// <summary>So far a waist is wrung at the most, as drawn: what the step and the pose add is in it, beside <see cref="LegsTurn.MostWrung"/>.</summary>
    public const double MostWrungDrawn = 70;

    /// <summary>The same of who aims.</summary>
    public const double MostWrungAiming = 60;

    /// <summary>The barrel of who aims swings no farther sideways, from end to end.</summary>
    public const double MostSwing = 0.43;

    /// <summary>The right palm is no farther from its point.</summary>
    public const double MostRightPalmMm = 12.5;

    /// <summary>The left palm is no farther from its point.</summary>
    public const double MostLeftPalmMm = 5;

    /// <summary>The eye of who aims is no farther from the sight's line.</summary>
    public const double MostEyeMm = 2.5;

    /// <summary>The head of who does not aim is turned no farther from straight ahead.</summary>
    public const double MostHead = 6;

    /// <summary>
    /// The chest leans no more than this forward or back from one picture to the next, sixty a second. Two leans may come and go at once: the one into the change (<see cref="BodyLean"/>), 1.7 at the most by the rule when one taps W and S in turn and 0.9 else, and the one for the pace and
    /// the load (<see cref="PersonBearing.Lean"/>), 1.4 at the most when who runs loaded stops. Drawn with the weapon let down they are about 1.7 times as large. The most there is in <c>--turn-check</c>'s rows comes near it: 3.8, in the taps and when one who runs with all that he can carry stops. A run that is let go of after a third of a second goes past it, to about 4.4 by the rule's reckoning: it has no row, and was looked at in a film.
    /// </summary>
    public const double MostPitchStep = 4;

    /// <summary>
    /// Nor to the side. By the rule (<see cref="BodyLean"/>) it is 1.7 at the most, for who taps D and A in turn, and 0.9 for who has gone one way until then. With the weapon let down it is drawn about 1.7 times as large, and the steps have the chest go 0.4 to a side beside it, 1.2 with a tool:
    /// 4.1 at the most. A trunk that leaned at once would go 12.
    /// </summary>
    public const double MostRollStep = 4;

    /// <summary>
    /// The chest turns no more than this from one picture to the next, sixty a second. By the rule (<see cref="LegsTurn.Chest"/>) it is 5.1 at the most, from any way to any other and however the weapon is held, and the steps swing it 1.4 beside that with the weapon in the hands (3.4 without).
    /// A chest that followed the legs at once would turn 7.06 for who changes from D to A with the weapon let down, before the steps' part, and up to 26 when the weapon comes up. How the feet stand turns it as well when one stops or starts, and is gone over to for that:
    /// taken at once it gave 6.9.
    /// </summary>
    public const double MostChestStep = 6.5;

    /// <summary>So much of its length the left arm of who has a weapon is used at the most.</summary>
    public const double MostLeftArm = 0.96;

    /// <summary>
    /// The head goes no farther on the chest from one picture to the next, sixty a second. When the weapon comes up or down the head goes 12 cm in 0.45 seconds, up to 15 mm in a picture; one that leaps to where the neck reaches the sight's line, or from there, went 26 to 35.
    /// </summary>
    public const double MostHeadStepMm = 18;

    /// <summary>Nor does the eye come nearer the sight or farther from it.</summary>
    public const double MostSightStepMm = 18;

    /// <summary>The head of who goes on as he did, and aims, goes no farther to and fro along the sight's line with his steps. It went 21 to 28 for the men who went to a side at a jog.</summary>
    public const double MostSightStrokeMm = 12;

    /// <summary>What these pictures come to. If anything in any of them is not a number, nothing that they come to is, and that does not hold.</summary>
    /// <param name="samples">The pictures, one after the other.</param>
    /// <exception cref="ArgumentException">There is no picture.</exception>
    public static TurnMeasure Of(IReadOnlyList<TurnSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Count == 0)
        {
            throw new ArgumentException("there is no picture to measure", nameof(samples));
        }

        // The greatest of some numbers passes over one that is none.
        if (!samples.All(s => s.IsRead))
        {
            return new TurnMeasure(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
        }

        return new TurnMeasure(
            samples.Max(s => Math.Abs(ShortWay(s.Chest - s.Hips))),
            samples.Max(s => Math.Abs(ShortWay(s.Head))),
            Step(samples, s => s.Pitch),
            Step(samples, s => s.Roll),
            Step(samples, s => s.Chest),
            Swing(samples.Select(s => s.Barrel)),
            Swing(samples.Select(s => s.BarrelUp)),
            samples.Max(s => s.RightPalmMm),
            samples.Max(s => s.LeftPalmMm),
            samples.Max(s => s.LeftArm),
            samples.Max(s => s.EyeMm),
            samples.Zip(samples.Skip(1), (one, next) => (double)Vector3.Distance(one.HeadMm, next.HeadMm)).DefaultIfEmpty(0).Max(),
            samples.Zip(samples.Skip(1), (one, next) => Math.Abs(next.BehindSightMm - one.BehindSightMm ?? 0)).DefaultIfEmpty(0).Max(),
            (samples.Max(s => s.BehindSightMm) - samples.Min(s => s.BehindSightMm)) ?? 0,
            samples.Max(s => Math.Abs(ShortWay(s.Chest - s.Head))));
    }

    /// <summary>
    /// Whether it is within what is allowed. The barrel and the eye are asked only of who aims, whose head is at the sight, and so is how far to and fro the head goes behind it; the head's turn only of who does not. How far the barrel swings up and down is said and not asked. With a tool in the hands the weapon hangs on the back, and nothing is asked of it.
    /// </summary>
    /// <param name="aims">Whether the weapon is at the eye.</param>
    /// <param name="hasTool">Whether the hands have a tool and not the weapon.</param>
    public bool Holds(bool aims, bool hasTool = false) =>
        Wrung <= (aims ? MostWrungAiming : MostWrungDrawn)
        && PitchStep <= MostPitchStep
        && RollStep <= MostRollStep
        && ChestStep <= MostChestStep
        && HeadStepMm <= MostHeadStepMm
        && (aims || HeadAside <= MostHead)
        && (hasTool || (RightPalmMm <= MostRightPalmMm && LeftPalmMm <= MostLeftPalmMm && LeftArm <= MostLeftArm))
        && (hasTool || SightStepMm <= MostSightStepMm)
        && (hasTool || !aims || (BarrelSwing <= MostSwing && EyeMm <= MostEyeMm && SightStrokeMm <= MostSightStrokeMm));

    private static double ShortWay(double degrees) => Math.IEEERemainder(degrees, 360);

    /// <summary>The most from one picture to the next.</summary>
    private static double Step(IReadOnlyList<TurnSample> samples, Func<TurnSample, double> of) =>
        samples.Zip(samples.Skip(1), (one, next) => Math.Abs(ShortWay(of(next) - of(one)))).DefaultIfEmpty(0).Max();

    /// <summary>From end to end, each turned the short way from the one before.</summary>
    private static double Swing(IEnumerable<double> degrees)
    {
        var (at, least, most) = (0.0, 0.0, 0.0);
        double? before = null;
        foreach (var now in degrees)
        {
            at += before is { } was ? ShortWay(now - was) : 0;
            (before, least, most) = (now, Math.Min(least, at), Math.Max(most, at));
        }

        return most - least;
    }
}

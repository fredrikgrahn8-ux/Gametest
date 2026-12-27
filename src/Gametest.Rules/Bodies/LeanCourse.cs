namespace Gametest.Rules.Bodies;

/// <summary>
/// Whether the chest, as it is drawn, leans the right way and enough when the speed or the way changes. <see cref="TurnMeasure"/> has only upper limits, and holds as well for a chest that leans the wrong way or not at all.
/// All of it is for who has the weapon let down or a tool in the hands, at a jog and sixty pictures a second; the first picture is the last one before the change.
/// </summary>
public static class LeanCourse
{
    /// <summary>So much to the right one leans at the least in a curve to the right, in degrees: more than when one went straight, or with a tool from upright. It is 5.6 to 6.7, and without <see cref="BodyLean"/> nothing, or 2 with a tool.</summary>
    public const double LeastInward = 4;

    /// <summary>So much more forward at the least when one starts. It is 20 to 23, and 12 to 15 without.</summary>
    public const double LeastForward = 16;

    /// <summary>No farther forward than this when one has just stopped. It is about 0, and 8 to 9 without.</summary>
    public const double MostUpright = 4;

    /// <summary>With the weapon let down, in a curve to the right, over its last pictures.</summary>
    /// <param name="samples">The pictures, one after the other.</param>
    /// <param name="steady">How many of the last are steady again.</param>
    public static bool IsInward(IReadOnlyList<TurnSample> samples, int steady) => samples.TakeLast(steady).Average(s => s.Roll) - samples[0].Roll >= LeastInward;

    /// <summary>When one starts.</summary>
    /// <param name="samples">The pictures, one after the other.</param>
    public static bool IsForward(IReadOnlyList<TurnSample> samples) => samples.Max(s => s.Pitch) - samples[0].Pitch >= LeastForward;

    /// <summary>When one stops.</summary>
    /// <param name="samples">The pictures, one after the other.</param>
    public static bool IsUpright(IReadOnlyList<TurnSample> samples) => samples.Skip(1).Min(s => s.Pitch) < MostUpright;

    /// <summary>With a tool in the hands, in a curve to the right, over its last pictures. The movement then has the whole back and swings it 4 degrees to either side, so that no single picture says how one leaned before.</summary>
    /// <param name="samples">The pictures, one after the other.</param>
    /// <param name="steady">How many of the last are steady again: some whole steps.</param>
    public static bool IsInwardWithATool(IReadOnlyList<TurnSample> samples, int steady) => samples.TakeLast(steady).Average(s => s.Roll) >= LeastInward;

    /// <summary>When one has gone over to the left: over the last pictures. The step alone brings the chest there with a tool in the hands, so this says only that nothing holds it back.</summary>
    /// <param name="samples">The pictures, one after the other.</param>
    /// <param name="steady">How many of the last are steady again.</param>
    public static bool IsToTheLeft(IReadOnlyList<TurnSample> samples, int steady) => samples.TakeLast(steady).Average(s => s.Roll) < 0;
}

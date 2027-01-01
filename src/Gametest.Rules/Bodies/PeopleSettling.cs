namespace Gametest.Rules.Bodies;

/// <summary>
/// When a computer is done with what loading left for it, so that it can be measured. That no new shader is asked for is not enough: those that were asked for are made beside the pictures, and nobody tells when the last is ready. But it is the
/// processor that makes them, so it is waited for until the game's own use of the processor is no more than drawing asks for, and no longer falls.
/// </summary>
public sealed class PeopleSettling
{
    /// <summary>So long is waited by everybody, and so long at the most.</summary>
    public const double LeastSeconds = 30;
    public const double MostSeconds = 90;

    private const double QuietSeconds = 10;
    private const double EachSeconds = 5;

    // In cores: how much the game's use of the processor may differ between one time of five seconds and the next, when it only draws the same picture.
    private const double MostChange = 0.25;

    // Drawing keeps one or two threads at work, so with more than this something is still being made, however evenly.
    private const double MostCores = 2;

    private double? asked;
    private double askedAt;
    private double began;
    private double workedThen;
    private double? cores;
    private bool isEven;

    /// <summary>Asked now and then from the beginning.</summary>
    /// <param name="at">Seconds since the beginning.</param>
    /// <param name="askedFor">How many shaders have been asked for in all.</param>
    /// <param name="worked">How many seconds the processor's cores have worked for the game in all.</param>
    public bool IsDone(double at, double askedFor, double worked)
    {
        if (asked != askedFor)
        {
            (askedAt, began, workedThen) = asked is null ? (at, at, worked) : (at, began, workedThen);
            asked = askedFor;
        }

        if (at - began >= EachSeconds)
        {
            var now = (worked - workedThen) / (at - began);
            isEven = now <= MostCores && cores is { } before && Math.Abs(now - before) <= MostChange;
            (cores, began, workedThen) = (now, at, worked);
        }

        return at >= MostSeconds || (at >= LeastSeconds && isEven && at - askedAt >= QuietSeconds);
    }
}

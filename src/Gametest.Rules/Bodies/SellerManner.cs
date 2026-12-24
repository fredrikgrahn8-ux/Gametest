namespace Gametest.Rules.Bodies;

/// <summary>
/// How somebody bears a day behind a counter: the weight goes from one foot to the other, the hands lie on the plate for the most part and not always both of them, and the eyes leave whoever stands there now and then, as eyes do.
/// It is only for the picture: nothing is decided by it, and it needs no chance, for nobody watches long enough to see that it comes again.
/// </summary>
public static class SellerManner
{
    /// <summary>How far to a side the body goes at the most, in metres: less than what makes a foot step.</summary>
    public const double SwayMost = 0.028;

    // How long the hands are where they are, and how long it takes to lift one or lay it down.
    private const double HandsSeconds = 11;
    private const double HandsTake = 1.1;

    private const double GlanceEvery = 9.7;
    private const double GlanceSeconds = 2.1;

    /// <summary>How far to the side the body stands over its feet, in metres, after so many seconds. It stays a while over each foot.</summary>
    public static double Sway(double seconds) => SwayMost * Math.Clamp((1.9 * Math.Sin(seconds * 0.47)) + (0.7 * Math.Sin(seconds * 0.19)), -1, 1);

    /// <summary>Whether the eyes are elsewhere for a moment than with whoever stands at the counter.</summary>
    public static bool Glances(double seconds) => seconds % GlanceEvery > GlanceEvery - GlanceSeconds;

    /// <summary>How much a hand lies on the plate, from 0 to 1: both, the right, both again, and the left, a while each.</summary>
    public static double Lies(bool isLeft, double seconds)
    {
        var now = (int)(seconds / HandsSeconds);
        var gone = Math.Min((seconds - (now * HandsSeconds)) / HandsTake, 1);
        // In the first moments nothing has been before: the hands lie there when one comes.
        var (was, lies) = (now == 0 || IsLaid(isLeft, now - 1), IsLaid(isLeft, now));
        return was == lies ? (lies ? 1 : 0) : lies ? gone : 1 - gone;
    }

    private static bool IsLaid(bool isLeft, int turn) => turn % 2 == 0 || turn % 4 == (isLeft ? 3 : 1);
}

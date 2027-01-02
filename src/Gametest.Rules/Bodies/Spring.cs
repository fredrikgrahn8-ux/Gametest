namespace Gametest.Rules.Bodies;

/// <summary>What goes from one place to another softly at both ends, as a body does: a spring that comes to rest without going past.</summary>
public static class Spring
{
    /// <summary>One moment more, worked out whole, so that it is the same whatever the pictures are.</summary>
    /// <param name="one">Where it is, and how fast it goes, a second.</param>
    /// <param name="wanted">Where it is to be.</param>
    /// <param name="pullASecond">How hard it is pulled: from standing still nine tenths of the way take 3.9 divided by this, in seconds.</param>
    /// <param name="seconds">The time since the last.</param>
    public static (double At, double Rate) Toward((double At, double Rate) one, double wanted, double pullASecond, double seconds)
    {
        var off = one.At - wanted;
        var push = (one.Rate + (pullASecond * off)) * seconds;
        var left = Math.Exp(-pullASecond * seconds);
        return (wanted + ((off + push) * left), (one.Rate - (pullASecond * push)) * left);
    }
}

namespace Gametest.Rules;

/// <summary>Who chose the look that a window has.</summary>
public enum LookBy
{
    /// <summary>Nobody: it is what a start gives.</summary>
    Nobody,

    /// <summary>The game, since the pictures came too slowly.</summary>
    Itself,

    /// <summary>The player, with the key or in the start line. The game never changes that.</summary>
    Hand,
}

/// <summary>A look, and who chose it: what is kept from one start to the next.</summary>
/// <param name="Look">The look.</param>
/// <param name="By">Who chose it.</param>
public readonly record struct LookKept(LandLook Look, LookBy By);

/// <summary>
/// The look of a window, and how it changes. A start gives <see cref="LandLook.Rich"/>, or <see cref="LandLook.Middle"/> where the card is built into the processor (<see cref="LandLooks.StartsIn"/>); when the pictures come too slowly
/// for that the game goes over to the next plainer one by itself, once, unless two windows share the card. Whoever has chosen by hand is never overruled. Not thread-safe.
/// </summary>
public sealed class LookChoice
{
    /// <summary>
    /// The pictures are slow when they take longer than this on average: thirty a second is what is wanted, 33 ms each. The little more is for a screen that takes every other picture of sixty and so gives 33.3, which is fast enough.
    /// </summary>
    public const double SlowSeconds = 0.034;

    /// <summary>For so long they must have been slow.</summary>
    public const double MeasuredSeconds = 10;

    /// <summary>And for so long after the loading nothing is measured: the first pictures of all that is new take longer.</summary>
    public const double SettlesSeconds = 5;

    /// <summary>One picture counts for no more than this, so that a single halt does not decide.</summary>
    public const double LongestSeconds = 0.25;

    private readonly bool sharesCard;

    // Chosen in this window; what is kept may have been chosen by hand in the other.
    private bool isOwn;
    private double settled;
    private double seconds;
    private double counted;
    private int pictures;

    /// <summary>The look that a window begins with.</summary>
    /// <param name="args">The client's own arguments. What they ask for is chosen by hand, and so is the look of a match that a timeline plays.</param>
    /// <param name="kept">What was kept from the last start; null for nothing.</param>
    /// <param name="isBuiltIn">Whether the graphics card is built into the processor. It says where a start begins that nobody has chosen a look for, and nothing else.</param>
    /// <param name="sharesCard">Whether another window draws the same land on the same card, as in a test match. How slow the pictures come then says more of that one than of the machine, so the game never goes over by itself; the key and what is kept do as ever.</param>
    public LookChoice(IReadOnlyList<string> args, LookKept? kept, bool isBuiltIn = false, bool sharesCard = false)
    {
        this.sharesCard = sharesCard;
        (Look, By) = LandLooks.IsAsked(args) ? (LandLooks.Asked(args), LookBy.Hand) : (LandLooks.StartsIn(isBuiltIn), LookBy.Nobody);
        isOwn = By == LookBy.Hand;
        TakeKept(kept);
    }

    /// <summary>The look now.</summary>
    public LandLook Look { get; private set; }

    /// <summary>Who chose it.</summary>
    public LookBy By { get; private set; }

    /// <summary>What is to be kept for the next start; null for nothing: the plain old look is for comparing, and nobody is to begin an evening in it.</summary>
    public LookKept? ToKeep => By == LookBy.Nobody || Look == LandLook.Old ? null : new(Look, By);

    /// <summary>Takes what is kept, as another window may have chosen it meanwhile. What this window's player has chosen stands.</summary>
    /// <param name="kept">What is kept; null for nothing.</param>
    /// <returns>Whether the look is another now.</returns>
    public bool TakeKept(LookKept? kept)
    {
        if (isOwn || kept is not { By: not LookBy.Nobody, Look: not LandLook.Old } one)
        {
            return false;
        }

        var isAnother = one.Look != Look;
        (Look, By) = (one.Look, one.By);
        return isAnother;
    }

    /// <summary>The key: the next look, or the one before at once when the game itself has gone over from it.</summary>
    /// <returns>The look now.</returns>
    public LandLook Press()
    {
        isOwn = true;
        (Look, By) = (By == LookBy.Itself ? LandLooks.Before(Look) : LandLooks.Next(Look), LookBy.Hand);
        return Look;
    }

    /// <summary>One picture more.</summary>
    /// <param name="took">How long it took, in seconds.</param>
    /// <param name="counts">Whether it says anything of the machine: all is loaded, and the window is the one in front.</param>
    /// <returns>Whether the game has gone over to a plainer look with this picture.</returns>
    public bool Drawn(double took, bool counts)
    {
        if (!counts)
        {
            (settled, seconds, counted, pictures) = (0, 0, 0, 0);
            return false;
        }

        if (sharesCard || By != LookBy.Nobody)
        {
            return false;
        }

        if (settled < SettlesSeconds)
        {
            settled += took;
            return false;
        }

        (seconds, counted, pictures) = (seconds + took, counted + Math.Min(took, LongestSeconds), pictures + 1);
        if (seconds < MeasuredSeconds)
        {
            return false;
        }

        var isSlow = counted > SlowSeconds * pictures;
        (seconds, counted, pictures) = (0, 0, 0);
        if (isSlow)
        {
            (Look, By) = (LandLooks.Next(Look), LookBy.Itself);
        }

        return isSlow;
    }
}

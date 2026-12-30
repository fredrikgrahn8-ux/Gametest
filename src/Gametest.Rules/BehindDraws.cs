namespace Gametest.Rules;

/// <summary>What a window is to do with the picture in one step of the game.</summary>
public enum DrawTurn
{
    /// <summary>To leave it to the engine, which draws one in every step.</summary>
    AsAlways,

    /// <summary>To draw one now.</summary>
    Now,

    /// <summary>To draw none in this step; what was drawn last stays on the screen.</summary>
    Not,
}

/// <summary>
/// When a window of a test match draws while the other one is played. Both draw the whole land on the same card, so the one behind draws only some pictures a second and leaves the card to the one in front. Only the drawing is rarer: its
/// steps go on as they did. It does so when the other window has said that it is the one in front, and not merely because it is not itself: with neither in front, or none to hear, all is drawn as always. Not thread-safe; it reads no clock.
/// </summary>
public sealed class BehindDraws
{
    /// <summary>So long there is at the least between two pictures of a window behind: ten a second, and what happens there is seen within a tenth. It is a little less than that, for steps are not quite even, and six of them would now and then not be enough.</summary>
    public const double EverySeconds = 0.095;

    /// <summary>So many steps a second a window behind takes: without this it would take as many as the processor can, since it does not wait for the screen in those that draw nothing.</summary>
    public const int StepsASecond = 60;

    /// <summary>So often the window in front says that it is.</summary>
    public const long SaysEveryMs = 500;

    /// <summary>And for so long that holds: the one in front may stand still for a moment.</summary>
    public const long HoldsMs = 2_000;

    /// <summary>What moves by itself goes no further than this from one picture to the next, however long none could be drawn, as when the window was minimised.</summary>
    public const double LongestSeconds = 0.25;

    private long? saidAtMs;
    private long? heardAtMs;
    private bool wasAllThere;

    /// <summary>The time since the last picture, in seconds: how far what moves by itself has come when the next is drawn.</summary>
    public double Since { get; private set; }

    /// <summary>Whether this window is to say to the other now that it is the one in front: at once when it has come there, and then every now and then.</summary>
    /// <param name="isInFront">Whether it is.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>Whether it is to say so.</returns>
    public bool Says(bool isInFront, long nowMs)
    {
        if (!isInFront)
        {
            saidAtMs = null;
            return false;
        }

        if (nowMs - saidAtMs < SaysEveryMs)
        {
            return false;
        }

        saidAtMs = nowMs;
        return true;
    }

    /// <summary>The other window has said that it is the one in front.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Hear(long nowMs) => heardAtMs = nowMs;

    /// <summary>One step more.</summary>
    /// <param name="isInFront">Whether this window is in front.</param>
    /// <param name="isAllThere">Whether all that it draws is there and seen: until it has been so once it draws as always, for much of it is made ready by being drawn. What comes later, as one walks, does not count.</param>
    /// <param name="took">How long the last step took, in seconds.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <param name="bothDraw">Whether both windows are looked at, so that this one draws as always behind the other too: while it is the one that is heard (<see cref="HeardWindow"/>).</param>
    /// <returns>What is to be done with the picture.</returns>
    public DrawTurn Look(bool isInFront, bool isAllThere, double took, long nowMs, bool bothDraw = false)
    {
        if (isInFront)
        {
            // What the other said before it was left is no longer so.
            heardAtMs = null;
        }

        wasAllThere |= isAllThere;
        if (isInFront || bothDraw || !wasAllThere || !(nowMs - heardAtMs < HoldsMs))
        {
            Since = 0;
            return DrawTurn.AsAlways;
        }

        Since = Math.Min(Since + took, LongestSeconds);
        return Since >= EverySeconds ? DrawTurn.Now : DrawTurn.Not;
    }

    /// <summary>A picture has been drawn.</summary>
    public void Drew() => Since = 0;

    /// <summary>How many steps a second a window behind takes at the most, when it was told to take no more than so many before.</summary>
    /// <param name="before">What it was told; 0 for as many as it can.</param>
    /// <returns>So many.</returns>
    public static int Steps(int before) => before is > 0 and < StepsASecond ? before : StepsASecond;
}

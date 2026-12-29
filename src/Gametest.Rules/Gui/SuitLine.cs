using Gametest.Logic;

namespace Gametest.Rules.Gui;

/// <summary>
/// What has just gone of the own suit, so that its line can show how much a hit took: each piece for <see cref="PaleMs"/>, so that of
/// several hits close upon each other it is all that they took together, and the oldest goes first. A suit that is mended, and one
/// that belongs to a new life, shows none. Not thread-safe.
/// </summary>
public sealed class SuitLine
{
    /// <summary>For how long a piece that went is pale, in milliseconds.</summary>
    public const long PaleMs = 500;

    // What was left before each piece that went, the oldest first, and when it went.
    private readonly List<(int Stood, long AtMs)> gone = [];
    private SuitNow? last;

    /// <summary>The server tells of the suit and the body.</summary>
    /// <param name="told">What it tells.</param>
    /// <param name="nowMs">The time, on any clock that only goes forward.</param>
    public void Take(SuitNow told, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(told);
        gone.RemoveAll(g => nowMs - g.AtMs >= PaleMs);
        if (last is { } was)
        {
            if (told.Suit > was.Suit || (was.Body == BodyState.Downed && told.Body != BodyState.Downed))
            {
                gone.Clear();
            }
            else if (told.Suit < was.Suit)
            {
                gone.Add((was.Suit, nowMs));
            }
        }

        last = told;
    }

    /// <summary>What was left before what has just gone, or null when nothing has.</summary>
    /// <param name="nowMs">The time.</param>
    public int? Stood(long nowMs) => gone.Where(g => nowMs - g.AtMs < PaleMs).Select(g => (int?)g.Stood).FirstOrDefault();
}

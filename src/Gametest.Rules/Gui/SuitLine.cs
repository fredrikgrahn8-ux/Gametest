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

    /// <summary>How far the pale piece reaches now: it runs out towards what is left while it is pale. Null when nothing has gone.</summary>
    /// <param name="nowMs">The time.</param>
    /// <returns>Of a hundred, as the suit is. Of several hits close upon each other it is the farthest, so it does not jump when one is over.</returns>
    public double? Reaches(long nowMs) => last is { } left && Stood(nowMs) is not null
        ? gone.Where(g => nowMs - g.AtMs < PaleMs).Max(g => left.Suit + ((g.Stood - left.Suit) * (1 - ((nowMs - g.AtMs) / (double)PaleMs))))
        : null;

    /// <summary>How the pale piece is drawn: where it begins and ends along the line, and how much higher than the line it is on each side. It is little, or it looks like something to take hold of.</summary>
    /// <param name="length">How long the whole line is.</param>
    /// <param name="thick">How thick it is. A piece that has just gone is at least as long, for a graze takes less than two points in a small window.</param>
    /// <param name="share">How much of it is left, 0 to 1.</param>
    /// <param name="pale">How much was left before, or null when nothing has gone.</param>
    /// <param name="paleNow">How far the piece reaches now, between the two.</param>
    public static (float From, float To, float Over) PieceOf(float length, float thick, float share, float? pale, float? paleNow)
    {
        var from = MathF.Round(length * share);
        if (pale is not { } stood || stood <= share)
        {
            return (from, from, 0);
        }

        var whole = Math.Min(length - from, Math.Max(thick, (length * stood) - from));
        var to = from + MathF.Round(whole * Math.Clamp(((paleNow ?? stood) - share) / (stood - share), 0, 1));
        return (from, to, to > from ? MathF.Floor(thick / 4) : 0);
    }
}

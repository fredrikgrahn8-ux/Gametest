namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// The round that one who keeps watch walks: straight legs from corner to corner, and from the last back to the first. All in the
/// world's centimetres. A round without corners is refused, and one with two in a row at the same place, the last and the first among
/// them: the leg between them would go nowhere.
/// </summary>
/// <param name="MiddleXCm">The x of what the round goes round.</param>
/// <param name="MiddleZCm">The z of what the round goes round.</param>
/// <param name="Corners">The corners in the order they are walked; those with an even index are posts. What is handed in is copied.</param>
public sealed record WatchRound(int MiddleXCm, int MiddleZCm, IReadOnlyList<(int XCm, int ZCm)> Corners)
{
    /// <summary>The corners in the order they are walked; those with an even index are posts.</summary>
    public IReadOnlyList<(int XCm, int ZCm)> Corners { get; init => field = Walkable(value); } = Walkable(Corners);

    private static (int XCm, int ZCm)[] Walkable(IReadOnlyList<(int XCm, int ZCm)> corners)
    {
        ArgumentNullException.ThrowIfNull(corners);
        (int XCm, int ZCm)[] walked = [.. corners];
        if (walked.Length == 0)
        {
            throw new ArgumentException("A round needs corners.", nameof(corners));
        }

        for (var leg = 0; leg < walked.Length; leg++)
        {
            if (walked[leg] == walked[(leg + 1) % walked.Length])
            {
                throw new ArgumentException($"The leg from corner {leg} goes nowhere: the next corner is at the same place.", nameof(corners));
            }
        }

        return walked;
    }
}

/// <summary>A place on a <see cref="WatchRound"/>. The start of the round is (0, 0), and a corner is the start of the leg that begins there.</summary>
/// <param name="Leg">The leg, from the corner with this index to the next.</param>
/// <param name="CmAlong">How far along the leg, in whole centimetres.</param>
public readonly record struct RoundSpot(int Leg, int CmAlong);

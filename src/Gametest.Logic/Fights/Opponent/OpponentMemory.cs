namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// What the opponent remembers from one turn to the next. Every time in it is the number of a turn, so that a turn that comes twice or is
/// left out changes none. What it holds of others is his own: it says nothing that he was not told.
/// </summary>
public sealed record OpponentMemory
{
    /// <summary>Where he is on his round: the place on it that is nearest to where the rules have him. It is from here that he goes.</summary>
    public RoundSpot Spot { get; init; }

    /// <summary>The turn he came to the post he is at; null when he is at none.</summary>
    public uint? AtPostSince { get; init; }

    /// <summary>Whom he keeps marked, 0 for nobody.</summary>
    public int Marks { get; init; }

    /// <summary>The turn he last saw the one he keeps marked.</summary>
    public uint MarkSeenIn { get; init; }

    /// <summary>Whom he looks at, or looked at last, 0 for nobody.</summary>
    public int LooksAt { get; init; }

    /// <summary>The turn he began to look; null when he has not looked since he last had somebody marked.</summary>
    public uint? LooksSince { get; init; }

    /// <summary>The way to the one he has marked or looks at, as he last noticed that one, in hundredths of a degree.</summary>
    public int TowardsCentiDegrees { get; init; }

    /// <summary>Those he has noticed lately.</summary>
    public IReadOnlyList<OpponentKnows> Knows { get; init; } = [];

    /// <summary>The memory of one who has just been born, or has got up: he has noticed nobody, and a post he is at he has just come to.</summary>
    /// <param name="turn">The turn.</param>
    public static OpponentMemory Begins(uint turn) => new() { AtPostSince = turn };
}

/// <summary>
/// What the opponent remembers of one whom he has noticed. It is forgotten when he has not noticed that one for as long as he looks again
/// after, but not before he has looked at one who waits for it.
/// </summary>
/// <param name="Id">The other's number.</param>
/// <param name="NoticedIn">The turn he last noticed the other in.</param>
/// <param name="TowardsCentiDegrees">The way to the other then, in hundredths of a degree.</param>
/// <param name="LookedIn">The turn he last began to look at the other, null for not yet.</param>
/// <param name="WaitsSince">The turn from which the other is to be looked at, null when that is done.</param>
public readonly record struct OpponentKnows(int Id, uint NoticedIn, int TowardsCentiDegrees, uint? LookedIn, uint? WaitsSince);

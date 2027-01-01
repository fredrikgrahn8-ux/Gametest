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

    /// <summary>The turn he was last asked in.</summary>
    public uint AskedIn { get; init; }

    /// <summary>
    /// The turn the weapon was seen to go up in at the one he warns, by his mark and lock in the rules and not by what he wants; null when it
    /// is not up, and in a fight. It is later by the turns that count for no warning (<see cref="OpponentFight.WarnsAtOnceTurns"/>).
    /// </summary>
    public uint? WeaponUpSince { get; init; }

    /// <summary>For how many turns since the weapon went up he has seen the one he warns inside what he keeps and not going from him.</summary>
    public int WarnedTurns { get; init; }

    /// <summary>The fight he is in, null for none.</summary>
    public OpponentFighting? Fight { get; init; }

    /// <summary>What he remembers of getting behind something. Empty when he has been given no spots.</summary>
    public OpponentCovering Cover { get; init; } = new();

    /// <summary>The last key he pressed and the turn he did it in, whatever came of it; null for none.</summary>
    public (FightAbility Ability, uint Turn)? Pressed { get; init; }

    /// <summary>The turn he pressed his last heavy shot in, of those that began; null for none. He keeps it when he falls.</summary>
    public uint? HeavyIn { get; init; }

    /// <summary>
    /// The turn from which he might press again if the pause after his last late shot were counted from when it went, 0 for none since he got up.
    /// A shot is late when the turn it was to go in has been left out; the rules count its pause from when it was to go.
    /// </summary>
    public uint ActsFrom { get; init; }

    /// <summary>
    /// Those whom he has fought until one of the two fell. He does not raise the weapon at one of them until he has seen that one outside, it
    /// marks or hits him, or the quiet has lasted its time (<see cref="OpponentFigures.QuietTurns"/>).
    /// </summary>
    public IReadOnlyList<OpponentQuiet> Quiet { get; init; } = [];

    /// <summary>Whether it is quiet between him and somebody, since one of the two fell.</summary>
    /// <param name="id">The other's number.</param>
    public bool IsQuietFor(int id)
    {
        foreach (var quiet in Quiet)
        {
            if (quiet.Id == id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The memory of one who has just been born, or has got up: he has noticed nobody, and a post he is at he has just come to.</summary>
    /// <param name="turn">The turn.</param>
    public static OpponentMemory Begins(uint turn) => new() { AtPostSince = turn, AskedIn = turn };
}

/// <summary>
/// What the opponent remembers of getting behind something. He is on his round, and may look at a <see cref="Spot"/>; he goes to it, off the round
/// (<see cref="Leg"/>); he stands at it (<see cref="ThereSince"/>); and he goes back from it, off the round and without a spot. And he comes round one
/// who stays behind something (<see cref="ComesTo"/>): that he does on the round.
/// </summary>
public sealed record OpponentCovering
{
    /// <summary>What has hurt him lately, each with its turn and how much of a whole suit it took, in percent.</summary>
    public IReadOnlyList<(uint Turn, int Percent)> Hits { get; init; } = [];

    /// <summary>The spot that he looks at, goes to or stands at; null for none.</summary>
    public CoverSpot? Spot { get; init; }

    /// <summary>The turn he began to look at the spot in, null when he does not go for one.</summary>
    public uint? LooksSince { get; init; }

    /// <summary>
    /// The leg of the round that he left, or the one he runs to when he has been driven out; null while he is on the round. From it there is a clear way to the spot and back: where he is then
    /// says nothing of it, for at a corner that is the next one.
    /// </summary>
    public int? Leg { get; init; }

    /// <summary>
    /// How near he has been on his way to the spot, or along the round to where he comes round somebody, in centimetres, and in how many turns since then he has
    /// been asked and come no nearer.
    /// </summary>
    public (int Cm, int Turns)? Nearest { get; init; }

    /// <summary>The turn he came to the spot in, null before that.</summary>
    public uint? ThereSince { get; init; }

    /// <summary>The turn from which the spot has not covered him, null while it does.</summary>
    public uint? OpenSince { get; init; }

    /// <summary>The turn he last left a spot in, or gave up the way to one; null for not yet.</summary>
    public uint? LeftIn { get; init; }

    /// <summary>The turn he last gave up a way in, to a spot or round somebody, because he got nowhere on it; null for not yet.</summary>
    public uint? StuckIn { get; init; }

    /// <summary>The turn he was driven out of a spot in, null when that is over.</summary>
    public uint? DrivenOutIn { get; init; }

    /// <summary>Which way round he runs from the one who drove him out.</summary>
    public bool RunsBack { get; init; }

    /// <summary>
    /// The place that the one he fights has stayed by, as far as he has seen, and the turn from which; null before he has seen that one. When he has come
    /// round it, or had set out to, it is the turn in which that was over.
    /// </summary>
    public (int XCm, int ZCm, uint Since)? Sits { get; init; }

    /// <summary>
    /// What he has asked of his round, for a place from which the other stands in the open: from where, how far out both ways, and the turn he last
    /// asked in. Null when he has asked nothing since the other came where it is.
    /// </summary>
    public (RoundSpot From, int Cm, uint In)? Asked { get; init; }

    /// <summary>The place of the round to which he comes round one who stays behind something; null when he does not.</summary>
    public RoundSpot? ComesTo { get; init; }

    /// <summary>Which way round he comes there.</summary>
    public bool ComesBack { get; init; }

    /// <summary>
    /// The stretch of the round that he goes to and fro on when he has come round, from which the other stands in the open: where it begins, and how long it
    /// is. It may go over a corner. Null when he goes to and fro on a leg.
    /// </summary>
    public (RoundSpot From, int Cm)? Keeps { get; init; }
}

/// <summary>Somebody whom the opponent lets be, for one of the two fell.</summary>
/// <param name="Id">The other's number.</param>
/// <param name="FellIn">The turn of the fall, as far as he knows.</param>
public readonly record struct OpponentQuiet(int Id, uint FellIn);

/// <summary>
/// What the opponent remembers of one whom he has noticed. It is forgotten when he has not noticed that one for as long as he looks again
/// after, also when that one still waits for a look.
/// </summary>
/// <param name="Id">The other's number.</param>
/// <param name="NoticedIn">The turn he last noticed the other in.</param>
/// <param name="TowardsCentiDegrees">The way to the other then, in hundredths of a degree.</param>
/// <param name="LookedIn">The turn he last began to look at the other, null for not yet.</param>
/// <param name="WaitsSince">The turn from which the other is to be looked at, null when that is done.</param>
public readonly record struct OpponentKnows(int Id, uint NoticedIn, int TowardsCentiDegrees, uint? LookedIn, uint? WaitsSince);

/// <summary>What the opponent remembers of the fight he is in. Every time in it is the number of a turn, as in <see cref="OpponentMemory"/>.</summary>
/// <param name="Id">Whom he fights.</param>
/// <param name="Since">The turn it began in.</param>
public sealed record OpponentFighting(int Id, uint Since)
{
    /// <summary>The turn he last saw the other in, null for not yet in this fight.</summary>
    public uint? SeenIn { get; init; }

    /// <summary>Where the other was when he last saw that one; before that, where he was told that the one who hit him was.</summary>
    public (int XCm, int ZCm) SeenAt { get; init; }

    /// <summary>Whether he has heard the other since he last saw that one.</summary>
    public bool HasHeardSince { get; init; }

    /// <summary>The turn from which the other has been outside what he keeps, as far as he has seen; null when the other was inside.</summary>
    public uint? OutsideSince { get; init; }

    /// <summary>The turn the other last hit him in, null for not in this fight.</summary>
    public uint? HitIn { get; init; }

    /// <summary>The turn the other last fired in, null for not in this fight.</summary>
    public uint? FiredIn { get; init; }

    /// <summary>The turn from which the other has been going from him, null when it does not.</summary>
    public uint? AwaySince { get; init; }

    /// <summary>
    /// Where the other was when he last saw that one while he holds his fire, and how much nearer its own steps have brought it since it was
    /// farthest off; null when he does not hold it.
    /// </summary>
    public (int XCm, int ZCm, int NearerCm)? HoldsFireAt { get; init; }

    /// <summary>Whether a quick shot of his has gone in this fight.</summary>
    public bool HasFired { get; init; }

    /// <summary>The leg of the round that he goes to and fro on, null when he takes the one that he comes to.</summary>
    public int? Leg { get; init; }

    /// <summary>Whether he goes the other way round.</summary>
    public bool Back { get; init; }

    /// <summary>The turn he last turned back in because he had lost sight of the other, null for not yet.</summary>
    public uint? TurnedIn { get; init; }

    /// <summary>Whether he goes round to find the other.</summary>
    public bool Searches { get; init; }

    /// <summary>The turn he began to go in, null while he stands.</summary>
    public uint? GoesSince { get; init; }

    /// <summary>The turn he stopped in for his heavy shot, null when he has not.</summary>
    public uint? StopsSince { get; init; }
}

namespace Gametest.Logic.Fights.Opponent;

/// <summary>What the opponent knows of himself, as anybody does.</summary>
/// <param name="XCm">Where he is, in the world's centimetres.</param>
/// <param name="ZCm">Where he is, in the world's centimetres.</param>
/// <param name="HeadingCentiDegrees">Which way he faces, in hundredths of a degree; 0 is towards -z and 9 000 towards +x.</param>
/// <param name="IsDown">Whether he lies.</param>
/// <param name="OnlyWalks">Whether he can only walk just now.</param>
/// <param name="LockPercent">His lock on the one he has marked, 0 to 100.</param>
/// <param name="Marked">Whom he has marked by the rules, 0 for nobody. It may be another than the one he wants marked (<see cref="OpponentDoes.Marks"/>).</param>
/// <param name="AimsUntil">The last turn of the aim that he takes, the turn its shot goes in; 0 for no aim.</param>
/// <param name="ActsFrom">
/// The turn from which he may press again, by the pause that all have. It is handed in as it was also when it has passed, for he counts his own
/// waiting from it; 0 only for one who has never pressed.
/// </param>
/// <param name="HeavyFrom">The turn from which his heavy shot is ready; 0 for now.</param>
public readonly record struct OpponentSelf(
    int XCm, int ZCm, int HeadingCentiDegrees, bool IsDown, bool OnlyWalks, int LockPercent, int Marked, uint AimsUntil = 0, uint ActsFrom = 0, uint HeavyFrom = 0);

/// <summary>
/// What the opponent is told of another, no more than a person in his place. Of one who is not seen there is only the direction and the
/// pace: the place is then a point ten metres off in that direction.
/// </summary>
/// <param name="Id">The other's number, never 0.</param>
/// <param name="IsSeen">Whether the other can be seen from where he is; else the other is only heard. Which way he faces is not asked here.</param>
/// <param name="XCm">Where the other is, in the world's centimetres.</param>
/// <param name="ZCm">Where the other is, in the world's centimetres.</param>
/// <param name="Pace">How fast the other goes.</param>
/// <param name="GoesFromHim">Whether the other goes away from him.</param>
/// <param name="IsDown">Whether the other lies.</param>
/// <param name="LocksHim">Whether he is warned of a lock that the other has on him. He is told of it also when the other is not seen.</param>
/// <param name="TakesAimAtHim">Whether the other takes aim at him. He is told of it also when the other is not seen.</param>
/// <param name="HasFired">Whether the other has fired since he was last asked, at anybody.</param>
public readonly record struct OpponentOther(
    int Id, bool IsSeen, int XCm, int ZCm, Pace Pace, bool GoesFromHim, bool IsDown, bool LocksHim, bool TakesAimAtHim, bool HasFired = false);

/// <summary>Everything the opponent's mind is handed in a turn.</summary>
/// <param name="Turn">The turn. It may be the same as the last, or some turns later.</param>
/// <param name="Self">Himself, now.</param>
/// <param name="IsHit">Whether he has been hit since he was last asked.</param>
/// <param name="Others">All he is told of, in any order.</param>
/// <param name="HitBy">Who hit him since he was last asked, as far as he is told; 0 when he is not hit, or not told by whom.</param>
/// <param name="HitPercent">How much of a whole suit he has lost since he was last asked, in percent; 100 for any hit when the suit is gone.</param>
public sealed record OpponentSees(uint Turn, OpponentSelf Self, bool IsHit, IReadOnlyList<OpponentOther> Others, int HitBy = 0, int HitPercent = 0);

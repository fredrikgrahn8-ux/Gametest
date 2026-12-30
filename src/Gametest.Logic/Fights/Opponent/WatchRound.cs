namespace Gametest.Logic.Fights.Opponent;

/// <summary>The round that one who keeps watch walks: straight legs from corner to corner, and from the last back to the first. All in the world's centimetres.</summary>
/// <param name="MiddleXCm">The x of what the round goes round.</param>
/// <param name="MiddleZCm">The z of what the round goes round.</param>
/// <param name="Corners">The corners in the order they are walked, no two in a row at the same place; those with an even index are posts.</param>
public sealed record WatchRound(int MiddleXCm, int MiddleZCm, IReadOnlyList<(int XCm, int ZCm)> Corners);

/// <summary>A place on a <see cref="WatchRound"/>. The start of the round is (0, 0), and a corner is the start of the leg that begins there.</summary>
/// <param name="Leg">The leg, from the corner with this index to the next.</param>
/// <param name="CmAlong">How far along the leg, in whole centimetres.</param>
public readonly record struct RoundSpot(int Leg, int CmAlong);

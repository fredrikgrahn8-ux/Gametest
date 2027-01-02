namespace Gametest.Logic.Fights.Opponent;

/// <summary>
/// A place close behind something that stands in a place for a fight, which one who keeps watch there can get behind. In the
/// world's centimetres.
/// </summary>
/// <param name="Name">The name of the thing it is behind.</param>
/// <param name="XCm">Its x.</param>
/// <param name="ZCm">Its z.</param>
/// <param name="Legs">The legs of his <see cref="WatchRound"/> from which it is reached: from any place on one of them the straight way there is clear for a body, and so is the way back.</param>
public sealed record CoverSpot(string Name, int XCm, int ZCm, IReadOnlyList<int> Legs);

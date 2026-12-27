namespace Gametest.Logic.Places;

/// <summary>A place for a fight: what stands there, and where the two sides stand when it begins. All in the world's centimetres.</summary>
/// <param name="XCm">Its middle's x.</param>
/// <param name="ZCm">Its middle's z.</param>
/// <param name="EdgeCm">How far from its middle it reaches.</param>
/// <param name="A">Where one of the two stands at a crate of its own.</param>
/// <param name="B">Where the other stands at its own.</param>
/// <param name="Things">Everything that stands there.</param>
public sealed record FightPlace(
    int XCm, int ZCm, int EdgeCm, (int XCm, int ZCm) A, (int XCm, int ZCm) B, IReadOnlyList<StandingThing> Things);

namespace Gametest.Logic.Places;

/// <summary>One of the things that stand in a place for a fight.</summary>
/// <param name="Name">Its short name in the place's plan.</param>
/// <param name="Solid">The ground it takes and how high it stands, in the world's centimetres.</param>
/// <param name="Cover">How well it covers.</param>
public sealed record StandingThing(string Name, Solid Solid, Cover Cover);

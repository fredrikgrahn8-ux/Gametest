namespace Gametest.Logic.Places;

/// <summary>One of the things that stand in a place for a fight.</summary>
/// <param name="Name">Its short name in the place's plan.</param>
/// <param name="Solid">The ground it takes, how high it stands and how well it covers, in the world's centimetres.</param>
public sealed record StandingThing(string Name, Solid Solid)
{
    /// <summary>How well it covers.</summary>
    public Cover Cover => Solid.By;
}

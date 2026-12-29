namespace Gametest.ServiceHost;

/// <summary>What the world module gives every cell server for the fight: null and 0 in a world without one.</summary>
/// <param name="Json">The text of the fight's file.</param>
/// <param name="Seed">What every throw is made from. It is for the servers only, and is never said.</param>
public readonly record struct FightGiven(string? Json, ulong Seed)
{
    /// <summary>What it says of itself, without the seed: whoever writes this down gives nothing away.</summary>
    public override string ToString() => $"{nameof(FightGiven)} {{ Json = {Json} }}";
}

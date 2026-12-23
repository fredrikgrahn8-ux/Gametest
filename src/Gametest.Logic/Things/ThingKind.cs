namespace Gametest.Logic.Things;

/// <summary>What a thing is, told from its recipe. The values are fixed.</summary>
public enum ThingKind : byte
{
    /// <summary>An ordinary crate; it holds no charge.</summary>
    Crate = 0,

    /// <summary>A cell pack: one cell of 1 kWh.</summary>
    Pack = 1,

    /// <summary>A cassette: ten cells of 1 kWh.</summary>
    Cassette = 2,

    /// <summary>The breaching tool, batch 26's test tool: goes in the tool hand only.</summary>
    Tool = 3,

    /// <summary>A test suit: goes in the chest plate only.</summary>
    Suit = 4,

    /// <summary>A cutting torch: goes in the tool hand only.</summary>
    Torch = 5,
}

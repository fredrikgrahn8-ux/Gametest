namespace Gametest.Logic;

/// <summary>What the ground underfoot is like, which changes how far a step is heard and felt.</summary>
public enum GroundKind
{
    /// <summary>Ordinary ground.</summary>
    Firm,

    /// <summary>The valley's lowland: it swallows part of the sound and the vibration.</summary>
    Soft,

    /// <summary>Steep or high ground: it carries sound and vibration further.</summary>
    Rock,

    /// <summary>Wading at the fjord's shore.</summary>
    Water,
}

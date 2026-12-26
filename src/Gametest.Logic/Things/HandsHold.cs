namespace Gametest.Logic.Things;

/// <summary>What somebody is seen to have in the hands. The values are fixed: they travel as a byte.</summary>
public enum HandsHold : byte
{
    /// <summary>Not told: it is not seen from there.</summary>
    NotTold = 0,

    /// <summary>Nothing.</summary>
    Nothing = 1,

    /// <summary>The carbine, which everyone has.</summary>
    Carbine = 2,

    /// <summary>The cutting torch.</summary>
    Torch = 3,

    /// <summary>The breaching tool.</summary>
    Tool = 4,

    /// <summary>What is being lifted aboard, together with another.</summary>
    Load = 5,

    /// <summary>The distress signal: it lies there, and has called for help.</summary>
    Signal = 6,
}

namespace Gametest.Logic.Things;

/// <summary>One of the abilities a tool in the tool hand can use. The values are fixed.</summary>
public enum ToolAbility : byte
{
    /// <summary>No ability.</summary>
    None = 0,

    /// <summary>The breaching tool's first ability: Freeze the Counter.</summary>
    FreezeTheCounter = 1,

    /// <summary>The breaching tool's second ability: Read the Lock.</summary>
    ReadTheLock = 2,

    /// <summary>The cutting torch's first ability: Cool the Cut.</summary>
    CoolTheCut = 3,

    /// <summary>The cutting torch's second ability: Brace.</summary>
    Brace = 4,
}

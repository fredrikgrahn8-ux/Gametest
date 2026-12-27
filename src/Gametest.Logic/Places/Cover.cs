namespace Gametest.Logic.Places;

/// <summary>How well a standing thing covers the one behind it.</summary>
/// <remarks>No rule reads it yet: today a shot stops whole at the one as at the other.</remarks>
public enum Cover : byte
{
    /// <summary>A crate, a bale, a plate on edge: it is to let some of a shot through.</summary>
    Thin = 1,

    /// <summary>A hull, a brake shoe: nothing goes through it.</summary>
    Solid = 2,
}

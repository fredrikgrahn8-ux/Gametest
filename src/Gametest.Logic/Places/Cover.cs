namespace Gametest.Logic.Places;

/// <summary>How well a standing thing covers the one behind it.</summary>
public enum Cover : byte
{
    /// <summary>A crate, a bale, a plate on edge: it takes some of a shot, and lets most of it through.</summary>
    Thin = 1,

    /// <summary>A hull, a brake shoe: it takes most of a shot.</summary>
    Solid = 2,
}

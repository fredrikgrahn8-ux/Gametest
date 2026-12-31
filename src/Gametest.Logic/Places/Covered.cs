namespace Gametest.Logic.Places;

/// <summary>How well what stands between two covers the one from the other, from best seen to least.</summary>
public enum Covered : byte
{
    /// <summary>Nothing is in the way: all of a shot gets there.</summary>
    Open = 0,

    /// <summary>He stands close behind something thin, or at its corner: it takes some of a shot.</summary>
    Thin = 1,

    /// <summary>He stands close behind something solid, or at its corner: it takes most of a shot.</summary>
    Solid = 2,

    /// <summary>Neither sees or hits the other.</summary>
    Hidden = 3,
}

/// <summary>How close to a thing one stands to have cover of it.</summary>
/// <param name="NearCm">How far from a thing's nearest side, or from its corner, is still at it, in centimetres.</param>
/// <param name="CornerCm">How far to the side one leans out past a corner, in centimetres.</param>
public readonly record struct CoverReach(int NearCm, int CornerCm);

/// <summary>What stands between two, as <see cref="CoverRule.Between"/> answers.</summary>
/// <param name="By">How well it covers the one who is shot at.</param>
/// <param name="Thing">Which of the things asked of it is, by its number among them: <see cref="None"/> for none, <see cref="Ground"/> for the ground.</param>
/// <param name="At">Where on the line it begins, as a share from the one who shoots: 1 for none.</param>
public readonly record struct Stood(Covered By, int Thing, double At)
{
    /// <summary>The <see cref="Thing"/> of a line that nothing covers.</summary>
    public const int None = -1;

    /// <summary>The <see cref="Thing"/> of a line that the ground stops.</summary>
    public const int Ground = -2;

    /// <summary>Nothing stands between.</summary>
    public static Stood Nothing => new(Covered.Open, None, 1);
}

using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>What a part of the detailed carbine is made of, as it looks.</summary>
public enum TargetSurface
{
    /// <summary>Bare or blued steel.</summary>
    Steel,

    /// <summary>Metal with a coat of matt paint.</summary>
    Painted,

    /// <summary>Hard plastic.</summary>
    Polymer,

    /// <summary>Soft rubber.</summary>
    Rubber,

    /// <summary>A lens.</summary>
    Glass,
}

/// <summary>One part of the detailed carbine: closed, but possibly of several closed pieces, such as a rail and its teeth.</summary>
public sealed record TargetPart(string Name, Mesh Mesh, TargetSurface Surface);

/// <summary>
/// The detailed carbine: the trial of how far the generators reach. It is built from the same recipe and the same
/// frozen measures as <see cref="CarbineForm"/>, in the same coordinates: the origin is the rear face of the receiver on
/// the bore axis, x runs forward, y up and z to the carbine's right. The parts are not welded; they run into each other
/// where they meet.
/// </summary>
/// <remarks>
/// The form is worked out in doubles and in millimetres, and rounded to metres in floats only when a mesh is made. What is
/// common to all carbines is here, in one file for each of the blueprint's slots; what can be chosen is in
/// <see cref="CarbineLibrary"/>, and how the two meet in <see cref="CarbineJoint"/>.
/// </remarks>
public static partial class CarbineTarget
{
    /// <summary>Builds the standard carbine.</summary>
    public static IReadOnlyList<TargetPart> Build(CarbineRecipe r) => Build(r, CarbineLibrary.Standard);

    /// <summary>Builds the bodies: those of <see cref="Common"/>, and then those of the chosen parts slot by slot.</summary>
    public static IReadOnlyList<TargetPart> Build(CarbineRecipe r, CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(r);
        ArgumentNullException.ThrowIfNull(parts);
        var m = new CarbineLayout(r);
        return [.. Common(m, parts), .. parts.All.SelectMany(p => p.Build(m))];
    }

    /// <summary>
    /// What every carbine has: spine, receiver, mechanism, rail, bands, barrel, grip and magazine. The parts only say how far
    /// the spine and the barrel go, and where the rail is bare.
    /// </summary>
    public static IReadOnlyList<TargetPart> Common(CarbineLayout m, CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(parts);
        return
        [
            Spine(m, parts),
            .. Receiver(m),
            Rail(m, parts),
            .. Mechanism(m),
            .. Bands(m),
            Barrel(m, parts),
            .. GripAndMagazine(m),
        ];
    }
}

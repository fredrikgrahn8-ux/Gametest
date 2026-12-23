using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// What the slots of a weapon hang on: receiver, mechanism, barrel and trigger. The parts of <see cref="CarbineLibrary"/> are shared by
/// all frames, and any part goes on any frame, since each frame meets them as <see cref="CarbineJoint"/> tells; where one cannot, <see cref="CarbineFit"/> says why. A frame says what is its own:
/// how large it is, its bodies, where they wear, what must be free for it to be used, and what it may cost.
/// </summary>
/// <remarks>
/// Three of the bodies are known by name, since the parts change them or stand on them: the <c>spine</c>, whose top is the receiver's and
/// which parts may lengthen, the <c>barrel</c>, which ends where the muzzle's part says, and the <c>rail</c>. The two that the parts begin
/// inside are the <c>stock band</c> and the <c>handguard band</c>. All five fill the joints' sockets. A frame gives away its magazine and its grip: the first part of either
/// slot is the frame's own, and is made as its <see cref="WeaponPlaces"/> say. What there is under the receiver, and whether there is a port, is as the feed asks.
/// <para>
/// <b>Where it ends.</b> The parts are made for long weapons, that are held by a stock and a handguard. A frame has all six slots; its sizes are
/// within what <see cref="WeaponSize.Checked"/> tells, from the carbine's least to the rifle's most, and its <see cref="WeaponReach"/> leaves 117 mm of the barrel bare. Outside that
/// the layout refuses it, and says why. A pistol is another matter for another day: it has no stock and no handguard, and a frame cannot say that a slot is not there.
/// </para>
/// </remarks>
/// <param name="Key">What it is called where a weapon is stored, such as <c>frame-carbine</c>. Like a part's key it is for ever.</param>
/// <param name="Name">What it is, as it is shown. It may be changed.</param>
public sealed record WeaponFrame(string Key, string Name)
{
    /// <summary>How large its weapons are.</summary>
    public required WeaponRange Range { get; init; }

    /// <summary>The places that its parts share, for a size.</summary>
    public required Func<WeaponSize, CarbineLayout> Layout { get; init; }

    /// <summary>
    /// Its closed bodies, in metres; the parts say how far the spine and the barrel go, where the rail is bare, and what is where the feed goes in and the cases go out, and the finish what
    /// some are made of.
    /// </summary>
    public required Func<CarbineLayout, CarbineParts, CarbineFinish, IEnumerable<TargetPart>> Build { get; init; }

    /// <summary>Where its bodies are touched, rubbed, knocked, dirtied and sooted: those that it has with these parts.</summary>
    public required Func<CarbineLayout, CarbineParts, IEnumerable<WearPlace>> Wears { get; init; }

    /// <summary>What every part must leave free, whatever its slot, with these parts.</summary>
    public required Func<CarbineLayout, CarbineParts, IEnumerable<CarbineSpace>> KeptFree { get; init; }

    /// <summary>The bodies of its own that a feed's may be inside, and pass on their way out.</summary>
    public required IReadOnlyList<string> FeedSitsIn { get; init; }

    /// <summary>The most triangles of its own bodies.</summary>
    public required int MostOwnTriangles { get; init; }

    /// <summary>The most triangles of a whole weapon: its own and what the slots' parts may have.</summary>
    public required int MostTriangles { get; init; }

    /// <summary>
    /// The arc that a lever draws in the paint under it on a body: the body's name, the middle it turns about and how far from it the lever's end is, in
    /// metres; or null when no lever does.
    /// </summary>
    public Func<CarbineLayout, (string Body, Vector3 Middle, float Radius)>? LeverArc { get; init; }

    /// <summary>How a body takes hold of it.</summary>
    public WeaponHandling Handling { get; init; } = WeaponHandling.Usual;

    /// <summary>Whether it is no longer offered. It can still be built, for the weapons that have it.</summary>
    public bool IsRetired { get; init; }

    /// <summary>All the bodies of a weapon: the frame's own, and then those of the chosen parts slot by slot.</summary>
    public IReadOnlyList<TargetPart> Assemble(WeaponSize size, CarbineParts parts, CarbineFinish? finish = null)
    {
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(parts);
        var (m, made) = (Layout(size), finish ?? CarbineLibrary.AllFinishes[0]);
        var stock = parts[CarbineSlot.Stock].Build(m).Select(b => b.Treatment).First();
        return [.. Build(m, parts, made), .. parts.All.SelectMany(p => p.Build(m)).Select(made.On).Select(b => b.Finished == FinishedAs.Stock ? b with { Treatment = stock } : b)];
    }

    /// <summary>All the places where a weapon is worn, in the same order.</summary>
    public IReadOnlyList<WearPlace> WornPlaces(WeaponSize size, CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(parts);
        var m = Layout(size);
        return [.. Wears(m, parts), .. parts.All.SelectMany(p => p.Wears(m))];
    }
}

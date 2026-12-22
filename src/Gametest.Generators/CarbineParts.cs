namespace Gametest.Generators;

/// <summary>
/// The places on the carbine that take one of several parts. The rest is common to all carbines. A further slot is one more
/// name here, its joint in <see cref="CarbineJoint"/>, and at least one part for it in <see cref="CarbineLibrary"/>.
/// </summary>
public enum CarbineSlot
{
    /// <summary>Everything behind the band on the receiver's rear, with what the cheek lies on and the butt.</summary>
    Stock,

    /// <summary>From the band on the receiver's front to where the barrel is bare, with what is at the front end.</summary>
    Handguard,

    /// <summary>The sight and its mount, on the rail.</summary>
    Sight,

    /// <summary>The device at the barrel's end.</summary>
    Muzzle,
}

/// <summary>Where the spine passes, in millimetres: how far forward, and its underside and top there.</summary>
public readonly record struct SpineSection(double X, double Bottom, double Top);

/// <summary>
/// One part that fits a slot. It is named for what it is, and never for who makes it: anyone may use any part. It fits the
/// slot's <see cref="CarbineJoint"/>, and so goes with every other part.
/// </summary>
/// <param name="Name">What it is, such as <c>hook stock</c>. No other part has the name, whatever its slot.</param>
/// <param name="Slot">The slot it fits.</param>
/// <param name="Build">
/// Its closed bodies, in metres. Their names say what they are; no two on one carbine are the same.
/// </param>
/// <param name="Wears">Where it is touched, rubbed, knocked, dirtied and sooted: these go with the part.</param>
public sealed record CarbinePart(
    string Name,
    CarbineSlot Slot,
    Func<CarbineLayout, IEnumerable<TargetPart>> Build,
    Func<CarbineLayout, IEnumerable<WearPlace>> Wears)
{
    /// <summary>
    /// Where the spine goes on into this part, a stock or a handguard, beyond the receiver. The spine is then one piece
    /// with no joint. Without any it stops inside the receiver's band, and the part carries itself.
    /// </summary>
    public Func<CarbineLayout, IEnumerable<SpineSection>> Spine { get; init; } = _ => [];

    /// <summary>For a muzzle: how far behind the muzzle the barrel itself ends, in millimetres, inside this part.</summary>
    public double BarrelBehindMuzzle { get; init; } = 44;

    /// <summary>
    /// For a sight: how far fore and aft of the receiver's middle its foot covers the rail, in millimetres. The rail has no
    /// teeth there. At nought it has them all along.
    /// </summary>
    public double BareRail { get; init; }
}

/// <summary>A choice of one part for each slot.</summary>
public sealed class CarbineParts
{
    private readonly CarbinePart[] chosen;

    private CarbineParts(CarbinePart[] chosen) => this.chosen = chosen;

    /// <summary>The parts, slot by slot.</summary>
    public IReadOnlyList<CarbinePart> All => chosen;

    /// <summary>The part in a slot.</summary>
    public CarbinePart this[CarbineSlot slot] => chosen[(int)slot];

    /// <summary>The choice of these parts, in any order.</summary>
    /// <exception cref="ArgumentException">There is not just one part for each slot.</exception>
    public static CarbineParts Of(params IEnumerable<CarbinePart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        CarbinePart[] chosen = [.. parts.OrderBy(p => p.Slot)];
        return chosen.Select(p => p.Slot).SequenceEqual(Enum.GetValues<CarbineSlot>())
            ? new CarbineParts(chosen)
            : throw new ArgumentException($"A carbine has one part for each slot, not {string.Join(", ", chosen.Select(p => p.Name))}.", nameof(parts));
    }

    /// <summary>The choice of the library's parts with these names, in any order.</summary>
    /// <exception cref="ArgumentException">The library has no such part, or there is not just one for each slot.</exception>
    public static CarbineParts Named(params IEnumerable<string> names) => Of(names.Select(CarbineLibrary.Named));

    /// <summary>The same choice but for one slot: the one that this part fits.</summary>
    public CarbineParts With(CarbinePart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Of(chosen.Select(p => p.Slot == part.Slot ? part : p));
    }

    /// <summary>The parts' names, slot by slot.</summary>
    public override string ToString() => string.Join(", ", chosen.Select(p => p.Name));
}

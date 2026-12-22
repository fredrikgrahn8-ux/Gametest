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
/// slot's <see cref="CarbineJoint"/>, and so goes with every other part. It is made with the method for its slot, which asks
/// for what a part of that slot has to tell and for nothing else.
/// </summary>
public sealed record CarbinePart
{
    private CarbinePart(
        CarbineSlot slot,
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(wears);
        (Slot, Key, Name, Build, Wears) = (slot, key, name, build, wears);
    }

    /// <summary>The slot it fits.</summary>
    public CarbineSlot Slot { get; }

    /// <summary>
    /// What it is called where a choice is stored, such as <c>stock-hook</c>. It never changes and is never used again
    /// for another part: see <see cref="CarbineLibrary"/>.
    /// </summary>
    public string Key { get; init; }

    /// <summary>What it is, as it is shown, such as <c>hook stock</c>. It may be changed.</summary>
    public string Name { get; init; }

    /// <summary>
    /// Its closed bodies, in metres. No two on one carbine have the same name, so a body is named so that no other slot's
    /// part would think of it.
    /// </summary>
    public Func<CarbineLayout, IEnumerable<TargetPart>> Build { get; init; }

    /// <summary>Where it is touched, rubbed, knocked, dirtied and sooted: these go with the part.</summary>
    public Func<CarbineLayout, IEnumerable<WearPlace>> Wears { get; init; }

    /// <summary>Whether it is no longer offered. It can still be built, for the carbines that have it.</summary>
    public bool IsRetired { get; init; }

    /// <summary>
    /// Where the spine goes on into a stock or a handguard, beyond the receiver. The spine is then one piece
    /// with no joint. Without any it stops inside the receiver's band, and the part carries itself.
    /// </summary>
    public Func<CarbineLayout, IEnumerable<SpineSection>> Spine { get; private init; } = _ => [];

    /// <summary>
    /// The name of the handguard's body that the hand lies against, where something else reaches further down, such as ribs;
    /// null where the whole underside is smooth.
    /// </summary>
    public string? HeldBy { get; private init; }

    /// <summary>
    /// What the eye aims by in a sight, in millimetres: the axis of a lens, where the glass is, or the tip of a post.
    /// </summary>
    public Func<CarbineLayout, (double X, double Y)>? Aim { get; private init; }

    /// <summary>
    /// How far fore and aft of the receiver's middle a sight's foot covers the rail, in millimetres. The rail has no
    /// teeth there.
    /// </summary>
    public double BareRail { get; private init; }

    /// <summary>How far behind the muzzle the barrel itself ends, in millimetres, inside the muzzle's part.</summary>
    public double BarrelBehindMuzzle { get; private init; }

    /// <summary>A stock, which may lengthen the spine to carry it.</summary>
    public static CarbinePart Stock(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        Func<CarbineLayout, IEnumerable<SpineSection>>? spine = null) =>
        new(CarbineSlot.Stock, key, name, build, wears) { Spine = spine ?? (_ => []) };

    /// <summary>A handguard, which may lengthen the spine, and says what the hand lies against if that is not its lowest.</summary>
    public static CarbinePart Handguard(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        Func<CarbineLayout, IEnumerable<SpineSection>>? spine = null,
        string? heldBy = null) =>
        new(CarbineSlot.Handguard, key, name, build, wears) { Spine = spine ?? (_ => []), HeldBy = heldBy };

    /// <summary>A sight, with what the eye aims by and how much of the rail its foot covers.</summary>
    public static CarbinePart Sight(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        Func<CarbineLayout, (double X, double Y)> aim,
        double bareRail)
    {
        ArgumentNullException.ThrowIfNull(aim);
        ArgumentOutOfRangeException.ThrowIfNegative(bareRail);
        return new(CarbineSlot.Sight, key, name, build, wears) { Aim = aim, BareRail = bareRail };
    }

    /// <summary>A muzzle, with how far into it the barrel goes.</summary>
    public static CarbinePart Muzzle(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        double barrelBehindMuzzle)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(barrelBehindMuzzle);
        return new(CarbineSlot.Muzzle, key, name, build, wears) { BarrelBehindMuzzle = barrelBehindMuzzle };
    }
}

/// <summary>A choice of one part for each slot. It is stored as its keys.</summary>
public sealed class CarbineParts
{
    private readonly CarbinePart[] chosen;

    private CarbineParts(CarbinePart[] chosen) => this.chosen = chosen;

    /// <summary>The parts, slot by slot.</summary>
    public IReadOnlyList<CarbinePart> All => chosen;

    /// <summary>The parts' keys, slot by slot: what is stored.</summary>
    public IReadOnlyList<string> Keys => [.. chosen.Select(p => p.Key)];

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

    /// <summary>
    /// The choice that was stored as these keys, in any order. A slot that has none of them, as one that did not exist
    /// when the choice was stored, gets the library's default part.
    /// </summary>
    /// <exception cref="ArgumentException">No part has one of the keys, or two of them are for one slot.</exception>
    public static CarbineParts Stored(params IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        CarbinePart[] known = [.. keys.Select(CarbineLibrary.Find)];
        return Of(known.Concat(Enum.GetValues<CarbineSlot>().Where(slot => known.All(p => p.Slot != slot)).Select(CarbineLibrary.Default)));
    }

    /// <summary>The same choice but for one slot: the one that this part fits.</summary>
    public CarbineParts With(CarbinePart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Of(chosen.Select(p => p.Slot == part.Slot ? part : p));
    }

    /// <summary>The parts' names, slot by slot.</summary>
    public override string ToString() => string.Join(", ", chosen.Select(p => p.Name));
}

namespace Gametest.Generators;

/// <summary>A choice of parts and a finish that has a name: something to start from, and nothing more.</summary>
/// <param name="Name">The example's name.</param>
/// <param name="Parts">A part for each slot.</param>
/// <param name="Finish">The name of its finish.</param>
public sealed record CarbineExample(string Name, CarbineParts Parts, string Finish);

/// <summary>
/// All the parts there are, and the examples made of them. Both lists are open, and nothing counts on how long they are. A
/// new part is a file of its own and one more entry here.
/// </summary>
/// <remarks>
/// <b>A key is for ever.</b> A carbine that a player has made is stored as the keys of its parts, so a part that has once
/// been released is never removed, its key is never changed, and the key is never given to another part. A part that is no
/// longer wanted is retired (<see cref="CarbinePart.IsRetired"/>): it is not offered any more, and can still be built. The
/// tests hold a list of every key ever released, which is only added to. A name may be changed at any time.
/// </remarks>
public static class CarbineLibrary
{
    /// <summary>Every part, the retired included. Within a slot the order is that in which they are offered, the default first.</summary>
    public static IReadOnlyList<CarbinePart> All { get; } =
    [
        CarbineHookStock.Part,
        CarbineSolidStock.Part,
        CarbineSmoothStock.Part,
        CarbineWoodenStock.Part,
        CarbineOpenHandguard.Part,
        CarbineRibbedHandguard.Part,
        CarbineSmoothHandguard.Part,
        CarbineWoodenHandguard.Part,
        CarbineTubeSight.Part,
        CarbineGuardedSight.Part,
        CarbineVisorSight.Part,
        CarbineTrestleSight.Part,
        CarbineRingedBrake.Part,
        CarbineSquareBrake.Part,
        CarbineFlushMuzzle.Part,
        CarbineSlimMuzzle.Part,
    ];

    /// <summary>The examples; the first is the standard carbine.</summary>
    public static IReadOnlyList<CarbineExample> Examples { get; } =
    [
        new("standard", CarbineParts.Stored("stock-hook", "handguard-open", "sight-tube", "muzzle-rings"), "green"),
        new("heavy", CarbineParts.Stored("stock-solid", "handguard-ribbed", "sight-guarded", "muzzle-square"), "dark grey over raw steel"),
        new("smooth", CarbineParts.Stored("stock-smooth", "handguard-smooth", "sight-visor", "muzzle-flush"), "pale grey, satin"),
        new("light", CarbineParts.Stored("stock-wooden", "handguard-wooden", "sight-trestle", "muzzle-slim"), "sand, and oiled wood"),
    ];

    /// <summary>The standard carbine's parts.</summary>
    public static CarbineParts Standard => Examples[0].Parts;

    /// <summary>The parts that are offered for a slot, in order: not the retired.</summary>
    public static IReadOnlyList<CarbinePart> In(CarbineSlot slot) => [.. All.Where(p => p.Slot == slot && !p.IsRetired)];

    /// <summary>The part that a slot has when nothing is said of it: the first that is offered.</summary>
    public static CarbinePart Default(CarbineSlot slot) => In(slot)[0];

    /// <summary>The part with that key, retired or not.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static CarbinePart Find(string key) =>
        All.FirstOrDefault(p => p.Key == key) ?? throw new ArgumentException($"There is no part '{key}'.", nameof(key));
}

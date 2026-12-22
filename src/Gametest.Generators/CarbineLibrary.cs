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
public static class CarbineLibrary
{
    /// <summary>Every part. Within a slot the order is that in which they are offered.</summary>
    public static IReadOnlyList<CarbinePart> All { get; } =
    [
        CarbineHookStock.Part,
        CarbineOpenHandguard.Part,
        CarbineTubeSight.Part,
        CarbineRingedBrake.Part,
    ];

    /// <summary>The examples; the first is the standard carbine.</summary>
    public static IReadOnlyList<CarbineExample> Examples { get; } =
    [
        new("standard", CarbineParts.Named("hook stock", "open handguard", "tube sight", "ringed brake"), "green"),
    ];

    /// <summary>The standard carbine's parts.</summary>
    public static CarbineParts Standard => Examples[0].Parts;

    /// <summary>The parts that fit a slot, in order.</summary>
    public static IReadOnlyList<CarbinePart> In(CarbineSlot slot) => [.. All.Where(p => p.Slot == slot)];

    /// <summary>The part of that name.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static CarbinePart Named(string name) =>
        All.FirstOrDefault(p => p.Name == name) ?? throw new ArgumentException($"There is no part '{name}'.", nameof(name));
}

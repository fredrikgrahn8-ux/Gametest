namespace Gametest.Generators;

/// <summary>
/// What a body of a thing that stands on the ground is made of and how that has been treated, which is all that says how
/// it looks and wears. It is the same idea as the carbine's <see cref="Treatment"/>, which is named for its own coats and
/// needs a surface for each before a carbine is drawn; the client gives these their own surfaces.
/// </summary>
public enum ThingTreatment
{
    /// <summary>A crate's pressed panels: a matt coat over metal.</summary>
    PaintedCrate,

    /// <summary>The silo's casing: a thick matt coat over plate.</summary>
    PaintedCasing,

    /// <summary>What carries the rest, in a darker coat.</summary>
    PaintedFrame,

    /// <summary>What a hand works or a hook takes: one clear coat on everything of the kind, so that it is found.</summary>
    PaintedForHands,

    /// <summary>Steel with a dull zinc coat: a crate's edges, a ladder, a grille.</summary>
    Galvanised,

    /// <summary>Cast metal, a little coarse: a crate's corners, clamps.</summary>
    CastMetal,

    /// <summary>Small dark steel: latches, hinges, bolts' heads.</summary>
    DarkSteel,

    /// <summary>The vessel's own plate, bare and dull.</summary>
    VesselSteel,

    /// <summary>Bright steel that something slides on.</summary>
    PolishedSteel,

    /// <summary>The edge that a torch has left.</summary>
    BurntSteel,

    /// <summary>Rubber round a handle.</summary>
    Rubber,

    /// <summary>What is far in and never sees light: the inside of a lock.</summary>
    Shade,

    /// <summary>A pale coat inside a housing, laid there so that whoever works in it sees.</summary>
    PaintedInside,

    /// <summary>Steel that has been torn or sheared off: bright, and rough.</summary>
    TornSteel,

    /// <summary>What a lock moves, from its lever to what it holds: one colour of its own, so that it can be followed. Not the hands' colour: nobody takes hold of it.</summary>
    PaintedLinkage,

    /// <summary>What a machine has gathered, in grains, and is there for.</summary>
    Ore,

    /// <summary>The ground's own sand, blown up against what stands on it. It is drawn as the ground is.</summary>
    Sand,
}

/// <summary>One body of a thing: closed, but possibly of several closed pieces, such as a row of bolts.</summary>
/// <param name="Name">What it is. No two of one thing are the same, but the name says nothing of how it looks.</param>
/// <param name="Mesh">Its form, in metres.</param>
/// <param name="Treatment">What it is made of.</param>
public sealed record ThingPart(string Name, Mesh Mesh, ThingTreatment Treatment);

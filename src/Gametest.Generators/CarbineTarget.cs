using System.Numerics;
using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// What a body of the detailed carbine is made of and how that has been treated, which with the <see cref="CarbineFinish"/>
/// is all that says how it looks and wears. The client has one surface for each, and refuses to start without. A new look is one more name here, last, and
/// one more surface there; it is not a rule about a body's name.
/// </summary>
public enum Treatment
{
    /// <summary>Treated steel, mid-grey: small controls.</summary>
    TreatedSteel,

    /// <summary>Steel blued dark, as a barrel.</summary>
    BluedSteel,

    /// <summary>Steel with a dark, dull phosphate coat, as a rail.</summary>
    PhosphatedSteel,

    /// <summary>Cast steel, dark and a little coarse.</summary>
    CastSteel,

    /// <summary>Steel that has been hot many times.</summary>
    HeatedSteel,

    /// <summary>Bright polished steel that other parts slide on.</summary>
    PolishedSteel,

    /// <summary>Turned steel with a fine finish, as a handle.</summary>
    TurnedSteel,

    /// <summary>Plated steel, a little brown: pins.</summary>
    PlatedSteel,

    /// <summary>Hardened steel, dark and smooth, as a trigger.</summary>
    HardenedSteel,

    /// <summary>Anodised light metal, bluish grey.</summary>
    AnodisedMetal,

    /// <summary>The same, near black.</summary>
    BlackAnodisedMetal,

    /// <summary>Metal with a coat of matt paint, in the carbine's colour.</summary>
    Painted,

    /// <summary>The same in a darker shade, for what carries the rest.</summary>
    PaintedDark,

    /// <summary>Moulded hard plastic.</summary>
    Moulded,

    /// <summary>The same with a line along the middle, where the mould's halves met.</summary>
    MouldedInHalves,

    /// <summary>The same with a stippled side for the hand.</summary>
    MouldedForTheHand,

    /// <summary>Soft rubber.</summary>
    Rubber,

    /// <summary>A lens or a pane.</summary>
    Glass,

    /// <summary>Bare steel as the torch and the grinder left it: weld beads, plates that nobody has painted.</summary>
    RawSteel,

    /// <summary>Wood worked to the hand and oiled. Its grain runs along the bore.</summary>
    Wood,

    /// <summary>Cord of hemp, waxed and wound tight.</summary>
    Cord,

    /// <summary>Brass that has lain in a pocket: brown and dull, as cartridges are.</summary>
    Brass,
}

/// <summary>What of a weapon the <see cref="CarbineFinish"/> says the making of, whoever has made the form.</summary>
public enum FinishedAs
{
    /// <summary>The body says itself what it is made of.</summary>
    Itself,

    /// <summary>As the grip is: <see cref="CarbineFinish.Grip"/>.</summary>
    Grip,

    /// <summary>As the magazine is: <see cref="CarbineFinish.Magazine"/>.</summary>
    Magazine,

    /// <summary>As what closes the magazine is: <see cref="CarbineFinish.MagazineBase"/>.</summary>
    MagazineBase,

    /// <summary>As the receiver's bands and the trigger guard are: <see cref="CarbineFinish.Bands"/>.</summary>
    Bands,

    /// <summary>As the stock is, whatever stock it is: for what is one piece with that. The weapon says it, see <see cref="WeaponFrame.Assemble"/>.</summary>
    Stock,
}

/// <summary>One body of the detailed carbine: closed, but possibly of several closed pieces, such as a rail and its teeth.</summary>
/// <param name="Name">What it is. No two on one carbine are the same, but the name says nothing of how it looks.</param>
/// <param name="Mesh">Its form, in metres.</param>
/// <param name="Treatment">What it is made of.</param>
public sealed record TargetPart(string Name, Mesh Mesh, Treatment Treatment)
{
    /// <summary>The way it was worked, of length 1: a wood's grain. It is along the bore if nothing else is said.</summary>
    public Vector3 Along { get; init; } = Vector3.UnitX;

    /// <summary>Whether the finish says what it is made of, and as what; <see cref="Treatment"/> is then what it is made of in the first finish.</summary>
    public FinishedAs Finished { get; init; }
}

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
    // DRILL 22: a comment only. The client is built from it, but the drawing reads nothing new, so five drawings
    // must all be within tolerance of the approved sheets and the measures equal to measures/weapons.tsv.
    /// <summary>Builds the standard carbine.</summary>
    public static IReadOnlyList<TargetPart> Build(CarbineRecipe r) => Build(r, CarbineLibrary.Standard);

    /// <summary>
    /// Builds the bodies: those of <see cref="Common"/>, and then those of the chosen parts slot by slot. The finish says what
    /// some of the common ones are made of, and nothing of the form; without one it is the standard's.
    /// </summary>
    public static IReadOnlyList<TargetPart> Build(CarbineRecipe r, CarbineParts parts, CarbineFinish? finish = null) =>
        Frame.Assemble(WeaponSize.Of(r), parts, finish);

    /// <summary>The carbine's frame.</summary>
    public static WeaponFrame Frame { get; } = new("frame-carbine", "carbine")
    {
        Range = WeaponRange.Carbine,
        // Within the recipe's limits, which it keeps by itself.
        Layout = size => new CarbineLayout(new CarbineRecipe(
            size.BarrelMm, size.BarrelDiameterTenthMm, size.ReceiverMm, size.ReceiverHeightMm, size.StockMm, size.GripAngleTenthDeg, size.MagazineMm, size.SightHeightMm, seed: 0)),
        Build = Common,
        Wears = OwnWearPlaces,
        KeptFree = CarbineJoint.KeptFree,
        MostOwnTriangles = CarbineJoint.CommonTriangles,
        MostTriangles = 6500,
        // The magazine sits in the well, whose floor is the receiver's own.
        FeedSitsIn = ["magazine well", "lower receiver"],
        LeverArc = m => ("lower receiver", SelectorMiddle(m), SelectorReach),
    };

    /// <summary>
    /// What every carbine has: spine, receiver, mechanism, rail, bands, barrel and trigger. The parts only say how far
    /// the spine and the barrel go, where the rail is bare, and what is on the receiver where the feed goes in and the cases go out.
    /// </summary>
    public static IReadOnlyList<TargetPart> Common(CarbineLayout m, CarbineParts parts, CarbineFinish? finish = null)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(parts);
        finish ??= CarbineLibrary.AllFinishes[0];
        var feed = parts.Feeding;
        return
        [
            Spine(m, parts),
            .. Receiver(m, feed),
            Rail(m, parts),
            .. Mechanism(m, feed),
            .. Bands(m, finish.Bands),
            Barrel(m, parts),
            .. Trigger(m, finish, feed),
        ];
    }
}

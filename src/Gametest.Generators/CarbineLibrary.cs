namespace Gametest.Generators;

/// <summary>A choice of parts and a finish that has a name: something to start from, and nothing more.</summary>
/// <param name="Name">The example's name.</param>
/// <param name="Parts">A part for each slot.</param>
/// <param name="Finish">Its finish.</param>
public sealed record CarbineExample(string Name, CarbineParts Parts, CarbineFinish Finish)
{
    /// <summary>What the parts hang on: the carbine's, unless another is named.</summary>
    public WeaponFrame Frame { get; init; } = CarbineTarget.Frame;
}

/// <summary>
/// All the parts and the finishes there are, and the examples made of them. The lists are open, and nothing counts on how
/// long they are. A new part is a file of its own and one more entry here; a new finish is only the entry. What a feed and a grip have to tell is at <see cref="CarbineFeed"/>.
/// </summary>
/// <remarks>
/// <b>A key is for ever.</b> A carbine that a player has made is stored as the keys of its parts, so a part that has once
/// been released is never removed, its key is never changed, and the key is never given to another part. A part that is no
/// longer wanted is retired (<see cref="CarbinePart.IsRetired"/>): it is not offered any more, and can still be built. The
/// tests hold a list of every key ever released, which is only added to. A name may be changed at any time. The same goes for a finish and for a frame.
/// <para>
/// <b>A draft is not released.</b> What the owner has not yet said yes to the look of is in <see cref="DraftParts"/>, <see cref="DraftFrames"/> and <see cref="DraftExamples"/>, and in none of the other lists. It is found by its
/// key and by its name, so that it can be built and shown, and its key may still change. It moves over to the other lists when it is on the locked list of weapons.
/// </para>
/// </remarks>
public static class CarbineLibrary
{
    // What the tests try as drafts beside the library's own, each in its own flow, for they run side by side.
    private static readonly AsyncLocal<(IReadOnlyList<WeaponFrame> Frames, IReadOnlyList<CarbinePart> Parts, IReadOnlyList<CarbineExample> Examples)?> Tried = new();

    private static readonly CarbinePart[] OwnDraftParts = [PlainIrons.Part, PistolScaleGrip.Part, PistolGripMagazine.Part];
    private static readonly WeaponFrame[] OwnDraftFrames = [PistolFrame.Frame];

    /// <summary>The key of the part that each slot has when nothing is said of it: see <see cref="Default"/>.</summary>
    internal static IReadOnlyDictionary<CarbineSlot, string> FirstKeys { get; } = new Dictionary<CarbineSlot, string>
    {
        [CarbineSlot.Stock] = "stock-hook",
        [CarbineSlot.Handguard] = "handguard-open",
        [CarbineSlot.Sight] = "sight-tube",
        [CarbineSlot.Muzzle] = "muzzle-rings",
        [CarbineSlot.Feed] = "feed-box",
        [CarbineSlot.Grip] = "grip-plain",
    };

    /// <summary>Every part, the retired included. Within a slot the order is that in which they are offered.</summary>
    public static IReadOnlyList<CarbinePart> All { get; } =
    [
        CarbineHookStock.Part,
        CarbineSolidStock.Part,
        CarbineSmoothStock.Part,
        CarbineWoodenStock.Part,
        CarbinePreciseStock.Part,
        CarbineOpenHandguard.Part,
        CarbineRibbedHandguard.Part,
        CarbineSmoothHandguard.Part,
        CarbineWoodenHandguard.Part,
        CarbineFreeHandguard.Part,
        CarbineTubeSight.Part,
        CarbineGuardedSight.Part,
        CarbineVisorSight.Part,
        CarbineTrestleSight.Part,
        CarbineTelescope.Part,
        CarbineRingedBrake.Part,
        CarbineSquareBrake.Part,
        CarbineFlushMuzzle.Part,
        CarbineSlimMuzzle.Part,
        CarbineChamberedBrake.Part,
        CarbineOwnParts.Feed,
        CarbineShortBox.Part,
        CarbineSideFeed.Part,
        CarbineDrum.Part,
        CarbineRack.Part,
        CarbinePair.Part,
        CarbineTray.Part,
        CarbineScrew.Part,
        CarbineStrips.Part,
        CarbineRearFeed.Part,
        CarbineCell.Part,
        CarbineOwnParts.Grip,
        CarbineUprightGrip.Part,
        CarbineCordGrip.Part,
        CarbineGuardedGrip.Part,
        CarbineThumbGrip.Part,
    ];

    /// <summary>Every frame, the retired included, in the order in which they are offered. Their keys are for ever, as the parts'.</summary>
    public static IReadOnlyList<WeaponFrame> AllFrames { get; } = [CarbineTarget.Frame, RifleFrame.Frame];

    /// <summary>The frames that are offered, in order: not the retired.</summary>
    public static IReadOnlyList<WeaponFrame> Frames => [.. AllFrames.Where(f => !f.IsRetired)];

    /// <summary>Every finish, the retired included, in the order in which they are offered; the first is the standard's.</summary>
    public static IReadOnlyList<CarbineFinish> AllFinishes { get; } =
    [
        new("finish-green", "green") { Paint = new("#4d5247", 0.8f), Spine = new("#363b32", 0.8f) },
        new("finish-dark-grey", "dark grey")
        {
            // Over raw steel, which the bands and the magazine show.
            Paint = new("#36393c", 0.8f) { Primer = "#3f241b" }, Spine = new("#282a2d", 0.8f) { Primer = "#3f241b" }, Bare = "#7b7c7b", Steel = SteelTone.Raw, Polymer = "#1e1d1c",
            Bands = Treatment.CastSteel, Magazine = Treatment.PhosphatedSteel,
        },
        new("finish-pale-grey", "pale grey")
        {
            // The bands go on in the shells' own paint.
            Paint = new("#666a6d", 0.42f) { Primer = "#3a3b36" }, Spine = new("#5a5e61", 0.42f) { Primer = "#3a3b36" }, Polymer = "#33363a", Wood = WoodTone.Ash,
            Bands = Treatment.Painted,
        },
        new("finish-sand", "sand")
        {
            Paint = new("#6d6148", 0.8f) { Primer = "#3a2219" }, Spine = new("#5e533c", 0.8f) { Primer = "#3a2219" }, Polymer = "#2a2520",
            Bands = Treatment.BluedSteel, Grip = Treatment.Wood, Magazine = Treatment.PhosphatedSteel,
        },
    ];

    /// <summary>The finishes that are offered, in order: not the retired.</summary>
    public static IReadOnlyList<CarbineFinish> Finishes => [.. AllFinishes.Where(f => !f.IsRetired)];

    /// <summary>The examples, each frame's together; the first is the standard carbine, which keeps the feed and the grip that a carbine has of its own.</summary>
    public static IReadOnlyList<CarbineExample> Examples { get; } =
    [
        new("standard", CarbineParts.Stored("stock-hook", "handguard-open", "sight-tube", "muzzle-rings"), FindFinish("finish-green")),
        new("heavy", CarbineParts.Stored("stock-solid", "handguard-ribbed", "sight-guarded", "muzzle-square", "feed-drum", "grip-guarded"), FindFinish("finish-dark-grey")),
        new("smooth", CarbineParts.Stored("stock-smooth", "handguard-smooth", "sight-visor", "muzzle-flush", "feed-tray", "grip-thumb"), FindFinish("finish-pale-grey")),
        new("light", CarbineParts.Stored("stock-wooden", "handguard-wooden", "sight-trestle", "muzzle-slim", "feed-side", "grip-cord"), FindFinish("finish-sand")),
        new("close", CarbineParts.Stored("stock-hook", "handguard-wooden", "sight-guarded", "muzzle-flush", "feed-pair", "grip-upright"), FindFinish("finish-dark-grey")),
        new("cell", CarbineParts.Stored("stock-precise", "handguard-smooth", "sight-visor", "muzzle-chambers", "feed-cell"), FindFinish("finish-pale-grey")),
        new("precise", CarbineParts.Stored("stock-precise", "handguard-free", "sight-telescope", "muzzle-chambers", "feed-screw", "grip-upright"), FindFinish("finish-dark-grey")) { Frame = RifleFrame.Frame },
        new("hunter's", CarbineParts.Stored("stock-wooden", "handguard-wooden", "sight-telescope", "muzzle-slim", "feed-rack", "grip-thumb"), FindFinish("finish-sand")) { Frame = RifleFrame.Frame },
        new("field", CarbineParts.Stored("stock-solid", "handguard-open", "sight-tube", "muzzle-rings", "feed-strips"), FindFinish("finish-green")) { Frame = RifleFrame.Frame },
    ];

    // Last, for they are made of what is in the lists above.
    private static readonly CarbineExample[] OwnDraftExamples =
    [
        // The first is what the frame has at first.
        new("pistol", CarbineParts.FirstOf(PistolFrame.Frame), FindFinish("finish-dark-grey")) { Frame = PistolFrame.Frame },
        new("pistol mended", CarbineParts.StoredOn(PistolFrame.Frame, "sight-trestle", "muzzle-rings", "grip-scales"), FindFinish("finish-sand")) { Frame = PistolFrame.Frame },
        new("pistol guarded", CarbineParts.StoredOn(PistolFrame.Frame, "sight-guarded", "muzzle-square"), FindFinish("finish-green")) { Frame = PistolFrame.Frame },
    ];

    /// <summary>The parts that are drafts: see the remarks.</summary>
    public static IReadOnlyList<CarbinePart> DraftParts => Tried.Value is { } tried ? [.. OwnDraftParts, .. tried.Parts] : OwnDraftParts;

    /// <summary>The frames that are drafts.</summary>
    public static IReadOnlyList<WeaponFrame> DraftFrames => Tried.Value is { } tried ? [.. OwnDraftFrames, .. tried.Frames] : OwnDraftFrames;

    /// <summary>The examples that are drafts.</summary>
    public static IReadOnlyList<CarbineExample> DraftExamples => Tried.Value is { } tried ? [.. OwnDraftExamples, .. tried.Examples] : OwnDraftExamples;

    /// <summary>Every part that a key finds, every frame, and every example that a name finds: the released and the drafts.</summary>
    internal static IEnumerable<CarbinePart> KnownParts => All.Concat(DraftParts);

    /// <inheritdoc cref="KnownParts"/>
    internal static IEnumerable<WeaponFrame> KnownFrames => AllFrames.Concat(DraftFrames);

    /// <inheritdoc cref="KnownParts"/>
    internal static IEnumerable<CarbineExample> KnownExamples => Examples.Concat(DraftExamples);

    /// <summary>Has these as drafts too, for whoever has called it and what that starts, and for nobody else: for the tests.</summary>
    internal static void Try(IReadOnlyList<WeaponFrame> frames, IReadOnlyList<CarbinePart> parts, IReadOnlyList<CarbineExample> examples) => Tried.Value = (frames, parts, examples);

    /// <summary>The examples of one weapon, in order; a draft's are drafts themselves.</summary>
    public static IReadOnlyList<CarbineExample> ExamplesOf(WeaponFrame frame) => [.. (DraftFrames.Contains(frame) ? DraftExamples : Examples).Where(e => e.Frame == frame)];

    /// <summary>The standard carbine's parts.</summary>
    public static CarbineParts Standard => Examples[0].Parts;

    /// <summary>The parts that are offered for a slot, in order: not the retired.</summary>
    public static IReadOnlyList<CarbinePart> In(CarbineSlot slot) => [.. All.Where(p => p.Slot == slot && !p.IsRetired)];

    /// <summary>The parts that are offered for a slot of a frame, in order: those that it <see cref="WeaponFrame.Takes"/>, drafts too, or else all that are offered but those that ask to be named; none where it has no such slot.</summary>
    public static IReadOnlyList<CarbinePart> In(WeaponFrame frame, CarbineSlot slot)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return Offered(frame.Takes is null ? All : KnownParts, frame, slot);
    }

    /// <summary>The same out of other parts than those that are in the lists today.</summary>
    internal static IReadOnlyList<CarbinePart> Offered(IEnumerable<CarbinePart> of, WeaponFrame frame, CarbineSlot slot) =>
        frame.Slots.Contains(slot) ? [.. of.Where(p => p.Slot == slot && !p.IsRetired && Takes(frame, p))] : [];

    /// <summary>Whether a part goes on a frame at all, as far as the two say it: the frame names it, or takes what does not ask to be named.</summary>
    internal static bool Takes(WeaponFrame frame, CarbinePart part) => frame.Takes?.Contains(part.Key) ?? !part.IsOnlyWhereNamed;

    /// <summary>
    /// The part that a slot has when nothing is said of it, by its key and not by its place in the list: a carbine that was stored
    /// before the slot was there has this one for ever, also when it is retired.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The slot is none.</exception>
    public static CarbinePart Default(CarbineSlot slot) => Find(FirstKeys.TryGetValue(slot, out var key) ? key
        : throw new ArgumentOutOfRangeException(nameof(slot), slot, "No default part is given for the slot."));

    /// <summary>The part with that key, retired, a draft or neither.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static CarbinePart Find(string key) =>
        KnownParts.FirstOrDefault(p => p.Key == key) ?? throw new ArgumentException($"There is no part '{key}'.", nameof(key));

    /// <summary>The frame with that key, retired, a draft or neither.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static WeaponFrame FindFrame(string key) =>
        KnownFrames.FirstOrDefault(f => f.Key == key) ?? throw new ArgumentException($"There is no frame '{key}'.", nameof(key));

    /// <summary>The finish with that key, retired or not.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static CarbineFinish FindFinish(string key) =>
        AllFinishes.FirstOrDefault(f => f.Key == key) ?? throw new ArgumentException($"There is no finish '{key}'.", nameof(key));
}

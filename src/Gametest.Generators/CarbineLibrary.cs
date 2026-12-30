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
/// </remarks>
public static class CarbineLibrary
{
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
        // DRILL 19: the green paint is a warm brown. The form is the same, so only the lit sheet can change.
        new("finish-green", "green") { Paint = new("#8a5a3c", 0.8f), Spine = new("#363b32", 0.8f) },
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

    /// <summary>The examples of one weapon, in order.</summary>
    public static IReadOnlyList<CarbineExample> ExamplesOf(WeaponFrame frame) => [.. Examples.Where(e => e.Frame == frame)];

    /// <summary>The standard carbine's parts.</summary>
    public static CarbineParts Standard => Examples[0].Parts;

    /// <summary>The parts that are offered for a slot, in order: not the retired.</summary>
    public static IReadOnlyList<CarbinePart> In(CarbineSlot slot) => [.. All.Where(p => p.Slot == slot && !p.IsRetired)];

    /// <summary>
    /// The part that a slot has when nothing is said of it, by its key and not by its place in the list: a carbine that was stored
    /// before the slot was there has this one for ever, also when it is retired.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The slot is none.</exception>
    public static CarbinePart Default(CarbineSlot slot) => Find(slot switch
    {
        CarbineSlot.Stock => "stock-hook",
        CarbineSlot.Handguard => "handguard-open",
        CarbineSlot.Sight => "sight-tube",
        CarbineSlot.Muzzle => "muzzle-rings",
        CarbineSlot.Feed => "feed-box",
        CarbineSlot.Grip => "grip-plain",
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "No default part is given for the slot."),
    });

    /// <summary>The part with that key, retired or not.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static CarbinePart Find(string key) =>
        All.FirstOrDefault(p => p.Key == key) ?? throw new ArgumentException($"There is no part '{key}'.", nameof(key));

    /// <summary>The frame with that key, retired or not.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static WeaponFrame FindFrame(string key) =>
        AllFrames.FirstOrDefault(f => f.Key == key) ?? throw new ArgumentException($"There is no frame '{key}'.", nameof(key));

    /// <summary>The finish with that key, retired or not.</summary>
    /// <exception cref="ArgumentException">There is none.</exception>
    public static CarbineFinish FindFinish(string key) =>
        AllFinishes.FirstOrDefault(f => f.Key == key) ?? throw new ArgumentException($"There is no finish '{key}'.", nameof(key));
}

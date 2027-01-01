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

    /// <summary>What holds the cartridges and brings them in, wherever it sits: a magazine, or a cell.</summary>
    Feed,

    /// <summary>What the right hand holds.</summary>
    Grip,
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
    /// Whether it goes only on a frame that names it in <see cref="WeaponFrame.Takes"/>: it is made for a hand that holds alone, or has been tried on no other weapon. One that takes all that is offered is not offered it.
    /// </summary>
    public bool IsOnlyWhereNamed { get; init; }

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
    /// How far fore and aft of the receiver's middle a sight's foot covers the rail, in millimetres. The rail has no
    /// teeth there.
    /// </summary>
    public double BareRail { get; private init; }

    /// <summary>
    /// How high over the receiver's top a sight's own line goes, in millimetres, where the sight is fixed straight on the body and asks for no rail; null when it stands on the rail and its line is as high as the size
    /// says. Nobody comes down to a low line with a stock at the shoulder.
    /// </summary>
    public double? LowLine { get; private init; }

    /// <summary>How high over the bore the line of sight goes with this sight.</summary>
    public double SightAxis(CarbineLayout m)
    {
        ArgumentNullException.ThrowIfNull(m);
        return LowLine is { } low ? m.Top + low : m.SightAxis;
    }

    /// <summary>How near the rear end of a sight the eye comes at the nearest, in millimetres.</summary>
    public double EyeRelief { get; private init; }

    /// <summary>How far behind the muzzle the barrel itself ends, in millimetres, inside the muzzle's part.</summary>
    public double BarrelBehindMuzzle { get; private init; }

    /// <summary>Whether a stock is one whole piece, whose belly a grip can run on into.</summary>
    public bool JoinsGrip { get; private init; }

    /// <summary>What a feed tells beside its form; null for the parts of the other slots.</summary>
    public CarbineFeed? Feeding { get; private init; }

    /// <summary>The other slots whose room it goes into. What it meets there is asked by <see cref="CarbineFit"/>, and with some of their parts it does not fit.</summary>
    public IReadOnlyList<CarbineSlot> Shares { get; private init; } = [];

    /// <summary>Whether the right hand holds with its wrist further out, for the forearm to go clear of it: see <see cref="WeaponHandling.Turned"/>.</summary>
    public bool TurnsHand { get; private init; }

    /// <summary>How many degrees a grip leans, with its foot to the rear; null when it leans as the measures say. The hand that closes on it leans as much.</summary>
    public Func<CarbineLayout, double>? Leans { get; private init; }

    /// <summary>How much further down the hand holds a grip than its frame asks for, in millimetres: where it stands upright the middle finger is else in the trigger's guard.</summary>
    public double HeldLower { get; private init; }

    /// <summary>
    /// Why it cannot be on a weapon of this layout with these parts, in words such as a player reads, or null when it can; for what is not seen in the form. What is in the
    /// way of what is found by <see cref="CarbineFit"/>, and need not be told here.
    /// </summary>
    public Func<CarbineLayout, CarbineParts, string?> Refuses { get; private init; } = (_, _) => null;

    /// <summary>A stock, which may lengthen the spine to carry it.</summary>
    public static CarbinePart Stock(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        Func<CarbineLayout, IEnumerable<SpineSection>>? spine = null,
        bool joinsGrip = false) =>
        new(CarbineSlot.Stock, key, name, build, wears) { Spine = spine ?? (_ => []), JoinsGrip = joinsGrip };

    /// <summary>A handguard, which may lengthen the spine, and says what the hand lies against if that is not its lowest.</summary>
    public static CarbinePart Handguard(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        Func<CarbineLayout, IEnumerable<SpineSection>>? spine = null,
        string? heldBy = null) =>
        new(CarbineSlot.Handguard, key, name, build, wears) { Spine = spine ?? (_ => []), HeldBy = heldBy };

    /// <summary>
    /// A sight, with how much of the rail its foot covers, and how near the eye may come: the more it magnifies, the further off. One that is fixed on the body itself tells how high over that its own line goes, and is not for
    /// what has a stock.
    /// </summary>
    public static CarbinePart Sight(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        double bareRail,
        double eyeRelief = 60,
        double? lowLine = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bareRail);
        ArgumentOutOfRangeException.ThrowIfNegative(eyeRelief);
        return new(CarbineSlot.Sight, key, name, build, wears)
        {
            BareRail = bareRail,
            EyeRelief = eyeRelief,
            LowLine = lowLine,
            // It stands in for "a line of sight too low for that stock", which nobody has measured: today's stocks are all too high for any low line. Whoever makes a short weapon with a low stock asks here how high the cheek
            // comes over the line instead.
            Refuses = (_, parts) => lowLine is not null && parts.Has(CarbineSlot.Stock) ? $"nobody can look along the {name} with a stock at the shoulder" : null,
        };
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

    /// <summary>A feed, with where it goes in and how it comes out. That also says which other slots' room it goes into.</summary>
    public static CarbinePart Feed(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        CarbineFeed feeding,
        bool turnsHand = false,
        Func<CarbineLayout, CarbineParts, string?>? refuses = null)
    {
        ArgumentNullException.ThrowIfNull(feeding);
        return new(CarbineSlot.Feed, key, name, build, wears)
        {
            Feeding = feeding, Shares = CarbineJoint.SharedBy(feeding.Way), TurnsHand = turnsHand, Refuses = refuses ?? ((_, _) => null),
        };
    }

    /// <summary>A grip, whose body called <c>grip</c> is what the hand closes on. It may run on into the stock.</summary>
    public static CarbinePart Grip(
        string key,
        string name,
        Func<CarbineLayout, IEnumerable<TargetPart>> build,
        Func<CarbineLayout, IEnumerable<WearPlace>> wears,
        bool joinsStock = false,
        bool turnsHand = false,
        Func<CarbineLayout, double>? leans = null,
        double heldLower = 0) =>
        new(CarbineSlot.Grip, key, name, build, wears)
        {
            Leans = leans,
            HeldLower = heldLower,
            Shares = joinsStock ? [CarbineSlot.Stock] : [],
            TurnsHand = turnsHand,
            Refuses = (_, parts) => !joinsStock ? null
                : !parts.Has(CarbineSlot.Stock) ? $"the {name} is one piece with the stock, and {parts.HasNo(CarbineSlot.Stock)}"
                : !parts[CarbineSlot.Stock].JoinsGrip ? $"the {name} is one piece with the stock, and the {parts[CarbineSlot.Stock].Name} has nothing for it to run into"
                : null,
        };
}

/// <summary>A choice of one part for each slot that the weapon's frame has. It is stored as its keys.</summary>
public sealed class CarbineParts
{
    private readonly CarbinePart[] chosen;

    // Of what frame they are, for the words that refuse what it has no slot for; those of all six are nobody's.
    private readonly WeaponFrame? frame;

    private CarbineParts(CarbinePart[] chosen, WeaponFrame? frame) => (this.chosen, this.frame) = (chosen, frame);

    /// <summary>The parts, slot by slot.</summary>
    public IReadOnlyList<CarbinePart> All => chosen;

    /// <summary>The parts' keys, slot by slot: what is stored.</summary>
    public IReadOnlyList<string> Keys => [.. chosen.Select(p => p.Key)];

    /// <summary>Whether there is a part for the slot: not where the frame has no such slot.</summary>
    public bool Has(CarbineSlot slot) => chosen.Any(p => p.Slot == slot);

    /// <summary>The part in a slot.</summary>
    /// <exception cref="ArgumentException">There is no such slot; the message says so of the frame.</exception>
    public CarbinePart this[CarbineSlot slot] => Array.Find(chosen, p => p.Slot == slot) ?? throw new ArgumentException(HasNo(slot), nameof(slot));

    /// <summary>That there is no such slot, in words such as a player reads.</summary>
    internal string HasNo(CarbineSlot slot) => WeaponFrame.HasNo(frame?.Name ?? "weapon", slot);

    /// <summary>What the feed tells of itself, which the frame gives way for.</summary>
    public CarbineFeed Feeding => this[CarbineSlot.Feed].Feeding!;

    /// <summary>Whether one of them asks for the right hand to be turned: see <see cref="WeaponHandling.Turned"/>.</summary>
    public bool TurnsHand => chosen.Any(p => p.TurnsHand);

    /// <summary>What a frame has when nothing is said of its parts: <see cref="WeaponFrame.First"/>.</summary>
    public static CarbineParts FirstOf(WeaponFrame frame) => StoredOn(frame, []);

    /// <summary>The choice of these parts for a weapon with all six slots, in any order.</summary>
    /// <exception cref="ArgumentException">There is not just one part for each slot.</exception>
    public static CarbineParts Of(params IEnumerable<CarbinePart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        CarbinePart[] chosen = [.. parts.OrderBy(p => p.Slot)];
        return chosen.Select(p => p.Slot).SequenceEqual(Enum.GetValues<CarbineSlot>())
            ? new CarbineParts(chosen, null)
            : throw new ArgumentException($"A carbine has one part for each slot, not {string.Join(", ", chosen.Select(p => p.Name))}.", nameof(parts));
    }

    /// <summary>The choice of these parts for a frame, in any order.</summary>
    /// <exception cref="ArgumentException">There is not just one part for each slot that the frame has.</exception>
    public static CarbineParts On(WeaponFrame frame, params IEnumerable<CarbinePart> parts)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(parts);
        var choice = new CarbineParts([.. parts.OrderBy(p => p.Slot)], frame);
        return choice.All.Select(p => p.Slot).SequenceEqual(frame.Slots)
            ? choice
            : throw new ArgumentException(frame.WhyNotFor(choice) ?? $"the {frame.Name} has one part for each slot, not {choice}", nameof(parts));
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

    /// <summary>The same for a frame: a slot that has none of them gets the part that the frame has there at first.</summary>
    /// <exception cref="ArgumentException">No part has one of the keys, two of them are for one slot, one is for a slot that the frame does not have, or the frame does not tell a part of its own that it takes.</exception>
    public static CarbineParts StoredOn(WeaponFrame frame, params IEnumerable<string> keys)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(keys);
        CarbinePart[] known = [.. keys.Select(CarbineLibrary.Find)];
        return On(frame, known.Concat(frame.Slots.Where(slot => known.All(p => p.Slot != slot)).Select(slot => CarbineLibrary.Find(frame.FirstIn(slot)))));
    }

    /// <summary>The same choice but for one slot: the one that this part fits.</summary>
    /// <exception cref="ArgumentException">There is no such slot; the message says so of the frame.</exception>
    public CarbineParts With(CarbinePart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return Has(part.Slot) ? new CarbineParts([.. chosen.Select(p => p.Slot == part.Slot ? part : p)], frame) : throw new ArgumentException(HasNo(part.Slot), nameof(part));
    }

    /// <summary>The parts' names, slot by slot.</summary>
    public override string ToString() => string.Join(", ", chosen.Select(p => p.Name));
}

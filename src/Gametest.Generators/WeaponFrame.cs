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
/// which parts may lengthen, the <c>barrel</c>, which ends where the muzzle's part says, and the <c>rail</c>, which may be left out under a sight that is fixed on the body itself
/// (<see cref="CarbinePart.LowLine"/>). The two that the parts begin
/// inside are the <c>stock band</c> and the <c>handguard band</c>. All five fill the joints' sockets. A frame gives away its magazine and its grip: the first part of either
/// slot is the frame's own, and is made as its <see cref="WeaponPlaces"/> say. What there is under the receiver, and whether there is a port, is as the feed asks.
/// <para>
/// <b>Which slots it has.</b> All six, unless it says otherwise in <see cref="Slots"/>: what is held in one hand has no stock and no handguard. Such a frame gives its layout no <see cref="WeaponReach"/>, says what each
/// slot has at first and which parts have been tried on it, and has no bands. Nothing is put in the place of a slot that is not there: it has no part, no joint and no room, and whoever asks for it is refused in words.
/// </para>
/// <para>
/// <b>Where it ends.</b> The sizes are within what <see cref="WeaponSize.Checked"/> tells: for a long weapon from the carbine's least to the rifle's most, and its <see cref="WeaponReach"/> leaves 117 mm of the barrel
/// bare; for one without a stock and a handguard those of a pistol. Outside that the layout refuses it, and says why.
/// </para>
/// </remarks>
/// <param name="Key">What it is called where a weapon is stored, such as <c>frame-carbine</c>. Like a part's key it is for ever.</param>
/// <param name="Name">What it is, as it is shown. It may be changed.</param>
public sealed record WeaponFrame(string Key, string Name)
{
    /// <summary>How large its weapons are.</summary>
    public required WeaponRange Range { get; init; }

    /// <summary>
    /// The slots that it has, in their order: all six, unless something else is said. A stock and a handguard are there both or not at all, and the other four always: nothing else has been tried.
    /// </summary>
    /// <exception cref="ArgumentException">They are others.</exception>
    public IReadOnlyList<CarbineSlot> Slots { get; init => field = Tried(value); } = Enum.GetValues<CarbineSlot>();

    /// <summary>The key of the part that each slot has when nothing is said of it: the library's, unless something else is said, and then of every slot that it has.</summary>
    public IReadOnlyDictionary<CarbineSlot, string> First { get => field ?? CarbineLibrary.FirstKeys; init; }

    /// <summary>The keys of the parts that have been tried on it, and that alone go on it; null means all that are offered but those that ask to be named (<see cref="CarbinePart.IsOnlyWhereNamed"/>).</summary>
    public IReadOnlySet<string>? Takes { get; init; }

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
        AskSlots(parts);
        var (m, made) = (Layout(size), finish ?? CarbineLibrary.AllFinishes[0]);
        // Without a stock nothing is one piece with it, and the body is made of what it says itself.
        var stock = parts.Has(CarbineSlot.Stock) ? parts[CarbineSlot.Stock].Build(m).Select(b => (Treatment?)b.Treatment).First() : null;
        return [.. Build(m, parts, made), .. parts.All.SelectMany(p => p.Build(m)).Select(made.On).Select(b => b.Finished == FinishedAs.Stock ? b with { Treatment = stock ?? b.Treatment } : b)];
    }

    /// <summary>All the places where a weapon is worn, in the same order.</summary>
    public IReadOnlyList<WearPlace> WornPlaces(WeaponSize size, CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(size);
        AskSlots(parts);
        var m = Layout(size);
        return [.. Wears(m, parts), .. parts.All.SelectMany(p => p.Wears(m))];
    }

    /// <summary>Why a choice is not one for this frame, in words, or null when it has a part for each of its slots and for no other.</summary>
    internal string? WhyNotFor(CarbineParts parts) =>
        parts.All.Where(p => !Slots.Contains(p.Slot)).Select(p => HasNo(Name, p.Slot)).FirstOrDefault()
        ?? Slots.Where(slot => !parts.Has(slot)).Select(slot => $"the {Name} has a {Word(slot)}, and no part is told for it").FirstOrDefault();

    /// <summary>The key of the part that a slot has at first.</summary>
    /// <exception cref="ArgumentException">The frame tells none, or one that it does not take.</exception>
    internal string FirstIn(CarbineSlot slot) =>
        !First.TryGetValue(slot, out var key) ? throw new ArgumentException($"the {Name} has a {Word(slot)}, and does not say which part it has there at first", nameof(slot))
        : Takes?.Contains(key) == false ? throw new ArgumentException($"the {Name} has the part '{key}' at first, and does not take it", nameof(slot))
        : key;

    /// <summary>That there is no such slot, as it is said wherever it is asked for.</summary>
    internal static string HasNo(string name, CarbineSlot slot) => $"the {name} has no {Word(slot)}";

    internal static string Word(CarbineSlot slot) => slot.ToString().ToLowerInvariant();

    private void AskSlots(CarbineParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (WhyNotFor(parts) is { } why)
        {
            throw new ArgumentException(why, nameof(parts));
        }
    }

    private static CarbineSlot[] Tried(IReadOnlyList<CarbineSlot> slots)
    {
        ArgumentNullException.ThrowIfNull(slots);
        CarbineSlot[] ordered = [.. slots.Order()];
        var all = Enum.GetValues<CarbineSlot>();
        return ordered.SequenceEqual(all) || ordered.SequenceEqual(all.Where(slot => slot is not (CarbineSlot.Stock or CarbineSlot.Handguard)))
            ? ordered
            : throw new ArgumentException($"A frame has all the slots, or all but the stock and the handguard: not {string.Join(", ", ordered.Select(Word))}.", nameof(slots));
    }
}

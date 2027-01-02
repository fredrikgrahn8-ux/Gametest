using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows of what stands open beside the bag, made into what the screen needs, and what its presses send.</summary>
public static partial class GuiMatch
{
    /// <summary>
    /// How long the server may say nothing of what is open beside the bag, in milliseconds: it tells once a second. After that it is
    /// shut here, since a server that fell, or handed the player over, says nothing of it.
    /// </summary>
    public const long BesideSilentMs = 5_000;

    /// <summary>What the bag opens with beside it where the player stands: the open silo within reach, also an empty one; none for nothing.</summary>
    /// <param name="sees">What the client knows.</param>
    public static BesideKind StandsBeside(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return sees is { HasSilo: true, Job.Carried: not null } && IsLifted(sees.Job) && Silo.InReach(sees.XCm, sees.ZCm) ? BesideKind.Silo : BesideKind.None;
    }

    /// <summary>Whether something is open beside the bag: only with the bag, and for as long as the server tells of it.</summary>
    /// <param name="sees">What the client knows.</param>
    public static bool IsBesideOpen(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return OpenBeside(sees) is not null;
    }

    /// <summary>The first filled square beside the bag, which is chosen when it opens; null when nothing lies there, or it is shut.</summary>
    /// <param name="sees">What the client knows.</param>
    public static int? FirstBeside(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return BoxOf(sees).Select(s => (int?)s.Index).FirstOrDefault();
    }

    /// <summary>The things that lie beside the bag, for <see cref="BagSlots"/> to give each a square that it keeps while the box is open.</summary>
    /// <param name="told">What the server tells.</param>
    public static IReadOnlyList<ThingCarried> ThingsBeside(BesideNow told)
    {
        ArgumentNullException.ThrowIfNull(told);
        return [.. told.Things.Select((t, i) => RecipeOf(t.Recipe) is { } recipe ? new ThingCarried(t.Id, recipe, GearPlace.None, told.ChargesWh.ElementAtOrDefault(i)) : null).OfType<ThingCarried>()];
    }

    /// <summary>
    /// What is sent when a square goes over to the other side: a press for each thing of a pile, or one for ore. Which of a pile there
    /// is no room for the server says.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="spot">The square, by <see cref="Spots"/>.</param>
    /// <param name="count">How much of it: that much ore, or the first so many of a pile; 0 for all.</param>
    /// <returns>The presses; none for a square where nothing lies, also when a number was asked for, and when nothing is open beside the bag.</returns>
    public static IReadOnlyList<BesidePress> ToCross(ClientSees sees, int spot, int count = 0)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (OpenBeside(sees) is not { } open || LiesAt(sees, spot) is not { } lies)
        {
            return [];
        }

        // Out of the silo a press for no number is for all the ore there is, which is what 0 asks for: how much of it fits the server settles.
        var way = (byte)(Spots.IsInBag(spot) ? BesideDo.In : BesideDo.Out);
        return lies.Kind is null
            ? count > 0 && lies.Ore < 1 ? [] : [new(way, open.Kind, open.Holder, Ore: count > 0 ? Math.Min(count, lies.Ore) : Spots.IsInBag(spot) ? lies.Ore : 0)]
            : [.. lies.Ids.Take(count > 0 ? count : lies.Ids.Count).Select(id => new BesidePress(way, open.Kind, open.Holder, id))];
    }

    /// <summary>Whether a press for ore still moves anything: ore lies on the side it comes from, and the other has room for some.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="press">The press.</param>
    public static bool StillMoves(ClientSees sees, BesidePress press)
    {
        ArgumentNullException.ThrowIfNull(sees);
        ArgumentNullException.ThrowIfNull(press);
        return OpenBeside(sees) is { } open && (press.Do == (byte)BesideDo.Out
            ? open.Ore > 0 && RoomForOre(sees) > 0
            : sees.Ore > 0 && open.Ore < Silo.Ore);
    }

    /// <summary>How much more ore the bag has room for.</summary>
    /// <param name="sees">What the client knows.</param>
    internal static int RoomForOre(ClientSees sees) => Backpack.RoomForOre([.. InBag(sees).Select(c => Packed.Of(c.Recipe))], sees.Ore);

    /// <summary>
    /// What is sent when all that fits is taken out of what stands beside the bag: the things first, as out of a backpack that lies there, and
    /// then ore up to the brim. The ore's press goes before theirs, with a number that leaves them their room: a player with a thing on its way
    /// is refused ore. Where no ore fits there is no press for it, since 0 asks for all of it.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <returns>The presses; none when nothing is open there or would move, and while something of the player's own is on its way.</returns>
    public static IReadOnlyList<BesidePress> ToTakeAll(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (sees.IsCrossing || OpenBeside(sees) is not { } open)
        {
            return [];
        }

        var fits = WhatFitsOf(sees, open);
        BesidePress Out(int thing, int ore) => new((byte)BesideDo.Out, open.Kind, open.Holder, thing, ore);
        return [.. fits.Ore > 0 ? [Out(0, fits.Ore)] : Array.Empty<BesidePress>(), .. fits.Things.Select(id => Out(id, 0))];
    }

    /// <summary>
    /// What is sent when a square of the bag is thrown away, once the player has said yes: a message for each thing of a pile, or one for
    /// ore. The cell that the lamp draws from stays (<see cref="GoesAway"/>).
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="spot">The square, by <see cref="Spots"/>.</param>
    /// <returns>The messages; none for a square where nothing lies that can be thrown away, and for one that is not the bag's.</returns>
    public static IReadOnlyList<ThrowAway> ToThrow(ClientSees sees, int spot)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return GoesAway(sees, spot) is not { } goes ? []
            : goes.Kind is null ? [new(0, goes.Ore)]
            : [.. goes.Ids.Select(id => new ThrowAway(id))];
    }

    /// <summary>
    /// What of a square of the bag can be thrown away, which is what the question names: all that lies there but the cell that the lamp
    /// draws from, which the server would refuse. Null when that is nothing. What the client knows of the lamp can be a moment old; the
    /// server decides.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="spot">The square, by <see cref="Spots"/>.</param>
    internal static BagSlot? GoesAway(ClientSees sees, int spot)
    {
        if (!Spots.IsInBag(spot) || LiesAt(sees, spot) is not { } lies)
        {
            return null;
        }

        var goes = lies with { Ids = [.. lies.Ids.Where(id => id != sees.LampThingId)] };
        return goes.Kind is null || goes.Ids.Count > 0 ? goes : null;
    }

    /// <summary>What lies in a square of the bag or beside it, or null.</summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="spot">The square, by <see cref="Spots"/>.</param>
    public static BagSlot? LiesAt(ClientSees sees, int spot) => SlotsOf(sees ?? throw new ArgumentNullException(nameof(sees))).Concat(BoxOf(sees)).FirstOrDefault(s => s.Index == spot);

    /// <summary>
    /// Whether something has come to lie in the square under a pointer that rests there, and is not the chosen thing: a comrade has given it,
    /// or put it in what is open beside the bag. Nobody has pointed at it. What the player has put there is the chosen one.
    /// </summary>
    /// <param name="before">What the client knew at the last look.</param>
    /// <param name="now">What it knows now.</param>
    /// <param name="under">The square under the pointer, by <see cref="Spots"/>, or null for none.</param>
    public static bool CameUnder(ClientSees before, ClientSees now, int? under)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        return under is { } spot && spot != now.ChosenSlot && LiesAt(before, spot) is null && LiesAt(now, spot) is not null;
    }

    /// <summary>Whether the newest that was told says that something is open, and is not so old that the server has fallen silent about it.</summary>
    /// <param name="told">What was told, or null.</param>
    /// <param name="atMs">When.</param>
    /// <param name="nowMs">The time.</param>
    internal static bool IsTold(BesideNow? told, long atMs, long nowMs) => told is { Kind: (byte)BesideKind.Silo } && nowMs - atMs < BesideSilentMs;

    // What is open: only with the bag, and for as long as the server tells of it.
    private static BesideNow? OpenBeside(ClientSees sees) =>
        sees.BagOpen && IsTold(sees.Beside, sees.BesideAtMs, sees.NowMs) ? sees.Beside : null;

    private static BesideHere? BesideOf(ClientSees sees)
    {
        if (OpenBeside(sees) is not { } open)
        {
            return null;
        }

        var takesAll = ToTakeAll(sees).Count > 0;
        // As the server counts: what is on its way out of the bag goes along no more.
        var more = Math.Max(0, Locker.MostAlong - sees.Carried.Count(c => CountsAlong(sees, c.Id) && !sees.GoesOut.Contains(c.Id)));
        var box = BoxOf(sees);
        return new((BesideKind)open.Kind, [.. BagSlotHere.Of(box, ThingsBeside(open)).Zip(box, (here, lies) => here with { GoAlong = lies.Kind is null ? null : GoAlong(lies.Ids) })])
        {
            // What is asked or hangs is of what lies here, and the button beside it would take that too.
            TakesAll = takesAll && sees.Asks is null && sees.Hangs is null,
            Stays = takesAll || sees.IsCrossing ? RestStays.None : WhatFitsOf(sees, open).Stays,
        };

        // Those that do not count, and of those that do as many as there is left of the two.
        int GoAlong(IReadOnlyList<int> ids) => ids.Count - Math.Max(0, ids.Count(id => CountsAlong(sees, id)) - more);
    }

    // By id, and without what has no square there, which nobody could be told of.
    private static Fitting WhatFitsOf(ClientSees sees, BesideNow open) =>
        WhatFits(sees, [.. open.Things.Where(t => RecipeOf(t.Recipe) is not null).OrderBy(t => t.Id)], open.Ore);

    // All the ore has the first square, whether there is any or not, and the things those after it.
    private static List<BagSlot> BoxOf(ClientSees sees)
    {
        if (OpenBeside(sees) is not { } open)
        {
            return [];
        }

        var things = ThingsBeside(open);
        var there = things.Select(t => t.Id).ToHashSet();
        var slots = sees.BesideSlots.Count > 0 ? sees.BesideSlots : new BagSlots().Look(things, 0);
        return
        [
            .. open.Ore > 0 ? [new BagSlot(Spots.BoxFirst, null, [], open.Ore)] : Array.Empty<BagSlot>(),
            .. slots.Select(s => s with { Index = Spots.BoxFirst - 1 - s.Index, Ids = [.. s.Ids.Where(there.Contains)] }).Where(s => s.Ids.Count > 0 && Spots.IsBeside(s.Index)),
        ];
    }
}

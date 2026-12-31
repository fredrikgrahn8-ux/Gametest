using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What the window sends over between the bag and what is open beside it, one press after the other, and what it has not had the answer to. The
/// server refuses a player ore while anything of its own is on its way, so ore that is clicked on then waits here for its turn; a thing goes at once.
/// What lies in a square goes over once, however often it is clicked on. Ore that is thrown away is on its way out of its square too. While anything is on its way or waits, nothing is offered or said that hangs on
/// what the bag holds (<see cref="BesideHere.TakesAll"/>, <see cref="BesideHere.Stays"/>). The server and the ledger know nothing of it. Not thread-safe.
/// </summary>
public sealed class CrossingLine
{
    /// <summary>How many presses wait at most: with the one on its way that is all the ore there is, by the square.</summary>
    public const int MostWaiting = 3;

    /// <summary>How long an answer is waited for, in milliseconds from when the press was sent: a server that fell, or handed the player over, gives none.</summary>
    public const long SilentMs = 3_000;

    // The things on their way, by id.
    private readonly Dictionary<int, ThingOnItsWay> things = [];

    // The ore on its way, and that which waits, in its order. One is on its way at a time, but for a throw, which goes at once behind another.
    private readonly List<OreOnItsWay> ore = [];
    private readonly List<OreClicked> waits = [];

    /// <summary>Whether something is on its way or waits.</summary>
    public bool IsBusy => IsAnyOnItsWay || waits.Count > 0;

    /// <summary>The things on their way into the bag.</summary>
    public IReadOnlyList<CrateRecipe> ComesOver => [.. things.Where(t => t.Value.IsOut).OrderBy(t => t.Key).Select(t => t.Value.Recipe).OfType<CrateRecipe>()];

    /// <summary>The ids of the things on their way out of the bag: the server counts them no more among the two that go along.</summary>
    public IReadOnlyList<int> GoesOut => [.. things.Where(t => !t.Value.IsOut).Select(t => t.Key).Order()];

    private bool IsAnyOnItsWay => things.Count > 0 || ore.Exists(o => o.IsWaitedFor);

    /// <summary>
    /// Something is to go over. A thing goes at once, unless that same one is on its way. Ore goes when nothing is on its way, and else it waits. It
    /// counts for what its square holds less what of that is on its way or waits already; when that is nothing, or enough wait, it is forgotten.
    /// </summary>
    /// <param name="presses">The presses.</param>
    /// <param name="sees">What the client knows, as the screen shows it.</param>
    /// <param name="nowMs">The time.</param>
    /// <param name="from">The bag's square that ore goes in from, by <see cref="Spots"/>; without it all the bag's ore counts as one. Ore out is always of the silo's one square.</param>
    /// <returns>What is to be sent now.</returns>
    public IReadOnlyList<BesidePress> Presses(IReadOnlyList<BesidePress> presses, ClientSees sees, long nowMs, int? from = null)
    {
        ArgumentNullException.ThrowIfNull(presses);
        ArgumentNullException.ThrowIfNull(sees);
        EndTheSilent(nowMs);
        var there = sees.Beside is { } beside ? GuiMatch.ThingsBeside(beside) : [];
        List<BesidePress> goes = [];
        foreach (var press in presses)
        {
            var isOut = press.Do == (byte)BesideDo.Out;
            if (press.Thing != 0)
            {
                if (things.TryAdd(press.Thing, new(isOut, there.FirstOrDefault(t => t.Id == press.Thing)?.Recipe, nowMs)))
                {
                    goes.Add(press);
                }
            }
            else if (Counts(press, isOut, sees, from) is { Of.Most: > 0 } clicked)
            {
                if (!IsBusy)
                {
                    goes.Add(Sends(clicked, sees, nowMs));
                }
                else if (waits.Count < MostWaiting)
                {
                    waits.Add(clicked);
                }
            }
        }

        return goes;
    }

    /// <summary>
    /// A square of the bag is to be thrown away for good, which goes at once. Not what is on its way out of that square or waits to be, which
    /// looks as if it lay there until the answer has come: ore has no names, and other ore would go in its place.
    /// </summary>
    /// <param name="away">What is sent (<see cref="GuiMatch.ToThrow"/>).</param>
    /// <param name="sees">What the client knows, as the screen shows it.</param>
    /// <param name="nowMs">The time.</param>
    /// <param name="from">The bag's square, by <see cref="Spots"/>.</param>
    /// <returns>What is to be sent now.</returns>
    public IReadOnlyList<ThrowAway> Throws(IReadOnlyList<ThrowAway> away, ClientSees sees, long nowMs, int from)
    {
        ArgumentNullException.ThrowIfNull(away);
        ArgumentNullException.ThrowIfNull(sees);
        EndTheSilent(nowMs);
        var isOreGoing = ore.Select(o => o.Of).Concat(waits.Select(w => w.Of)).Any(o => !o.IsOut && o.From == from);
        IReadOnlyList<ThrowAway> stillThere = [.. away.Where(a => a.Thing == 0 ? !isOreGoing : !things.ContainsKey(a.Thing))];
        if (stillThere.Sum(a => a.Ore) is > 0 and var goes)
        {
            ore.Add(new(new(false, from, goes), sees.Ore, null, nowMs));
        }

        return stillThere;
    }

    /// <summary>
    /// Once a picture: the next that waits, when nothing is on its way any more. How much it moves is settled here, and one that would move nothing is
    /// forgotten without a word. All that wait are forgotten when nothing is open beside the bag, and when what is on its way has not been answered in time.
    /// </summary>
    /// <param name="sees">What the client knows now.</param>
    /// <param name="nowMs">The time.</param>
    /// <returns>What is to be sent now.</returns>
    public IReadOnlyList<BesidePress> Look(ClientSees sees, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(sees);
        EndTheSilent(nowMs);
        if (!GuiMatch.IsBesideOpen(sees))
        {
            LetGo();
        }

        while (!IsAnyOnItsWay && waits is [var next, ..])
        {
            waits.RemoveAt(0);
            if (GuiMatch.StillMoves(sees, next.Press))
            {
                return [Sends(next, sees, nowMs)];
            }
        }

        return [];
    }

    /// <summary>
    /// What a press on a square is asked of (<see cref="StackPress"/>, <see cref="BagDrop"/>), and what the window that asks how many of it has to say
    /// (<see cref="StackHand"/>). What of that square is on its way over or waits is not there any more, and has its room on the other side already: so nothing is offered
    /// twice, and the rest of a square goes. Ore out of the silo waits for the things that are on their way out of the bag, and has their room when its turn comes: for it
    /// they are gone too. Within its own side a square is what is seen.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="spot">The square that is pressed, by <see cref="Spots"/>.</param>
    /// <param name="to">Where it is to go, by <see cref="Spots"/>; without it to the other side.</param>
    public ClientSees AsItLands(ClientSees sees, int spot, int? to = null)
    {
        ArgumentNullException.ThrowIfNull(sees);
        var isAcross = to is not { } at || (Spots.IsInBag(spot) ? Spots.IsBeside(at) : Spots.IsInBag(at));
        return !isAcross || sees.Beside is not { } beside ? sees
            : Spots.IsInBag(spot) ? WithoutOfTheBag(sees, beside, spot)
            : WithoutOfTheSilo(sees, beside, spot);
    }

    // Of a square of the bag. What is thrown away out of it is gone too, but comes to lie nowhere.
    private ClientSees WithoutOfTheBag(ClientSees sees, BesideNow beside, int spot)
    {
        var goes = things.Where(t => !t.Value.IsOut).Select(t => t.Key).Intersect(GuiMatch.LiesAt(sees, spot)?.Ids ?? []).ToHashSet();
        var ofSquare = OreGoing(isOut: false, o => o.From == spot);
        var intoTheSilo = OreGoing(isOut: false, _ => true) - ore.Where(o => !o.Of.IsOut).Sum(o => o.HadBeside is { } had ? Math.Clamp(beside.Ore - had, 0, o.Of.Most) : o.Of.Most);
        if (goes.Count == 0 && ofSquare == 0 && intoTheSilo == 0)
        {
            return sees;
        }

        var slots = GuiMatch.SlotsOf(sees);
        var isLess = Math.Min(ofSquare, slots.FirstOrDefault(s => s.Index == spot)?.Ore ?? 0);
        return sees with
        {
            Carried = [.. sees.Carried.Where(c => !goes.Contains(c.Id))],
            Slots = [.. slots.Select(s => s.Index == spot ? s with { Ids = [.. s.Ids.Where(id => !goes.Contains(id))], Ore = s.Ore - isLess } : s).Where(s => s.Kind is null ? s.Ore > 0 : s.Ids.Count > 0)],
            Ore = sees.Ore - isLess,
            Beside = beside with { Ore = beside.Ore + intoTheSilo },
        };
    }

    // Of a square of the silo. The server tells of the silo before it tells of the bag: what has left the one is not in the other for that while.
    private ClientSees WithoutOfTheSilo(ClientSees sees, BesideNow beside, int spot)
    {
        var intoTheBag = OreGoing(isOut: true, _ => true);
        if (spot == Spots.BoxFirst)
        {
            var hasLeft = ore.Where(o => o.Of.IsOut).Sum(o => Math.Clamp((o.HadBeside ?? 0) - beside.Ore, 0, o.Of.Most));
            if (intoTheBag == 0 && things.Values.All(t => t.IsOut))
            {
                return sees;
            }

            bool IsLeft(int id) => !things.TryGetValue(id, out var thing) || thing.IsOut;
            return sees with
            {
                Carried = [.. sees.Carried.Where(c => IsLeft(c.Id))],
                Slots = [.. sees.Slots.Select(s => s with { Ids = [.. s.Ids.Where(IsLeft)] }).Where(s => s.Kind is null || s.Ids.Count > 0)],
                Ore = sees.Ore + intoTheBag,
                Beside = beside with { Ore = Math.Max(0, beside.Ore - intoTheBag + hasLeft) },
            };
        }

        var goes = things.Where(t => t.Value.IsOut).Select(t => t.Key).Intersect(beside.Things.Select(t => t.Id)).ToHashSet();
        if (goes.Count == 0)
        {
            return intoTheBag == 0 ? sees : sees with { Ore = sees.Ore + intoTheBag };
        }

        var stays = beside.Things.Select((t, i) => (Thing: t, Wh: beside.ChargesWh.ElementAtOrDefault(i))).Where(t => !goes.Contains(t.Thing.Id)).ToArray();
        return sees with
        {
            // The squares are those that are seen, also where nobody has given them any yet.
            BesideSlots = sees.BesideSlots.Count > 0 ? sees.BesideSlots : new BagSlots().Look(GuiMatch.ThingsBeside(beside), 0),
            Beside = beside with { Things = [.. stays.Select(t => t.Thing)], ChargesWh = [.. stays.Select(t => t.Wh)] },
            Ore = sees.Ore + intoTheBag,
        };
    }

    // How much ore of one way is on its way or waits.
    private int OreGoing(bool isOut, Func<OreOfSquare, bool> which) => ore.Select(o => o.Of).Concat(waits.Select(w => w.Of)).Where(o => o.IsOut == isOut && which(o)).Sum(o => o.Most);

    /// <summary>
    /// What came of ore: when it was taken the bag with it comes behind. Else that ore is not on its way, and nothing more is asked for. "One at a
    /// time" is what a throw hears that comes behind other ore, which is still on its way then.
    /// </summary>
    /// <param name="told">What the server tells.</param>
    public void Take(Emptied told)
    {
        ArgumentNullException.ThrowIfNull(told);
        if (told.What != (byte)EmptiedWhat.Took)
        {
            if (ore.Count > 0)
            {
                ore.RemoveAt(told.What == (byte)EmptiedWhat.OneAtATime ? ore.Count - 1 : 0);
            }

            LetGo();
        }
        else if (ore is [var way, ..])
        {
            ore[0] = way with { IsTold = true };
        }
    }

    /// <summary>What the bag holds now: a thing that has come or gone is there, and so is ore. A refusal does not say of
    /// what thing it is, and nothing is waited for after it; but it is never of ore, and that which goes out of the bag still goes from its square.</summary>
    /// <param name="now">What the server tells.</param>
    /// <returns>The bag's square that ore has now gone in from, which <see cref="BagSlots.OreGoesFrom"/> is told of; null when that is not what it says.</returns>
    public int? Take(BackpackNow now)
    {
        ArgumentNullException.ThrowIfNull(now);
        if (now.Refusal != 0)
        {
            things.Clear();
            ore.RemoveAll(o => o.Of.IsOut);
            for (var i = 0; i < ore.Count; i++)
            {
                ore[i] = ore[i] with { IsWaitedFor = false };
            }

            LetGo();
            return null;
        }

        var carried = (now.Carried ?? []).Select(c => c.Id).ToHashSet();
        foreach (var id in things.Where(t => carried.Contains(t.Key) == t.Value.IsOut).Select(t => t.Key).ToArray())
        {
            things.Remove(id);
        }

        if (ore is [var way, ..] && (way.Of.IsOut ? way.IsTold : now.Ore < way.Had))
        {
            ore.RemoveAt(0);
            if (ore is [var behind, ..])
            {
                ore[0] = behind with { Had = now.Ore };
            }

            return way.Of.From;
        }

        return null;
    }

    /// <summary>Two squares of the bag have changed places (<see cref="BagSlots.Move"/>): what was clicked on in either is followed.</summary>
    /// <param name="from">The one.</param>
    /// <param name="to">The other.</param>
    public void Moves(int from, int to)
    {
        OreOfSquare Follows(OreOfSquare of) => of.From == from ? of with { From = to } : of.From == to ? of with { From = from } : of;
        for (var i = 0; i < ore.Count; i++)
        {
            ore[i] = ore[i] with { Of = Follows(ore[i].Of) };
        }

        for (var i = 0; i < waits.Count; i++)
        {
            waits[i] = waits[i] with { Of = Follows(waits[i].Of) };
        }
    }

    /// <summary>What waits is forgotten: the box or the bag has shut, the player has fallen, or the keys have gone to another window. What is on its way is the ledger's, and is still waited for.</summary>
    public void LetGo() => waits.Clear();

    // What a press for ore counts for: at most what its square holds of what has not been clicked on before.
    private OreClicked Counts(BesidePress press, bool isOut, ClientSees sees, int? from)
    {
        var square = isOut ? null : from;
        var holds = isOut ? OreBeside(sees) : from is not { } spot ? sees.Ore : GuiMatch.LiesAt(sees, spot) is { Kind: null } lies ? lies.Ore : 0;
        var before = OreGoing(isOut, o => o.From == square);
        var asks = isOut && press.Ore < 1 ? holds : press.Ore;
        return new(press, new(isOut, square, Math.Min(asks, holds - before)));
    }

    // What was clicked on, or what that side holds now when it is less. A press for all of it asks for 0 as before, but not when more has come to lie
    // there than was clicked on. Out of the silo no more is on its way than the bag has room for, and what stays there can be clicked on again; a square of
    // the bag has gone, whatever the silo had room for of it.
    private BesidePress Sends(OreClicked clicked, ClientSees sees, long nowMs)
    {
        var of = clicked.Of;
        var holds = of.IsOut ? OreBeside(sees) : sees.Ore;
        var most = Math.Min(of.Most, holds);
        ore.Add(new(of with { Most = of.IsOut ? Math.Min(most, GuiMatch.RoomForOre(sees)) : most }, sees.Ore, OreBeside(sees), nowMs));
        return clicked.Press.Ore < 1 && holds <= of.Most ? clicked.Press : clicked.Press with { Ore = most };
    }

    private void EndTheSilent(long nowMs)
    {
        var silent = things.Where(t => nowMs - t.Value.SentAtMs >= SilentMs).Select(t => t.Key).ToArray();
        bool IsSilent(OreOnItsWay way) => nowMs - way.SentAtMs >= SilentMs;
        var isOreSilent = ore.Exists(o => o.IsWaitedFor && IsSilent(o));
        ore.RemoveAll(IsSilent);
        if (silent.Length > 0 || isOreSilent)
        {
            foreach (var id in silent)
            {
                things.Remove(id);
            }

            LetGo();
        }
    }

    private static int OreBeside(ClientSees sees) => sees.Beside?.Ore ?? 0;

    // Out of the silo or out of the bag, the bag's square, and how much of what lies there it is.
    private sealed record OreOfSquare(bool IsOut, int? From, int Most);

    // A press for ore as it was clicked.
    private sealed record OreClicked(BesidePress Press, OreOfSquare Of);

    // The bag's ore before it, which the answer is read against; the silo's, which says how much of it has come there or left it, and none for what is thrown away; whether the word of it has come, which has the bag behind it; and whether it keeps
    // others waiting: when a thing has been refused it does not, but it is still known which square it is of.
    private sealed record OreOnItsWay(OreOfSquare Of, int Had, int? HadBeside, long SentAtMs, bool IsTold = false, bool IsWaitedFor = true);

    private sealed record ThingOnItsWay(bool IsOut, CrateRecipe? Recipe, long SentAtMs);
}

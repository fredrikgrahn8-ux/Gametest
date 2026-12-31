using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>
/// What the window sends over between the bag and what is open beside it, one press after the other, and what it has not had the answer to. The
/// server refuses a player ore while anything of its own is on its way, so ore that is clicked on then waits here for its turn; a thing goes at once.
/// What lies in a square goes over once, however often it is clicked on. While anything is on its way or waits, nothing is offered or said that hangs on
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

    // The ore on its way, and that which waits, in its order.
    private OreOnItsWay? ore;
    private List<OreClicked> waits = [];

    // The bag's squares of ore as they were last seen, and the one that ore has gone in from since then.
    private Dictionary<int, int> squares = [];
    private int? left;

    /// <summary>Whether something is on its way or waits.</summary>
    public bool IsBusy => IsAnyOnItsWay || waits.Count > 0;

    /// <summary>The things on their way into the bag.</summary>
    public IReadOnlyList<CrateRecipe> ComesOver => [.. things.Where(t => t.Value.IsOut).OrderBy(t => t.Key).Select(t => t.Value.Recipe).OfType<CrateRecipe>()];

    private bool IsAnyOnItsWay => things.Count > 0 || ore is not null;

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
        LooksOn(sees, nowMs);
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
            else if (Counts(press, isOut, sees, from) is { Most: > 0 } clicked)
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
    /// Once a picture: the next that waits, when nothing is on its way any more. How much it moves is settled here, and one that would move nothing is
    /// forgotten without a word. All that wait are forgotten when nothing is open beside the bag, and when what is on its way has not been answered in time.
    /// </summary>
    /// <param name="sees">What the client knows now.</param>
    /// <param name="nowMs">The time.</param>
    /// <returns>What is to be sent now.</returns>
    public IReadOnlyList<BesidePress> Look(ClientSees sees, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(sees);
        LooksOn(sees, nowMs);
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
    /// What a press on a square is asked of (<see cref="StackPress"/>, <see cref="BagDrop"/>). Ore out of the silo waits for the things that are on their
    /// way out of the bag, and has their room when its turn comes: for it they are gone already. For all else it is what the client knows.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    /// <param name="spot">The square that is pressed, by <see cref="Spots"/>.</param>
    public ClientSees AsItLands(ClientSees sees, int spot)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (spot != Spots.BoxFirst || things.Values.All(t => t.IsOut))
        {
            return sees;
        }

        bool IsLeft(int id) => !things.TryGetValue(id, out var thing) || thing.IsOut;
        return sees with
        {
            Carried = [.. sees.Carried.Where(c => IsLeft(c.Id))],
            Slots = [.. sees.Slots.Select(s => s with { Ids = [.. s.Ids.Where(IsLeft)] }).Where(s => s.Kind is null || s.Ids.Count > 0)],
        };
    }

    /// <summary>What came of ore: when it was taken the bag with it comes behind. Else none is on its way, and nothing more is asked for.</summary>
    /// <param name="told">What the server tells.</param>
    public void Take(Emptied told)
    {
        ArgumentNullException.ThrowIfNull(told);
        if (told.What == (byte)EmptiedWhat.Took)
        {
            ore = ore is { } way ? way with { IsTold = true } : null;
            return;
        }

        ore = null;
        LetGo();
    }

    /// <summary>What the bag holds now: a thing that has come or gone is there, and so is ore. A refusal does not say of what it is, and nothing is waited for after it.</summary>
    /// <param name="now">What the server tells.</param>
    public void Take(BackpackNow now)
    {
        ArgumentNullException.ThrowIfNull(now);
        if (now.Refusal != 0)
        {
            things.Clear();
            ore = null;
            LetGo();
            return;
        }

        var carried = (now.Carried ?? []).Select(c => c.Id).ToHashSet();
        foreach (var id in things.Where(t => carried.Contains(t.Key) == t.Value.IsOut).Select(t => t.Key).ToArray())
        {
            things.Remove(id);
        }

        if (ore is { } way && (way.Clicked.IsOut ? way.IsTold : now.Ore < way.Had))
        {
            left = way.Clicked.From;
            ore = null;
        }
    }

    /// <summary>What waits is forgotten: the box or the bag has shut, the player has fallen, or the keys have gone to another window. What is on its way is the ledger's, and is still waited for.</summary>
    public void LetGo() => waits.Clear();

    // What a press for ore counts for: at most what its square holds of what has not been clicked on before.
    private OreClicked Counts(BesidePress press, bool isOut, ClientSees sees, int? from)
    {
        var square = isOut ? null : from;
        var holds = isOut ? OreBeside(sees) : from is { } spot ? squares.GetValueOrDefault(spot) : sees.Ore;
        var before = (ore is { } way ? waits.Prepend(way.Clicked) : waits).Where(w => w.IsOut == isOut && w.From == square).Sum(w => w.Most);
        var asks = isOut && press.Ore < 1 ? holds : press.Ore;
        return new(press, isOut, square, Math.Min(asks, holds - before));
    }

    // What was clicked on, or what that side holds now when it is less. A press for all of it asks for 0 as before, but not when more has come to lie
    // there than was clicked on.
    private BesidePress Sends(OreClicked clicked, ClientSees sees, long nowMs)
    {
        var holds = clicked.IsOut ? OreBeside(sees) : sees.Ore;
        var most = Math.Min(clicked.Most, holds);
        ore = new(clicked with { Most = most }, sees.Ore, false, nowMs);
        return clicked.Press.Ore < 1 && holds <= clicked.Most ? clicked.Press : clicked.Press with { Ore = most };
    }

    private void LooksOn(ClientSees sees, long nowMs)
    {
        var silent = things.Where(t => nowMs - t.Value.SentAtMs >= SilentMs).Select(t => t.Key).ToArray();
        var isOreSilent = ore is { } way && nowMs - way.SentAtMs >= SilentMs;
        if (silent.Length > 0 || isOreSilent)
        {
            foreach (var id in silent)
            {
                things.Remove(id);
            }

            ore = isOreSilent ? null : ore;
            LetGo();
        }

        Follow(GuiMatch.OreSquares(sees));
    }

    // The bag's ore closes up when a square of it has gone over: the last square goes, and all are full but the last of those that are left. What was
    // clicked on is followed to where it lies then: what lay in the last lies in the new last, and what lay there where ore has gone from; or
    // straight there, when the last was full.
    private void Follow(Dictionary<int, int> now)
    {
        if (left is { } from && (now.Count != squares.Count || now.Any(s => squares.GetValueOrDefault(s.Key) != s.Value)))
        {
            left = null;
            if (squares.Keys.Where(s => !now.ContainsKey(s)).Cast<int?>().FirstOrDefault() is { } gone)
            {
                var last = now.Where(s => squares.TryGetValue(s.Key, out var had) && s.Value < had).Select(s => (int?)s.Key).FirstOrDefault() ?? from;
                waits = waits.ConvertAll(w => w.From == gone ? w with { From = last } : w.From == last ? w with { From = from } : w);
            }
        }

        squares = now;
    }

    private static int OreBeside(ClientSees sees) => sees.Beside?.Ore ?? 0;

    // A press for ore as it was clicked: out of the silo or in, the bag's square, and how much of what lies there it is.
    private sealed record OreClicked(BesidePress Press, bool IsOut, int? From, int Most);

    // The bag's ore when it was sent, which the answer is read against, and whether the word of it has come, which has the bag behind it.
    private sealed record OreOnItsWay(OreClicked Clicked, int Had, bool IsTold, long SentAtMs);

    private sealed record ThingOnItsWay(bool IsOut, CrateRecipe? Recipe, long SentAtMs);
}

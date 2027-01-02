using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Saving;

/// <summary>What a cell server sends the saving service: each player with the leaf it stands in.</summary>
public static class Saves
{
    /// <summary>The player with the leaf of its state; level -1, x 0, z 0 in the default area.</summary>
    public static SavedPlayer Of(HandOver player, Partition partition)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(partition);
        return partition.LeafOf(player.State.XCm, player.State.ZCm) is { } leaf
            ? new SavedPlayer(player, leaf.Level, leaf.X, leaf.Z)
            : new SavedPlayer(player, -1, 0, 0);
    }

    /// <summary>A save of <paramref name="players"/>, in their order, by this server under its fencing number, as of this turn; with the silo, if one is given.</summary>
    public static SaveRequest Request(int server, long fence, uint turn, IEnumerable<HandOver> players, Partition partition, SavedSilo? silo = null)
    {
        ArgumentNullException.ThrowIfNull(players);
        return new SaveRequest(server, fence, turn, [.. players.Select(p => Of(p, partition))], silo);
    }

    /// <summary>Whether <paramref name="server"/> owns the silo's place in <paramref name="partition"/>: only that server sends the silo.</summary>
    public static bool OwnsSilo(Partition partition, int server)
    {
        ArgumentNullException.ThrowIfNull(partition);
        return partition.OwnerOf(Silo.XCm, Silo.ZCm) == server;
    }

    /// <summary>
    /// The silo of <paramref name="cell"/> to send this turn: its checkpoint when this server owns the silo's place and
    /// the turn is a save turn (<see cref="Cell.SavesAt"/>) or the turn's work finished a step or ore was booked out of it or into it; else null
    /// (also for a cell without the silo, for a silo with nothing in it worth keeping, and while a load of a fallen
    /// server's save is still awaited: sending then could overwrite what that load would give).
    /// </summary>
    public static SavedSilo? SiloFor(Cell cell, Partition partition, int server, uint turn, bool changedThisTurn, bool loadPending = false)
    {
        ArgumentNullException.ThrowIfNull(cell);
        return !loadPending && cell.SiloWorthSaving && OwnsSilo(partition, server) && (Cell.SavesAt(turn) || changedThisTurn)
            ? cell.SiloSave()
            : null;
    }

    /// <summary>
    /// Whether the silo in the answer about the saves of cell server <paramref name="from"/> is taken by <paramref name="server"/>.
    /// Its own is passed over in a world that is kept: the other server may have written the silo last, on another evening, and
    /// so its owner asks for it by the silo's own id.
    /// </summary>
    /// <param name="from">The server whose saves were asked for.</param>
    /// <param name="server">The server that asked.</param>
    /// <param name="keepsWorld">Whether the world is kept.</param>
    /// <returns>Whether it is taken.</returns>
    public static bool TakesSiloOf(int from, int server, bool keepsWorld) => !(keepsWorld && from == server);

    /// <summary>
    /// How old a saved row may be and still be of someone who was in when its server fell: one minute. Whoever is in is saved every
    /// <see cref="Cell.SaveEveryTurns"/> turns, five seconds.
    /// </summary>
    public const uint TakeoverRowTurns = 60 * 1000 / TurnClock.TurnMilliseconds;

    /// <summary>
    /// Those of a fallen server's saved players that its players are taken up from. In a world that is kept a row may be of an
    /// evening before, when its player came in again only a moment before the server fell: then it says where one stood that evening,
    /// and is passed over. One who lay down then and has not been saved since has not got up, and lies there still; but only where one
    /// gets up at all, for elsewhere whoever lay down begins the next evening whole (<see cref="World.Resume"/>). In a trial its
    /// time is long up, and it stands up at its start in its first turn.
    /// </summary>
    /// <param name="saved">The server's saved players.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="keepsWorld">Whether the world is kept.</param>
    /// <param name="wakes">Whether whoever lies down gets up again: the cell has the distress signal (<see cref="Cell.HasDistress"/>), or is a trial (<see cref="Cell.Trial"/>).</param>
    /// <returns>Those that count; all of them in a world that is not kept.</returns>
    public static IReadOnlyList<SavedPlayer> OfTakeover(IReadOnlyList<SavedPlayer> saved, uint turn, bool keepsWorld, bool wakes)
    {
        ArgumentNullException.ThrowIfNull(saved);
        return keepsWorld
            ? [.. saved.Where(p => turn <= p.Turn || turn - p.Turn <= TakeoverRowTurns || (wakes && p.Player.Body == (byte)BodyState.Downed))]
            : saved;
    }

    /// <summary>
    /// Whether <paramref name="server"/> has got the silo's place from a server that fell: <paramref name="moves"/> has moves,
    /// and it did not own the place in <paramref name="before"/> and owns it in <paramref name="after"/>.
    /// </summary>
    /// <param name="before">The partition before.</param>
    /// <param name="after">The partition after.</param>
    /// <param name="server">The server.</param>
    /// <param name="moves">What moved.</param>
    /// <returns>Whether it has.</returns>
    public static bool SiloTakenOver(Partition before, Partition after, int server, IReadOnlyList<Move> moves)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(moves);
        return moves.Count > 0 && !OwnsSilo(before, server) && OwnsSilo(after, server);
    }

    /// <summary>
    /// The server that owned the silo's place in <paramref name="before"/>, when the place moved to <paramref name="server"/>
    /// in a live move: <paramref name="moves"/> is empty, <paramref name="server"/> did not own it before and owns it
    /// after; else null (a takeover or a restart in place sends moves and loads by server).
    /// </summary>
    public static int? SiloGained(Partition before, Partition after, int server, IReadOnlyList<Move> moves)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(moves);
        return moves.Count == 0 && !OwnsSilo(before, server) && OwnsSilo(after, server)
            ? before.OwnerOf(Silo.XCm, Silo.ZCm)
            : null;
    }

    /// <summary>The server that owns the silo's place in <paramref name="after"/>, when <paramref name="server"/> owned it in <paramref name="before"/> and no longer does; else null.</summary>
    public static int? SiloLost(Partition before, Partition after, int server)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        return OwnsSilo(before, server) && !OwnsSilo(after, server)
            ? after.OwnerOf(Silo.XCm, Silo.ZCm)
            : null;
    }
}

using System.Globalization;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using NATS.Client.Core;

namespace Gametest.CellServer;

// A world that is kept (docs/superpowers/specs/2026-12-26-inventory-design.md, "A world that is kept"): what one wore is read
// when it comes in, and how the silo was left when this server begins. Until that is read nothing is saved over it. In a world
// without a name nothing here is asked, said or saved, but for the players where a body outlives its window (CellHost.Leaving.cs), and
// where one practises for whoever falls, stands up or is heard from its start, which is saved at once (CellHost.Trial.cs).
public sealed partial class CellHost
{
    // How often the same thing is asked for, and after how long it is said that no answer has come.
    private const uint AskAgainTurns = ServerTurnsPerSecond;
    private const uint LateTurns = 5 * ServerTurnsPerSecond;

    // The members whose saved row is asked for, and the silo's row, by the silo's thing id.
    private readonly RepeatedAsks rowsWanted = new(AskAgainTurns);
    private readonly RepeatedAsks siloWanted = new(AskAgainTurns);

    // The members that do not have on them yet what they wore, each with its saved row once it has come.
    private readonly Dictionary<int, HandOver?> toWear = [];

    // Who is saved at once this turn: members, and as they were those who have left in it.
    private readonly HashSet<int> saveNow = [];
    private readonly List<HandOver> leavers = [];

    // The last saves of those who have left, by their turn, until the saving has answered them: they wait for a database that is
    // gone. Each is sent again as it was and under its own turn, so it replaces nothing newer.
    private readonly SortedDictionary<uint, SaveRequest> owedSaves = [];

    private bool keptBegun;

    /// <summary>
    /// Gets a value indicating whether the world is kept from one evening to the next (<c>WORLD</c> is set): then what was saved is
    /// read back, and a player is saved at once when what it wears has changed, when it wakes and before it leaves.
    /// </summary>
    public bool KeepsWorld { get; init; }

    // A member of whom this server knows nothing from before: its saved row is wanted. A world with no things has none to wear.
    private void WantWorn(int playerId, uint turn)
    {
        if (KeepsPlayers && (cell.Outpost || preset.Crates.Count > 0))
        {
            cell.AwaitWorn(playerId, turn);
            rowsWanted.Want(playerId);
            toWear[playerId] = null;
        }
    }

    // Called before the cell forgets a player that leaves. One that does not have on it yet what it wore is not saved: the row
    // from before says more.
    private void KeepLeaver(int playerId)
    {
        rowsWanted.Forget(playerId);
        toWear.Remove(playerId);
        if (KeepsPlayers && !cell.WaitsToWear(playerId) && cell.SaveOf(playerId) is { } last)
        {
            leavers.Add(last);
        }
    }

    // The place of the silo has come from a server that fell. The row may be of another server than the fallen one, so it is asked for by the silo's id too.
    private void WantTakenOverSilo(Partition before, IReadOnlyList<Move> moves)
    {
        if (KeepsWorld && cell.Silo && Saves.SiloTakenOver(before, partition, server, moves))
        {
            siloWanted.Want(Silo.ThingId);
        }
    }

    // Before the ledger's answers of the turn, so that a row and an answer that come in the same turn meet in it.
    private void TakeSavedPlayers()
    {
        while (inbox.TryReadLoadPlayersReply(out var askedIn, out var data))
        {
            // A reply that is not an answer, such as the service's error reply, ends no wait: it is asked again.
            if (Codec.TryDecodeInternal<LoadPlayersReply>(data) is not { } loaded || !loaded.IsValid())
            {
                continue;
            }

            foreach (var playerId in loaded.Asked.Where(id => rowsWanted.Answered(id, askedIn)))
            {
                var saved = loaded.Players.FirstOrDefault(p => p.Player.PlayerId == playerId)?.Player;
                toWear[playerId] = saved;
                cell.WearAgain(playerId, saved);
            }
        }
    }

    // The silo in the answer about a server's saves: taken as it always was, but in a kept world only while the silo is waited for.
    private bool TakesSiloFrom(int from) =>
        Saves.TakesSiloOf(from, server, KeepsWorld) && (!KeepsWorld || siloWanted.Answered(Silo.ThingId));

    // The answer to the silo's own id, not after a live move but as it was left.
    private void TakeKeptSilo(LoadThingReply kept)
    {
        if (!Saves.OwnsSilo(partition, server))
        {
            return;
        }

        if (kept.Server == 0 || kept.Silo is not { } silo)
        {
            log.WriteLine("no silo is kept: it is as at the start");
            return;
        }

        TakeSilo(kept.Server, silo);
    }

    // Asks for what is waited for, at once and every second, and says once of each when it has been long. A failed send is not a
    // failure: it is asked again.
    private async Task AskKeptAsync(uint turn, CancellationToken cancellation)
    {
        if (!KeepsPlayers)
        {
            return;
        }

        if (KeepsWorld && !keptBegun)
        {
            keptBegun = true;
            if (cell.Silo && Saves.OwnsSilo(partition, server))
            {
                siloWanted.Want(Silo.ThingId);
                await log.WriteLineAsync("asks for the silo as it was left").ConfigureAwait(false);
            }
        }

        try
        {
            if (siloWanted.Due(turn).Count > 0)
            {
                await nats.PublishAsync(Subjects.SavingLoadThing, Codec.EncodeInternal(new LoadThingRequest(Silo.ThingId)), replyTo: inbox.LoadedThingSubject(turn), cancellationToken: cancellation).ConfigureAwait(false);
            }

            // Never with no numbers: that asks for everyone.
            if (rowsWanted.Due(turn) is { Count: > 0 } due)
            {
                await nats.PublishAsync(Subjects.SavingLoadPlayers, Codec.EncodeInternal(new LoadPlayersRequest([.. due])), replyTo: inbox.LoadedPlayersSubject(turn), cancellationToken: cancellation).ConfigureAwait(false);
            }
        }
        catch (NatsException)
        {
            // Asked again in a second.
        }

        if (siloWanted.Late(turn, LateTurns).Count > 0)
        {
            await log.WriteLineAsync("the saving has not said yet how the silo was left; it is asked again").ConfigureAwait(false);
        }

        foreach (var playerId in rowsWanted.Late(turn, LateTurns))
        {
            await log.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"the saving has not said yet what player {playerId} had on; it is asked again")).ConfigureAwait(false);
        }
    }

    // The players of this turn's save in a kept world, or where a body outlives its window: those that would be saved anyway, those
    // that are saved at once, and those that have left in it; but nobody whose saved row still says more of it than this cell.
    private IReadOnlyList<HandOver> PlayersToKeep(IReadOnlyList<HandOver> players, uint turn)
    {
        if (!KeepsPlayers)
        {
            // Where one practises the fall and the standing up are saved at once also in a world without a name (CellHost.Trial.cs).
            IReadOnlyList<HandOver> all = cell.Trial is null ? players : [.. players.Concat(saveNow.Order().Select(cell.SaveOf).OfType<HandOver>()).DistinctBy(p => p.PlayerId)];
            saveNow.Clear();
            return all;
        }

        foreach (var playerId in toWear.Keys.Where(id => !cell.WaitsToWear(id)).ToList())
        {
            LogWorn(playerId, toWear[playerId]);
            toWear.Remove(playerId);
            rowsWanted.Forget(playerId);
            saveNow.Add(playerId);
        }

        IReadOnlyList<HandOver> kept =
        [
            .. leavers
                .Concat(players.Concat(saveNow.Order().Select(cell.SaveOf).OfType<HandOver>()).Where(p => !cell.WaitsToWear(p.PlayerId)))
                .DistinctBy(p => p.PlayerId),
        ];
        if (leavers.Count > 0)
        {
            owedSaves[turn] = Saves.Request(server, fence, turn, leavers, partition);
            leavers.Clear();
        }

        saveNow.Clear();
        return kept;
    }

    // Those of an earlier turn, every second. A failed send is not a failure: it is sent again.
    private async Task SendOwedSavesAsync(uint turn, CancellationToken cancellation)
    {
        try
        {
            foreach (var owed in owedSaves.Values.Where(o => turn > o.Turn && (turn - o.Turn) % AskAgainTurns == 0))
            {
                await nats.PublishAsync(Subjects.SavingSave, Codec.EncodeInternal(owed with { Fence = fence }), replyTo: inbox.SavedSubject, cancellationToken: cancellation).ConfigureAwait(false);
                savesSent++;
            }
        }
        catch (NatsException)
        {
            // Sent again in a second.
        }
    }

    private void LogWorn(int playerId, HandOver? saved)
    {
        var on = saved is { Carried: { } things, Places: { } places } ? things.Zip(places).Count(w => w.Second != 0 && w.First >= 1 && (byte)cell.PlaceOf(playerId, w.First) == w.Second) : 0;
        if (on > 0)
        {
            log.WriteLine(string.Create(CultureInfo.InvariantCulture, $"gear: player {playerId} has {on} {(on == 1 ? "thing" : "things")} on, as it was saved"));
        }
    }
}

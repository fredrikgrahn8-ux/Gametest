using System.Globalization;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using NATS.Client.Core;

namespace Gametest.CellServer;

// A body whose window is gone, at the cell server (step E6). The cell says when it goes (Cell.Leaving.cs); here that is asked and
// carried out: a last save first, then the world module hears where it was, and then the gateway that it is gone. A window that is
// back while the body stands is welcomed to it. In a world without that rule a body goes in the turn its window does, and the same
// is said in the same order.
public sealed partial class CellHost
{
    // How long the last save of one who goes is waited for: ten seconds.
    private const uint LastSaveTurns = 100;

    private readonly LastSaves lastSaves = new(AskAgainTurns, LastSaveTurns);
    private readonly KeptBacks backs = new(Cell.GiveUpTurns);

    // Whose body has gone this turn, each with the number of the window that waited for one which was not found; else 0.
    private readonly Dictionary<int, int> gone = [];

    // The numbers of the windows that are welcomed this turn: each goes with that player's Welcome.
    private readonly Dictionary<int, int> windows = [];

    // Whether what a player wore is read back, and it is saved out of turn: in a kept world, and where a body outlives its window.
    private bool KeepsPlayers => KeepsWorld || cell.LogOut;

    // The gateway says that nobody sits there any more, or, with Gone, that the body is on another cell server than this.
    private void Left(Envelope left, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        // Whichever it is, no window waits here for that body any more.
        backs.Forget(left.PlayerId);
        if (left.Gone)
        {
            foreach (var (playerId, message) in cell.Elsewhere(left.PlayerId))
            {
                toPlayers.Add((playerId, true, message));
            }

            return;
        }

        log.WriteLine($"client left {left.PlayerId}");
        IsAlone(left.PlayerId, turn, toPlayers, toServers);
    }

    // The gateway says that a player's body came here with the cells of a server that fell, and whether nobody sits there.
    private void TakenOver(Envelope taken, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        backs.Comes(taken.PlayerId);
        cell.Expect(taken.PlayerId);
        if (taken.Payload is { Length: > 0 } payload && Codec.TryDecodeInternal<Taken>(payload) is { Away: true })
        {
            IsAlone(taken.PlayerId, turn, toPlayers, toServers);
        }
    }

    // One that is not here may be on its way to another cell server, which the gateway tells the same: its hand-over is kept.
    private void IsAlone(int playerId, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        if (cell.LastSeenOf(playerId) is null && !cell.Expects(playerId))
        {
            kept.IsAlone(playerId, turn);
        }
        else if (cell.LogOut)
        {
            cell.WindowLeft(playerId);
        }
        else
        {
            Go(playerId, turn, toPlayers, toServers);
        }
    }

    // The gateway says that a player has a new window, and that the body is here.
    private void Back(Envelope back, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        if (cell.LogOut)
        {
            if (TakeBack(back.PlayerId, back.Window, toPlayers))
            {
                return;
            }
        }
        else
        {
            log.WriteLine($"client left {back.PlayerId}");
        }

        // The new window sends no state before its welcome: a body that is expected here is taken up without. One that is on its way
        // to another cell server is that one's, and the gateway tells it of the window too.
        IsAlone(back.PlayerId, turn, toPlayers, toServers);
        if (cell.Expects(back.PlayerId) || !IsOnItsWay(back.PlayerId))
        {
            backs.Keep(back.PlayerId, back.Window, turn);
        }
    }

    // Welcomes a new window to the body as it stands. Nothing that was to be said to the one before is said to it, and all that
    // follows is told anew. False when the body is not here, or not yet.
    private bool TakeBack(int playerId, int window, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        cell.SetDay(Clock, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (!cell.WindowBack(playerId) || cell.WelcomeOf(playerId, serverCommit) is not { } welcome)
        {
            return false;
        }

        log.WriteLine($"client back {playerId}");
        backs.Forget(playerId);
        toPlayers.RemoveAll(m => m.PlayerId == playerId);
        outboxes.Remove(playerId);
        windows[playerId] = window;
        toPlayers.Add((playerId, true, welcome));
        AddTestInfo(playerId, toPlayers);

        // Saved in this turn, so that a server which takes over knows it as one that is here.
        adoptedThisTurn.Add(playerId);
        return true;
    }

    // A member here again, by its client's state or by the cell itself: no kept hand-over of it may go anywhere.
    private void TookUp(int playerId, uint turn)
    {
        kept.Forget(playerId);

        // Only a take-up judged from the save says so; one a shadow bridge won keeps the plain line.
        if (cell.SavedAgeOf(playerId) is null)
        {
            log.WriteLine($"took up {playerId}");
            WantWorn(playerId, turn);
        }
        else
        {
            log.WriteLine($"took up {playerId} from the save");
        }
    }

    // After the tick, in which the cell takes up those that nobody sits at, and before it is asked who goes: a window that waited
    // for such a body has it, and it does not go.
    private void TendTheLeaving(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        foreach (var playerId in cell.TakenUpAlone())
        {
            TookUp(playerId, turn);
            forwards.Remove(playerId);
        }

        foreach (var (playerId, window) in backs.Kept)
        {
            TakeBack(playerId, window, toPlayers);
        }

        foreach (var (playerId, window) in cell.GivenUp().Select(p => (p, backs.WindowOf(p))).Concat(backs.Late(turn, cell.Expects)).ToList())
        {
            log.WriteLine($"no body was found of player {playerId}");
            Go(playerId, turn, toPlayers, toServers, window);
        }

        foreach (var (playerId, now) in cell.LeavingToTell())
        {
            toPlayers.Add((playerId, true, now));
        }
    }

    // Whether the player's body was sent to another cell server that may not have it yet.
    private bool IsOnItsWay(int playerId) =>
        forwards.ContainsKey(playerId) || kept.Holds(playerId) || hold.Players.Contains(playerId);

    // After the answers to the saves, and after the falls of the turn: those whose last save is kept go, and after ten seconds those
    // whose save nobody has answered. The others are saved in this turn, or again.
    private async Task LetGoAsync(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, CancellationToken cancellation)
    {
        if (!cell.LogOut)
        {
            return;
        }

        lastSaves.Keep(cell.Leaving(turn), turn);
        var toServers = new List<(string Subject, byte[] Data, NatsHeaders? Headers)>();
        foreach (var (playerId, isSaved) in lastSaves.Ready(turn))
        {
            if (!isSaved)
            {
                await log.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"left without its last save: player {playerId}")).ConfigureAwait(false);
            }

            Go(playerId, turn, toPlayers, toServers);
        }

        saveNow.UnionWith(lastSaves.Due(turn));
        foreach (var (subject, data, headers) in toServers)
        {
            await nats.PublishAsync(subject, data, headers, cancellationToken: cancellation).ConfigureAwait(false);
        }
    }

    // The body goes, or is given up when it was never found, with the number of the window that waits for it. The world module hears
    // where it was, or that nothing is known of that; the gateway hears last of all, at the end of the turn, for it may ask the
    // world module at once.
    private void Go(int playerId, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers, int window = 0)
    {
        var last = cell.LastSeenOf(playerId) is { } seen ? Codec.EncodeInternal(seen) : [];
        toServers.Add((Subjects.WorldLeft, Codec.EncodeEnvelope(new Envelope(playerId, true, last, server, fence)), null));
        forwards.Remove(playerId);
        kept.Forget(playerId);
        KeepLeaver(playerId);

        // One who is in again before the next turn has a window that was told nothing.
        outboxes.Remove(playerId);
        foreach (var (other, message) in cell.Leave(playerId))
        {
            toPlayers.Add((other, true, message));
        }

        gone[playerId] = window;
        backs.Went(playerId, turn, window);
    }

    // Who has gone, and then what is said to the players: nothing to one that has, or whose window is gone, and nothing to the one who keeps watch,
    // who never had one. It is the only way to them.
    private async Task TellPlayersAsync(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, CancellationToken cancellation)
    {
        foreach (var (playerId, window) in gone)
        {
            await nats.PublishAsync(Subjects.ToPlayer, Codec.EncodeEnvelope(new Envelope(playerId, true, [], server, fence, window, true)), cancellationToken: cancellation).ConfigureAwait(false);
        }

        foreach (var (playerId, reliable, message) in toPlayers.Where(m => !gone.ContainsKey(m.PlayerId) && !cell.IsAway(m.PlayerId) && !cell.IsWatch(m.PlayerId)))
        {
            var payload = Codec.Encode(message);
            load.Sent(playerId, payload.Length);
            var envelope = new Envelope(playerId, reliable, payload, server, fence, message is Welcome ? windows.GetValueOrDefault(playerId) : 0);
            await nats.PublishAsync(Subjects.ToPlayer, Codec.EncodeEnvelope(envelope), cancellationToken: cancellation).ConfigureAwait(false);
        }

        gone.Clear();
        windows.Clear();
    }
}

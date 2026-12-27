using System.Data.Common;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Npgsql;

namespace Gametest.ServiceHost;

// The world outlives its database. A question that fails, or a wait that runs out, costs only the item that asked it: whoever sent
// the item asks again by itself. But a change of the map is made in memory before it is saved, and a claim may have been taken by a
// database that was gone before it said so. What is begun like that is owed, and is done first, before anything else that needs the
// database. All of it is touched only by the one loop.
public sealed partial class WorldHost
{
    // The rest of what was begun, from the question that failed; null for nothing.
    private Func<CancellationToken, Task>? owed;

    // What is owed is a change of the map, which nobody has been told of. Until then no one is answered from the map.
    private bool owesMap;

    // The database did not answer the last question it was asked.
    private bool databaseGone;

    // The codes of the refusals that are said.
    private readonly HashSet<string> refusalsSaid = [];

    private async Task TryHandleAsync(Incoming item, CancellationToken cancellation)
    {
        try
        {
            await HandleAsync(item, cancellation).ConfigureAwait(false);
        }
        catch (PostgresException e) when (IsRefusal(e))
        {
            await DatabaseAnsweredAsync().ConfigureAwait(false);
            if (refusalsSaid.Add(e.SqlState))
            {
                await log.WriteLineAsync($"the database refuses what the world module asks: {e.Message}").ConfigureAwait(false);
            }
        }
        catch (DbException e)
        {
            if (!databaseGone)
            {
                databaseGone = true;
                await log.WriteLineAsync($"the database does not answer; the world module goes on, and asks it again: {e.Message}").ConfigureAwait(false);
            }
        }
    }

    private async Task DatabaseAnsweredAsync()
    {
        if (databaseGone)
        {
            databaseGone = false;
            await log.WriteLineAsync("the database answers again").ConfigureAwait(false);
        }
    }

    /// <summary>Does what is owed. When the database is still gone it stays owed, and the failure ends the item that wanted it done.</summary>
    private async Task SettleAsync(CancellationToken cancellation)
    {
        if (owed is { } rest)
        {
            (owed, owesMap) = (null, false);
            await rest(cancellation).ConfigureAwait(false);
        }
    }

    private Task SettleMapAsync(CancellationToken cancellation) => owesMap ? SettleAsync(cancellation) : Task.CompletedTask;

    /// <summary>Saves a change of the map that is already made, and then tells of it, so that no one hears of a map that is not saved.</summary>
    private async Task SaveMapAsync(PartitionMap changed, Func<CancellationToken, Task> tell, CancellationToken cancellation)
    {
        try
        {
            await store.SaveMapAsync(changed, cancellation).ConfigureAwait(false);
        }
        catch (DbException)
        {
            (owed, owesMap) = (token => SaveMapAsync(changed, tell, token), true);
            throw;
        }

        await DatabaseAnsweredAsync().ConfigureAwait(false);
        await tell(cancellation).ConfigureAwait(false);
    }

    /// <summary>
    /// The answer to a report, with its claim written when it was accepted. A claim that may have been taken is owed: were another
    /// server's claim written before it is known, two could own the same player. One that the database refused was not taken.
    /// </summary>
    private async Task<OwnedReply> ClaimAsync(OwnedReport report, Verdict verdict, Func<CancellationToken, Task> again, CancellationToken cancellation)
    {
        try
        {
            var reply = await ClaimHandOver.AnswerAsync(report, verdict, registry.Map, transit, store, cancellation).ConfigureAwait(false);
            if (verdict == Verdict.Accepted)
            {
                await DatabaseAnsweredAsync().ConfigureAwait(false);
            }

            return reply;
        }
        catch (DbException e) when (!IsRefusal(e))
        {
            owed = again;
            throw;
        }
    }

    // The database said no and goes on. What ends the connection is FATAL or PANIC, and it may have taken the write first.
    private static bool IsRefusal(DbException e) => e is PostgresException { InvariantSeverity: "ERROR" };
}

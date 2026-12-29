using System.Data.Common;
using Gametest.Rules;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;
using Npgsql;
using Verdict = Gametest.Rules.Protocol.Verdict;

namespace Gametest.Services.Tests;

/// <summary>
/// The world module outlives its database: a question that fails ends nothing, it is said once, and what was begun is finished first
/// when the database is back.
/// </summary>
public class WorldHostDatabaseTests
{
    private const string Gone = "the database does not answer";
    private const string Back = "the database answers again";
    private const string Refuses = "the database refuses what the world module asks";

    [Fact]
    public async Task AFailedQuestionDoesNotEndTheWorldAndIsSaidOnce()
    {
        var kept = new MemoryRegistryStore();
        await using var world = await WorldInHand.WithTwoServersAsync(new ToldStore(kept));
        world.Store.Before = _ => throw new NpgsqlException("Exception while reading from stream");
        for (var i = 1; i <= 3; i++)
        {
            world.Report(1, 1, [7], i);
            world.Report(2, 2, [8], i);
        }

        await world.UntilHandledAsync();
        Assert.False(world.Running.IsCompleted);
        Assert.Empty(world.Replies(1));
        Assert.Equal((1, 0), (world.Said(Gone), world.Said(Back)));

        world.Store.Before = null;
        world.Report(2, 2, [8], 4);
        world.Report(1, 1, [7], 4);

        await world.UntilAsync(() => world.Replies(1).Any(r => r.Number == 4) && world.Replies(2).Any(r => r.Number == 4));
        Assert.All(world.Replies(1).Concat(world.Replies(2)), r => Assert.Equal(Verdict.Accepted, r.Verdict));
        Assert.Equal([(1, 7, 1L), (2, 8, 2L)], kept.Owned.Select(o => (o.Server, o.Player, o.Fence)).Order().ToArray());
        Assert.Equal((1, 1), (world.Said(Gone), world.Said(Back)));
    }

    // The database is gone for longer than a server may be silent. Both report all the while, so both live when it is back, also the
    // one whose next report comes after the check.
    [Fact]
    public async Task AnOutageOfMoreThanThreeSecondsThrowsOutNoServerThatReportedMeanwhile()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.Store.Before = _ => throw new NpgsqlException("gone");
        for (var second = 1; second <= 5; second++)
        {
            world.Clock.Pass(1);
            world.Report(1, 1, [7], second);
            world.Report(2, 2, [8], second);
            await WorldInHand.QueuedAsync();
            world.Clock.Tick();
            await WorldInHand.QueuedAsync();
        }

        await world.UntilHandledAsync();
        world.Store.Before = null;
        world.Report(2, 2, [8], 6);
        await WorldInHand.QueuedAsync();
        world.Clock.Tick();
        await WorldInHand.QueuedAsync();
        world.Report(1, 1, [7], 6);
        await world.UntilHandledAsync();

        Assert.Empty(world.Changes);
        Assert.Equal(Verdict.Accepted, world.Replies(1).Single(r => r.Number == 6).Verdict);
        Assert.Equal(Verdict.Accepted, world.Replies(2).Single(r => r.Number == 6).Verdict);
        Assert.Equal((1, 1), (world.Said(Gone), world.Said(Back)));
    }

    // Without the database nobody is owed anything that a newcomer needs, so it comes in.
    [Fact]
    public async Task WhoComesWhileTheDatabaseIsGoneIsLetIn()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.Store.Before = _ => throw new NpgsqlException("gone");
        world.Report(1, 1, [], 1);

        world.Ask(Subjects.WorldJoin, new JoinRequest(5), "join");

        await world.UntilAsync(() => world.Heard("join").Count == 1);
        Assert.Equal(1, world.Said(Gone));
    }

    // The change is made before it is saved. It is told when it is saved, once, and nobody is answered by it before that.
    [Fact]
    public async Task ASilentServersCellsAreToldOfOnceWhenTheDatabaseIsBack()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.Store.Before = what => what == "map" ? throw new NpgsqlException("gone") : Task.CompletedTask;
        world.Clock.Pass(3.5);
        world.Report(2, 2, [8], 1);
        await WorldInHand.QueuedAsync();
        world.Clock.Tick();
        await world.UntilAsync(() => world.Said(Gone) == 1);
        world.Report(2, 2, [8], 2);
        world.Ask(Subjects.WorldJoin, new JoinRequest(5), "join");
        world.Ask(Subjects.WorldLeft, new Envelope(9, true, []));
        await world.UntilAsync(() => world.Said("player left 9") == 1);
        Assert.Empty(world.Changes);
        Assert.Empty(world.Heard("join"));
        Assert.DoesNotContain(world.Replies(2), r => r.Number == 2);

        world.Store.Before = null;
        world.Clock.Tick();
        await world.UntilAsync(() => world.Changes.Count > 0);
        world.Report(2, 2, [8], 3);
        world.Report(1, 1, [7], 9);
        await world.UntilHandledAsync();

        var change = Assert.Single(world.Changes);
        Assert.Equal([new Move(1, 2)], change.Moves);
        Assert.Equal((Verdict.Stale, 3L), world.Replies(2).Where(r => r.Number == 3).Select(r => (r.Verdict, r.Fence)).Single());
        Assert.Equal(Verdict.Replaced, Assert.Single(world.Replies(1)).Verdict);
        Assert.Equal(1, world.Said("cell server 1 is silent; its cells go to cell server 2 (fencing number 3)"));
        Assert.Equal((1, 1), (world.Said(Gone), world.Said(Back)));
    }

    // The cell manager's change goes the same way, and until it is saved a question for the map has no answer either.
    [Fact]
    public async Task ASplitThatIsNotSavedIsToldOfOnceWhenTheDatabaseIsBack()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.AskForTheMap("before");
        await world.UntilAsync(() => world.Heard("before").Count == 1);
        world.Store.Before = what => what == "map" ? throw new NpgsqlException("gone") : Task.CompletedTask;
        world.Clock.Pass(1);
        world.Report(1, 1, [], 1);
        world.ReportIn(new CellKey(0, 0, 0), 2, 2, [11, 12, 13, 14, 15, 16, 17, 18, 19], 1);
        await world.UntilAsync(() => world.Replies(2).Count == 1);
        world.Clock.Tick();
        await world.UntilAsync(() => world.Said(Gone) == 1);
        world.AskForTheMap("while owed");
        await world.UntilHandledAsync();
        Assert.Empty(world.Changes);
        Assert.Empty(world.Heard("while owed"));

        world.Store.Before = null;
        world.AskForTheMap("after");
        await world.UntilAsync(() => world.Heard("after").Count == 1);
        await world.UntilHandledAsync();

        var change = Assert.Single(world.Changes);
        Assert.Empty(change.Moves);
        Assert.Equal(Map("before").Version + 1, change.Map.Version);
        Assert.Equal(Map("before").Cells.Length + 3, change.Map.Cells.Length);
        Assert.Equal(change.Map.Version, Map("after").Version);
        Assert.Equal(1, world.Said("split cell 0/0/0"));

        PartitionMap Map(string asked) => Codec.DecodeInternal<PartitionMap>(world.Heard(asked)[0]);
    }

    // A question for a number that failed is asked again by the server; a number that was given, and then not saved, is still its own.
    [Theory]
    [InlineData("fence")]
    [InlineData("map")]
    public async Task AServerThatAsksWhileTheDatabaseIsGoneIsGivenItsNumberLater(string failing)
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.Store.Before = what => what == failing ? throw new NpgsqlException("gone") : Task.CompletedTask;
        world.Ask(Subjects.WorldAssignment, new AssignmentRequest(3), "third");
        await world.UntilAsync(() => world.Said(Gone) == 1);
        Assert.Empty(world.Heard("third"));

        world.Store.Before = null;
        world.Ask(Subjects.WorldAssignment, new AssignmentRequest(3), "third again");
        await world.UntilAsync(() => world.Heard("third again").Count == 1);

        Assert.Equal(failing == "map" ? 1 : 0, world.Heard("third").Count);
        var given = Codec.DecodeInternal<AssignmentReply>(world.Heard("third again")[0]);
        world.Report(3, given.Fence, [], 1);
        await world.UntilAsync(() => world.Replies(3).Count == 1);
        Assert.Equal(Verdict.Accepted, world.Replies(3)[0].Verdict);
        Assert.Equal(given.Map.Version, world.Changes[^1].Map.Version);
        Assert.Equal(world.Changes.Select(c => c.Map.Version).Order(), world.Changes.Select(c => c.Map.Version));
    }

    // The database took the write and was gone before it had said so. The giver's next report would claim the player again.
    [Theory]
    [InlineData(null, null)]
    [InlineData("FATAL", "57P01")]
    [InlineData("PANIC", "58030")]
    public async Task AClaimThatMayHaveBeenTakenIsSettledBeforeAnyOther(string? severity, string? code)
    {
        DbException gone = severity is null ? new NpgsqlException("gone") : new PostgresException("ending the connection", severity, severity, code!);
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.Report(1, 1, [], 1, new InTransit(7, 2));
        await world.UntilAsync(() => world.Replies(1).Count == 1);
        world.Store.After = what => what == "claim" ? throw gone : Task.CompletedTask;
        world.Report(2, 2, [7], 1);
        await world.UntilAsync(() => world.Said(Gone) == 1);
        world.Store.After = null;

        world.Report(1, 1, [], 2, new InTransit(7, 2));

        await world.UntilAsync(() => world.Replies(1).Count == 2);
        Assert.Equal([7], world.Replies(1)[1].Taken);
        Assert.Equal(1, Assert.Single(world.Replies(2)).Number);
        Assert.Equal(0, OwnershipCounts.Count(await world.Store.HistoryAsync(CancellationToken.None), []).Twice);
    }

    // A no is an answer: asking again would only give the same no, and hold up everybody else.
    [Fact]
    public async Task AClaimThatTheDatabaseRefusesHoldsUpNoOneElse()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        var asked = 0;
        world.Store.Before = what => what == "claim" && Interlocked.Increment(ref asked) == 1
            ? throw new PostgresException("duplicate key value", "ERROR", "ERROR", "23505")
            : Task.CompletedTask;
        world.Report(1, 1, [7], 1);
        world.Report(2, 2, [8], 1);

        await world.UntilAsync(() => world.Replies(2).Count == 1);
        Assert.Empty(world.Replies(1));
        Assert.Equal(2, asked);
    }

    // One server's claim is refused each time and the other's is taken. That the database is gone and back is not said of it.
    [Fact]
    public async Task ARefusalIsSaidOnceForItsCodeAndIsNotADatabaseThatIsGone()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        var asked = 0;
        world.Store.Before = what => what == "claim" && Interlocked.Increment(ref asked) % 2 == 1
            ? throw new PostgresException("no", "ERROR", "ERROR", asked > 6 ? "42P01" : "23505")
            : Task.CompletedTask;
        for (var i = 1; i <= 4; i++)
        {
            world.Report(1, 1, [7], i);
            world.Report(2, 2, [8], i);
        }

        await world.UntilAsync(() => world.Replies(2).Count == 4);

        Assert.Equal((0, 0), (world.Said(Gone), world.Said(Back)));
        Assert.Equal((1, 1), (world.Said($"{Refuses}: 23505"), world.Said($"{Refuses}: 42P01")));
        Assert.Equal(2, world.Said(Refuses));
    }

    [Fact]
    public async Task ADatabaseThatRefusesIsBack()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        world.Store.Before = _ => throw new NpgsqlException("gone");
        world.Report(1, 1, [7], 1);
        await world.UntilAsync(() => world.Said(Gone) == 1);

        world.Store.Before = _ => throw new PostgresException("no", "ERROR", "ERROR", "23505");
        world.Report(1, 1, [7], 2);

        await world.UntilAsync(() => world.Said(Refuses) == 1);
        Assert.Equal((1, 1), (world.Said(Gone), world.Said(Back)));
    }
}

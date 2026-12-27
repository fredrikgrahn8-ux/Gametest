using Gametest.Rules.Protocol;

namespace Gametest.Services.Tests;

/// <summary>
/// The world module waits for its database: a report counts from when it came and not from when it is handled, so that a wait throws
/// out no server that reported meanwhile, and one that is silent goes as soon as ever.
/// </summary>
public class WorldHostWaitsTests
{
    // Cell server 1's write waits. What comes meanwhile lies in the queue: 2's report, the check, and 1's next one.
    [Fact]
    public async Task AWaitForTheDatabaseThrowsOutNoServerThatReportedMeanwhile()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        var wait = world.Store.Hold("claim");
        world.Report(1, 1, [7], 1);
        await WorldInHand.QueuedAsync();
        for (var second = 1; second <= 5; second++)
        {
            world.Clock.Pass(1);
            world.Report(2, 2, [8], second);
            await WorldInHand.QueuedAsync();
            world.Clock.Tick();
            await WorldInHand.QueuedAsync();
            world.Report(1, 1, [7], second + 1);
            await WorldInHand.QueuedAsync();
        }

        wait.SetResult();
        await world.UntilHandledAsync();
        world.Clock.Tick();
        await WorldInHand.QueuedAsync();
        await world.UntilHandledAsync();

        Assert.Empty(world.Changes);
        Assert.Equal((6, 5), (world.Replies(1).Count, world.Replies(2).Count));
    }

    // The same wait, while cell server 1 fell silent just after it began.
    [Fact]
    public async Task AServerThatIsSilentThroughAWaitIsThrownOutAtTheFirstCheckThatFindsIt()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        var wait = world.Store.Hold("claim");
        world.Report(1, 1, [7], 1);
        await WorldInHand.QueuedAsync();
        for (var second = 1; second <= 4; second++)
        {
            world.Clock.Pass(1);
            world.Report(2, 2, [8], second);
            await WorldInHand.QueuedAsync();
        }

        world.Clock.Tick();
        await WorldInHand.QueuedAsync();
        wait.SetResult();

        await world.UntilAsync(() => world.Changes.Count == 1);
        Assert.Equal([new Move(1, 2)], world.Changes[0].Moves);
    }

    // Its last report lies in the queue behind the other's write. It is no sign that the server lives when it is handled.
    [Fact]
    public async Task AReportThatHasLainInTheQueueDoesNotCountFromWhenItIsHandled()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        var wait = world.Store.Hold("claim");
        world.Report(2, 2, [8], 1);
        await WorldInHand.QueuedAsync();
        world.Report(1, 1, [7], 1);
        await WorldInHand.QueuedAsync();
        world.Clock.Pass(4);
        world.Report(2, 2, [8], 2);
        await WorldInHand.QueuedAsync();
        world.Clock.Tick();
        await WorldInHand.QueuedAsync();

        wait.SetResult();
        await world.UntilHandledAsync();

        Assert.Equal([new Move(1, 2)], Assert.Single(world.Changes).Moves);
    }

    [Fact]
    public async Task WithAQuickDatabaseASilentServerIsThrownOutAfterThreeSecondsAsBefore()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        for (var second = 1; second <= 3; second++)
        {
            world.Clock.Pass(1);
            world.Report(2, 2, [8], second);
            await WorldInHand.QueuedAsync();
            world.Clock.Tick();
            await WorldInHand.QueuedAsync();
        }

        await world.UntilHandledAsync();
        Assert.Empty(world.Changes);

        world.Clock.Pass(0.1);
        world.Clock.Tick();

        await world.UntilAsync(() => world.Changes.Count == 1);
        Assert.Equal([new Move(1, 2)], world.Changes[0].Moves);
    }

    // It cannot report before it is answered, and the answer waits for the map to be saved.
    [Fact]
    public async Task AServerWhoseNumberWasLongInComingIsNotSilentWhenItGetsIt()
    {
        await using var world = await WorldInHand.WithTwoServersAsync();
        var wait = world.Store.Hold("map");
        world.Ask(Subjects.WorldAssignment, new AssignmentRequest(1), "again");
        await WorldInHand.QueuedAsync();
        world.Clock.Pass(5);
        wait.SetResult();
        await world.UntilAsync(() => world.Heard("again").Count == 1);
        await world.UntilHandledAsync();
        world.ForgetChanges();

        world.Report(2, 2, [8], 1);
        await WorldInHand.QueuedAsync();
        world.Clock.Tick();
        await WorldInHand.QueuedAsync();
        await world.UntilHandledAsync();

        Assert.Empty(world.Changes);
    }
}

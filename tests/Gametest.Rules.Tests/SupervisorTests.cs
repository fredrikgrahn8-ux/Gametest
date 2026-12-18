namespace Gametest.Rules.Tests;

public class SupervisorTests
{
    [Fact]
    public async Task ACancelledRunEndsCleanlyAndLogsNothing()
    {
        using var cancel = new CancellationTokenSource();
        var log = new StringWriter();
        var run = Supervisor.RunAsync("the thing", log, cancel.Token, WaitForever, WaitForever);

        await cancel.CancelAsync();

        Assert.True(await run);
        Assert.Equal("", log.ToString());
    }

    [Fact]
    public async Task APartThatFailsStopsTheOthersAndIsLogged()
    {
        var log = new StringWriter();
        var otherEnded = false;

        var healthy = await Supervisor.RunAsync(
            "the thing",
            log,
            CancellationToken.None,
            _ => Task.FromException(new InvalidOperationException("boom")),
            async token =>
            {
                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                finally
                {
                    otherEnded = true;
                }
            });

        Assert.False(healthy);
        Assert.True(otherEnded);
        Assert.Equal($"the thing stops because a part of it failed: boom{Environment.NewLine}", log.ToString());
    }

    [Fact]
    public async Task APartThatEndsWithoutCancellationIsLoggedAsUnexpected()
    {
        var log = new StringWriter();

        var healthy = await Supervisor.RunAsync("the thing", log, CancellationToken.None, _ => Task.CompletedTask, WaitForever);

        Assert.False(healthy);
        Assert.Equal($"the thing stops because a part of it ended unexpectedly{Environment.NewLine}", log.ToString());
    }

    private static async Task WaitForever(CancellationToken token) => await Task.Delay(Timeout.Infinite, token);
}

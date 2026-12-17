using Gametest.Rules.Protocol;
using Gametest.Rules.Services;

namespace Gametest.Rules.Tests.Services;

public class ServiceRunnerTests
{
    private static readonly byte[] Hello = Codec.EncodeInternal(new HelloRequest("test"));

    [Fact]
    public async Task EveryModuleAnswersHelloThroughTheBus()
    {
        var bus = new MemoryMessageBus();
        var log = new StringWriter();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new TestModule("alpha"), new TestModule("beta")], log, Fast).RunAsync(cancel.Token);

        await WaitForLogAsync(log, "every service answered: alpha, beta");
        var reply = await bus.AskAsync("service.alpha.hello", Hello, TimeSpan.FromSeconds(1), CancellationToken.None);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.Contains("services listening: alpha, beta", log.ToString());
        Assert.Equal(new HelloReply("alpha", "alpha does its work"), Codec.DecodeInternal<HelloReply>(reply!));
    }

    [Fact]
    public async Task TheRollCallStartsOnlyAfterEveryModuleListens()
    {
        var bus = new MemoryMessageBus();
        var log = new StringWriter();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new TestModule("alpha"), new TestModule("beta"), new TestModule("gamma")], log, Fast).RunAsync(cancel.Token);

        await WaitForLogAsync(log, "every service answered");
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        var events = bus.Events;
        Assert.Equal(3, bus.SubscribeCount);
        Assert.Equal(["subscribe", "subscribe", "subscribe"], events.Take(3));
        Assert.DoesNotContain("subscribe", events.Skip(3));
    }

    [Fact]
    public async Task GarbageGetsNoReplyAndTheNextHelloIsAnswered()
    {
        var bus = new MemoryMessageBus();
        var log = new StringWriter();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new TestModule("alpha")], log, Fast).RunAsync(cancel.Token);
        await WaitForLogAsync(log, "every service answered");
        var wait = TimeSpan.FromMilliseconds(100);

        var garbage = await bus.AskAsync("service.alpha.hello", [1, 2, 3], wait, CancellationToken.None);
        var empty = await bus.AskAsync("service.alpha.hello", Codec.EncodeInternal(new HelloRequest("")), wait, CancellationToken.None);
        var good = await bus.AskAsync("service.alpha.hello", Hello, TimeSpan.FromSeconds(1), CancellationToken.None);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.Null(garbage);
        Assert.Null(empty);
        Assert.NotNull(good);
    }

    [Fact]
    public async Task AServiceThatAnswersLateStillCounts()
    {
        var bus = new MemoryMessageBus();
        var log = new StringWriter();
        var late = new LateModule("late", silentFirst: 2);
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [late], log, new RollCallTiming(TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(2))).RunAsync(cancel.Token);

        await WaitForLogAsync(log, "every service answered: late");
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.Equal(3, bus.Asks("service.late.hello"));
    }

    [Fact]
    public async Task AServiceThatNeverAnswersStopsTheRunner()
    {
        var bus = new MemoryMessageBus();
        var log = new StringWriter();
        var runner = new ServiceRunner(bus, [new LateModule("mute", silentFirst: int.MaxValue)], log, new RollCallTiming(TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(1)));

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(CancellationToken.None));

        Assert.Equal("no answer within 1 s from mute", failure.Message);
        Assert.InRange(bus.Asks("service.mute.hello"), 15, 21);
        Assert.DoesNotContain("every service answered", log.ToString());
    }

    [Fact]
    public void TheDefaultRollCallIsOneSecondAndTenSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), RollCallTiming.Default.Every);
        Assert.Equal(TimeSpan.FromSeconds(10), RollCallTiming.Default.Limit);
    }

    [Fact]
    public async Task CancellingDuringTheRollCallIsNotAFailure()
    {
        var bus = new MemoryMessageBus();
        var log = new StringWriter();
        using var cancel = new CancellationTokenSource();
        var runner = new ServiceRunner(bus, [new LateModule("mute", silentFirst: int.MaxValue)], log, new RollCallTiming(TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(5)));

        cancel.CancelAfter(TimeSpan.FromMilliseconds(300));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.RunAsync(cancel.Token));

        Assert.DoesNotContain("no answer", log.ToString());
    }

    [Fact]
    public async Task TwoModulesWithOneNameAreRefused()
    {
        var bus = new MemoryMessageBus();
        var runner = new ServiceRunner(bus, [new TestModule("alpha"), new TestModule("alpha")], new StringWriter(), Fast);

        await Assert.ThrowsAsync<ArgumentException>(() => runner.RunAsync(CancellationToken.None));

        Assert.Equal(0, bus.SubscribeCount);
    }

    private static RollCallTiming Fast => new(TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(5));

    private static async Task WaitForLogAsync(StringWriter log, string text)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!log.ToString().Contains(text, StringComparison.Ordinal))
        {
            Assert.True(DateTime.UtcNow < deadline, $"'{text}' was never logged.");
            await Task.Delay(10);
        }
    }

    private sealed class TestModule(string name) : ServiceModule(name, $"{name} does its work");

    private sealed class LateModule(string name, int silentFirst) : ServiceModule(name, "answers late")
    {
        private int _seen;

        public override byte[]? Answer(byte[] request) =>
            Interlocked.Increment(ref _seen) <= silentFirst ? null : base.Answer(request);
    }
}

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
        var log = new SafeLog();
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
        var log = new SafeLog();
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
        var log = new SafeLog();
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
        var log = new SafeLog();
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
        var log = new SafeLog();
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
        var log = new SafeLog();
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
        var runner = new ServiceRunner(bus, [new TestModule("alpha"), new TestModule("alpha")], new SafeLog(), Fast);

        await Assert.ThrowsAsync<ArgumentException>(() => runner.RunAsync(CancellationToken.None));

        Assert.Equal(0, bus.SubscribeCount);
    }

    [Fact]
    public async Task AModuleWhoseAnswerThrowsIsLoggedOnceAndKeepsServing()
    {
        var bus = new MemoryMessageBus();
        var log = new SafeLog();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new ThrowingModule("shaky", throwTimes: 2)], log, Fast).RunAsync(cancel.Token);
        await WaitForLogAsync(log, "every service answered");

        var answered = await bus.AskAsync("service.shaky.hello", Hello, TimeSpan.FromSeconds(1), CancellationToken.None);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.NotNull(answered);
        Assert.Equal(1, Occurrences(log.ToString(), "the shaky service failed on a request: shaky is broken"));
    }

    [Fact]
    public async Task ASubscriptionThatEndsByItselfFailsTheRunPromptly()
    {
        var bus = new MemoryMessageBus { CompleteSubscriptions = true };
        var runner = new ServiceRunner(bus, [new TestModule("alpha")], new SafeLog(), Fast);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2)));

        Assert.Equal("the alpha service stopped listening", failure.Message);
    }

    [Fact]
    public async Task CancellingAServingRunLogsNoFailure()
    {
        var bus = new MemoryMessageBus();
        var log = new SafeLog();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new TestModule("alpha")], log, Fast).RunAsync(cancel.Token);
        await WaitForLogAsync(log, "every service answered");

        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.DoesNotContain("failed", log.ToString());
        Assert.DoesNotContain("stopped listening", log.ToString());
    }

    [Fact]
    public async Task TwoModulesWithOneSubjectAreRefused()
    {
        var bus = new MemoryMessageBus();
        var runner = new ServiceRunner(bus, [new TestModule("alpha"), new SameSubject("beta", "service.alpha.hello")], new SafeLog(), Fast);

        await Assert.ThrowsAsync<ArgumentException>(() => runner.RunAsync(CancellationToken.None));

        Assert.Equal(0, bus.SubscribeCount);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("other message")]
    public async Task AReplyThatIsNotAValidHelloReplyCountsAsNoAnswer(string kind)
    {
        var bus = new MemoryMessageBus();
        byte[] odd = kind == "invalid"
            ? Codec.EncodeInternal(new HelloReply("", ""))
            : Codec.EncodeInternal(new JoinRequest(1));
        var runner = new ServiceRunner(bus, [new FixedReply("odd", odd)], new SafeLog(), new RollCallTiming(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(300)));

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(CancellationToken.None));

        Assert.Equal("no answer within 0 s from odd", failure.Message);
    }

    [Theory]
    [InlineData("nats")]
    [InlineData("cancelled")]
    public async Task AReplyThatCannotBeSentIsLoggedOnceAndTheModuleKeepsServing(string kind)
    {
        var bus = new MemoryMessageBus();
        var log = new SafeLog();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new TestModule("alpha")], log, Fast).RunAsync(cancel.Token);
        await WaitForLogAsync(log, "every service answered");
        Exception broken = kind == "nats" ? new InvalidDataException("ReplyTo is empty") : new OperationCanceledException("reply gave up");

        Assert.True(bus.Deliver("service.alpha.hello", new BusRequest(Hello, (_, _) => throw broken)));
        Assert.True(bus.Deliver("service.alpha.hello", new BusRequest(Hello, (_, _) => throw broken)));
        var answered = await bus.AskAsync("service.alpha.hello", Hello, TimeSpan.FromSeconds(1), CancellationToken.None);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.NotNull(answered);
        Assert.Equal(1, Occurrences(log.ToString(), $"the alpha service failed on a request: {broken.Message}"));
    }

    [Fact]
    public async Task AnAnswerThatThrowsCancellationWhileTheRunGoesOnIsAFailedRequest()
    {
        var bus = new MemoryMessageBus();
        var log = new SafeLog();
        using var cancel = new CancellationTokenSource();
        var run = new ServiceRunner(bus, [new CancellingModule("edgy")], log, Fast).RunAsync(cancel.Token);
        await WaitForLogAsync(log, "every service answered");

        var answered = await bus.AskAsync("service.edgy.hello", Hello, TimeSpan.FromSeconds(1), CancellationToken.None);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        Assert.NotNull(answered);
        Assert.Equal(1, Occurrences(log.ToString(), "the edgy service failed on a request: edgy gave up"));
    }

    [Fact]
    public async Task AnAskThatThrowsFailsTheRunPromptly()
    {
        var bus = new FailingAskBus(new MemoryMessageBus());
        var log = new SafeLog();
        var runner = new ServiceRunner(bus, [new TestModule("alpha")], log, Fast);

        var failure = await Assert.ThrowsAsync<IOException>(() => runner.RunAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2)));

        Assert.Equal("the bus is gone", failure.Message);
        Assert.DoesNotContain("every service answered", log.ToString());
    }

    private static int Occurrences(string text, string part) =>
        (text.Length - text.Replace(part, "", StringComparison.Ordinal).Length) / part.Length;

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

    private sealed class ThrowingModule(string name, int throwTimes) : ServiceModule(name, "breaks")
    {
        private int _seen;

        public override byte[]? Answer(byte[] request) =>
            Interlocked.Increment(ref _seen) <= throwTimes ? throw new InvalidOperationException($"{Name} is broken") : base.Answer(request);
    }

    private sealed class SameSubject(string name, string subject) : IServiceModule
    {
        public string Name { get; } = name;

        public string Responsibility => "shares";

        public string Subject { get; } = subject;

        public byte[]? Answer(byte[] request) => null;
    }

    private sealed class FixedReply(string name, byte[] reply) : IServiceModule
    {
        public string Name { get; } = name;

        public string Responsibility => "odd";

        public string Subject { get; } = Subjects.ServiceHello(name);

        public byte[]? Answer(byte[] request) => reply;
    }

    // Throws cancellation on its first request only, while nothing has cancelled the run.
    private sealed class CancellingModule(string name) : ServiceModule(name, "gives up")
    {
        private int _seen;

        public override byte[]? Answer(byte[] request) =>
            Interlocked.Increment(ref _seen) == 1 ? throw new OperationCanceledException($"{Name} gave up") : base.Answer(request);
    }

    private sealed class FailingAskBus(MemoryMessageBus inner) : IMessageBus
    {
        public Task<IBusSubscription> SubscribeAsync(string subject, CancellationToken cancellation) => inner.SubscribeAsync(subject, cancellation);

        public Task<byte[]?> AskAsync(string subject, byte[] request, TimeSpan timeout, CancellationToken cancellation) =>
            throw new IOException("the bus is gone");
    }

    private sealed class TestModule(string name) : ServiceModule(name, $"{name} does its work");

    private sealed class LateModule(string name, int silentFirst) : ServiceModule(name, "answers late")
    {
        private int _seen;

        public override byte[]? Answer(byte[] request) =>
            Interlocked.Increment(ref _seen) <= silentFirst ? null : base.Answer(request);
    }
}

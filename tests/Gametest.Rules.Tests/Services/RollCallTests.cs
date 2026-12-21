using System.Collections.Concurrent;
using Gametest.Rules.Protocol;
using Gametest.Rules.Services;

namespace Gametest.Rules.Tests.Services;

public class RollCallTests
{
    private static readonly TimeSpan Every = TimeSpan.FromMilliseconds(50);

    [Fact]
    public void TheDefaultRollCallAsksOnceASecondForTenSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), RollCall.Every);
        Assert.Equal(TimeSpan.FromSeconds(10), RollCall.Limit);
    }

    [Fact]
    public void TheLinesNameEveryServiceInOrder()
    {
        IServiceModule[] modules = [new TestModule("alpha"), new TestModule("beta")];

        Assert.Equal("services listening: alpha, beta", RollCall.ListeningLine(modules));
        Assert.Equal("every service answered: alpha, beta", RollCall.AnsweredLine(modules));
    }

    [Fact]
    public async Task EveryServiceThatAnswersHelloIsAskedOnce()
    {
        var asks = new Asks([new TestModule("alpha"), new TestModule("beta")]);

        await RollCall.CallAsync(asks.Modules, asks.AskAsync, Every, TimeSpan.FromSeconds(5), CancellationToken.None);

        Assert.Equal(1, asks.Count("service.alpha.hello"));
        Assert.Equal(1, asks.Count("service.beta.hello"));
    }

    [Fact]
    public async Task AServiceThatAnswersLateStillCounts()
    {
        var asks = new Asks([new LateModule("late", silentFirst: 2), new TestModule("prompt")]);

        await RollCall.CallAsync(asks.Modules, asks.AskAsync, Every, TimeSpan.FromSeconds(5), CancellationToken.None);

        Assert.Equal(3, asks.Count("service.late.hello"));
        Assert.Equal(1, asks.Count("service.prompt.hello"));
    }

    [Fact]
    public async Task AServiceThatNeverAnswersFailsTheRollCallNamingIt()
    {
        var asks = new Asks([new LateModule("mute", silentFirst: int.MaxValue), new TestModule("prompt"), new LateModule("quiet", silentFirst: int.MaxValue)]);
        var time = new SkippingTimeProvider();

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => RollCall.CallAsync(asks.Modules, asks.AskAsync, Every, TimeSpan.FromSeconds(1), CancellationToken.None, time));

        Assert.Equal("no answer within 1 s from mute, quiet", failure.Message);
        // On a clock that only moves when the roll call waits: asked at 0, 50, ... 1000 ms, exactly every 50 ms and no faster.
        Assert.Equal(21, asks.Count("service.mute.hello"));
        Assert.Equal(1, asks.Count("service.prompt.hello"));
        Assert.Equal(TimeSpan.FromSeconds(1), time.Elapsed);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("other message")]
    [InlineData("garbage")]
    public async Task AReplyThatIsNotAValidHelloReplyCountsAsNoAnswer(string kind)
    {
        byte[] odd = kind switch
        {
            "invalid" => Codec.EncodeInternal(new HelloReply("", "")),
            "other message" => Codec.EncodeInternal(new JoinRequest(1)),
            _ => [1, 2, 3],
        };

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => RollCall.CallAsync([new TestModule("odd")], (_, _, _) => Task.FromResult<byte[]?>(odd), Every, TimeSpan.FromMilliseconds(300), CancellationToken.None));

        Assert.Equal("no answer within 0 s from odd", failure.Message);
    }

    [Fact]
    public async Task AnAskThatThrowsFailsTheRollCallAtOnce()
    {
        var failure = await Assert.ThrowsAsync<IOException>(
            () => RollCall.CallAsync([new TestModule("alpha")], (_, _, _) => throw new IOException("the bus is gone"), Every, TimeSpan.FromSeconds(5), CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(2)));

        Assert.Equal("the bus is gone", failure.Message);
    }

    [Fact]
    public async Task CancellingDuringTheRollCallIsNotAFailure()
    {
        var asks = new Asks([new LateModule("mute", silentFirst: int.MaxValue)]);
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => RollCall.CallAsync(asks.Modules, asks.AskAsync, Every, TimeSpan.FromSeconds(5), cancel.Token));
    }

    // Asks a module directly by its subject, as the bus would carry the bytes.
    private sealed class Asks(IServiceModule[] modules)
    {
        private readonly ConcurrentDictionary<string, int> _counts = new();

        public IServiceModule[] Modules => modules;

        public int Count(string subject) => _counts.GetValueOrDefault(subject);

        public Task<byte[]?> AskAsync(string subject, byte[] request, CancellationToken cancellation)
        {
            _counts.AddOrUpdate(subject, 1, (_, n) => n + 1);
            return Task.FromResult(modules.Single(m => m.Subject == subject).Answer(request));
        }
    }

    private sealed class TestModule(string name) : ServiceModule(name, $"{name} does its work");

    private sealed class LateModule(string name, int silentFirst) : ServiceModule(name, "answers late")
    {
        private int _seen;

        public override byte[]? Answer(byte[] request) =>
            Interlocked.Increment(ref _seen) <= silentFirst ? null : base.Answer(request);
    }

    // A clock that moves only when something waits on it: a timer jumps it forward by its delay and fires at once.
    private sealed class SkippingTimeProvider : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public TimeSpan Elapsed => TimeSpan.FromTicks(Interlocked.Read(ref _ticks));

        public override long GetTimestamp() => Interlocked.Read(ref _ticks);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (dueTime != Timeout.InfiniteTimeSpan)
            {
                Interlocked.Add(ref _ticks, dueTime.Ticks);
                ThreadPool.QueueUserWorkItem(_ => callback(state));
            }

            return new NoTimer();
        }
    }

    private sealed class NoTimer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => false;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

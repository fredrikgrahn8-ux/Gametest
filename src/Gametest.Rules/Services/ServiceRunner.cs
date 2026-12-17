using System.Globalization;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Services;

/// <summary>How often the roll call asks the services that have not answered, and how long it goes on.</summary>
public sealed record RollCallTiming(TimeSpan Every, TimeSpan Limit)
{
    public static RollCallTiming Default { get; } = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10));
}

/// <summary>
/// Serves every module on its subject, then holds a roll call: asks each module <c>hello</c> until all have answered
/// or the limit passes, which fails the run. After that it serves until cancelled.
/// </summary>
public sealed class ServiceRunner(IMessageBus bus, IReadOnlyList<IServiceModule> modules, TextWriter log, RollCallTiming? timing = null)
{
    private readonly RollCallTiming _timing = timing ?? RollCallTiming.Default;

    public async Task RunAsync(CancellationToken cancellation)
    {
        var duplicate = modules.GroupBy(m => m.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new ArgumentException($"Two modules are named '{duplicate.Key}'.");
        }

        var subscriptions = new List<IBusSubscription>();
        try
        {
            foreach (var module in modules)
            {
                subscriptions.Add(await bus.SubscribeAsync(module.Subject, cancellation).ConfigureAwait(false));
            }

            await log.WriteLineAsync($"services listening: {Names(modules)}").ConfigureAwait(false);

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var tasks = new List<Task> { RollCallAsync(linked) };
            for (var i = 0; i < modules.Count; i++)
            {
                tasks.Add(ServeAsync(modules[i], subscriptions[i], linked.Token));
            }

            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        finally
        {
            foreach (var subscription in subscriptions)
            {
                await subscription.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private static string Names(IEnumerable<IServiceModule> list) => string.Join(", ", list.Select(m => m.Name));

    private static async Task ServeAsync(IServiceModule module, IBusSubscription subscription, CancellationToken cancellation)
    {
        await foreach (var request in subscription.ReadAllAsync(cancellation).ConfigureAwait(false))
        {
            var reply = module.Answer(request.Data);
            if (reply is not null)
            {
                await request.ReplyAsync(reply, cancellation).ConfigureAwait(false);
            }
        }
    }

    // Fails the whole run by cancelling the serving loops, so that RunAsync ends with this failure and not with theirs.
    private async Task RollCallAsync(CancellationTokenSource serving)
    {
        try
        {
            await CallAsync(serving.Token).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            await serving.CancelAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task CallAsync(CancellationToken cancellation)
    {
        var hello = Codec.EncodeInternal(new HelloRequest("service-host"));
        var unanswered = modules.ToList();
        var started = TimeProvider.System.GetTimestamp();

        while (unanswered.Count > 0)
        {
            var tickStarted = TimeProvider.System.GetTimestamp();
            var asked = unanswered.ToList();
            var replies = await Task.WhenAll(asked.Select(m => bus.AskAsync(m.Subject, hello, _timing.Every, cancellation))).ConfigureAwait(false);
            for (var i = 0; i < asked.Count; i++)
            {
                if (replies[i] is { } data && Codec.TryDecodeInternal<HelloReply>(data) is { } reply && reply.IsValid())
                {
                    unanswered.Remove(asked[i]);
                }
            }

            if (unanswered.Count == 0)
            {
                break;
            }

            if (TimeProvider.System.GetElapsedTime(started) >= _timing.Limit)
            {
                var seconds = ((int)_timing.Limit.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                throw new InvalidOperationException($"no answer within {seconds} s from {Names(unanswered)}");
            }

            var rest = _timing.Every - TimeProvider.System.GetElapsedTime(tickStarted);
            if (rest > TimeSpan.Zero)
            {
                await Task.Delay(rest, cancellation).ConfigureAwait(false);
            }
        }

        await log.WriteLineAsync($"every service answered: {Names(modules)}").ConfigureAwait(false);
    }
}

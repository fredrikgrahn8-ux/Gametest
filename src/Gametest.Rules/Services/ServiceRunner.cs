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
    private readonly TextWriter _log = TextWriter.Synchronized(log);

    public async Task RunAsync(CancellationToken cancellation)
    {
        var duplicate = modules.GroupBy(m => m.Subject, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new ArgumentException($"Two modules answer on '{duplicate.Key}'.");
        }

        var subscriptions = new List<IBusSubscription>();
        try
        {
            foreach (var module in modules)
            {
                subscriptions.Add(await bus.SubscribeAsync(module.Subject, cancellation).ConfigureAwait(false));
            }

            await _log.WriteLineAsync($"services listening: {Names(modules)}").ConfigureAwait(false);

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var tasks = new List<Task> { RollCallAsync(linked) };
            for (var i = 0; i < modules.Count; i++)
            {
                tasks.Add(ServeAsync(modules[i], subscriptions[i], linked));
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

    // A loop that ends or faults while the run goes on stops the whole run, so that no module is silently dead.
    private async Task ServeAsync(IServiceModule module, IBusSubscription subscription, CancellationTokenSource serving)
    {
        try
        {
            await ServeRequestsAsync(module, subscription, serving.Token).ConfigureAwait(false);
            serving.Token.ThrowIfCancellationRequested();
            throw new InvalidOperationException($"the {module.Name} service stopped listening");
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await serving.CancelAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task ServeRequestsAsync(IServiceModule module, IBusSubscription subscription, CancellationToken cancellation)
    {
        var failureLogged = false;
        await foreach (var request in subscription.ReadAllAsync(cancellation).ConfigureAwait(false))
        {
            try
            {
                if (module.Answer(request.Data) is { } reply)
                {
                    await request.ReplyAsync(reply, cancellation).ConfigureAwait(false);
                }
            }
            catch (Exception e) when (!cancellation.IsCancellationRequested)
            {
                // An answer that throws, or a reply that cannot be sent (a request with no reply subject), counts as
                // a bad request: no reply, and the module keeps serving.
                if (!failureLogged)
                {
                    failureLogged = true;
                    await _log.WriteLineAsync($"the {module.Name} service failed on a request: {e.Message}").ConfigureAwait(false);
                }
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
        catch (Exception) when (!serving.IsCancellationRequested)
        {
            // Any failure, not only a missing answer, so that the run never goes on with no roll call.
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

        await _log.WriteLineAsync($"every service answered: {Names(modules)}").ConfigureAwait(false);
    }
}

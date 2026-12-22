using System.Globalization;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Services;

/// <summary>
/// The service host's roll call at start: asks every module <c>hello</c> on its subject until all have answered, or
/// fails naming those that have not. How a question travels is the caller's; only bytes cross it.
/// </summary>
public static class RollCall
{
    /// <summary>How often a service that has not answered is asked again, and how long each ask waits.</summary>
    public static TimeSpan Every { get; } = TimeSpan.FromSeconds(1);

    /// <summary>How long the roll call goes on before it fails.</summary>
    public static TimeSpan Limit { get; } = TimeSpan.FromSeconds(10);

    public static string ListeningLine(IEnumerable<IServiceModule> modules) => $"services listening: {Names(modules)}";

    public static string AnsweredLine(IEnumerable<IServiceModule> modules) => $"every service answered: {Names(modules)}";

    /// <summary>
    /// Returns once every module has answered with a valid <see cref="HelloReply"/>. Throws
    /// <see cref="InvalidOperationException"/> after <paramref name="limit"/>; a failing ask fails it at once.
    /// </summary>
    /// <param name="ask">Sends a request to a subject: the reply, or null when none came.</param>
    /// <param name="time">The clock the limit and the waits run on; the system clock when null.</param>
    public static async Task CallAsync(
        IReadOnlyList<IServiceModule> modules,
        Func<string, byte[], CancellationToken, Task<byte[]?>> ask,
        TimeSpan every,
        TimeSpan limit,
        CancellationToken cancellation,
        TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(ask);

        time ??= TimeProvider.System;
        var hello = Codec.EncodeInternal(new HelloRequest("service-host"));
        var unanswered = modules.ToList();
        var started = time.GetTimestamp();

        while (true)
        {
            var tickStarted = time.GetTimestamp();
            var asked = unanswered.ToList();
            var replies = await Task.WhenAll(asked.Select(m => ask(m.Subject, hello, cancellation))).ConfigureAwait(false);
            for (var i = 0; i < asked.Count; i++)
            {
                if (replies[i] is { } data && Codec.TryDecodeInternal<HelloReply>(data) is { } reply && reply.IsValid())
                {
                    unanswered.Remove(asked[i]);
                }
            }

            if (unanswered.Count == 0)
            {
                return;
            }

            if (time.GetElapsedTime(started) >= limit)
            {
                var seconds = ((int)limit.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                throw new InvalidOperationException($"no answer within {seconds} s from {Names(unanswered)}");
            }

            var rest = every - time.GetElapsedTime(tickStarted);
            if (rest > TimeSpan.Zero)
            {
                await Task.Delay(rest, time, cancellation).ConfigureAwait(false);
            }
        }
    }

    private static string Names(IEnumerable<IServiceModule> modules) => string.Join(", ", modules.Select(m => m.Name));
}

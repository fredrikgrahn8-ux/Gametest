using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Services;
using NATS.Client.Core;
using NATS.Client.Services;
using NATS.Net;

namespace Gametest.ServiceHost;

/// <summary>
/// Hosts each module as a NATS service with one endpoint, <c>hello</c>, on its subject, then holds the roll call over
/// NATS. The serving, error replies and discovery (<c>$SRV.PING</c>, <c>$SRV.INFO</c>) are NATS.Client.Services'.
/// </summary>
internal static class ServiceEndpoints
{
    private static Task AddEndpointAsync(INatsSvcServer service, Func<string, byte[], CancellationToken, Task<byte[]?>> answer, string name, string subject, CancellationToken cancellation) =>
        service.AddEndpointAsync<byte[]>(
            async msg =>
            {
                if (await answer(subject, msg.Data ?? [], cancellation).ConfigureAwait(false) is { } reply)
                {
                    await msg.ReplyAsync(reply, cancellationToken: cancellation).ConfigureAwait(false);
                }
            },
            name: name,
            subject: subject,
            cancellationToken: cancellation).AsTask();

    /// <summary>How long a <c>world.map</c> request waits, and how often it is asked until one answer is taken.</summary>
    private static readonly TimeSpan MapEvery = TimeSpan.FromSeconds(1);

    public static async Task RunAsync(INatsClient nats, IReadOnlyList<IServiceModule> modules, TextWriter log, CancellationToken cancellation)
    {
        var said = new HashSet<string>();
        var context = nats.CreateServicesContext();
        var services = new List<INatsSvcServer>();
        try
        {
            foreach (var module in modules)
            {
                var service = await context.AddServiceAsync(new NatsSvcConfig(module.Name, "0.1.0") { Description = module.Responsibility }, cancellation).ConfigureAwait(false);
                services.Add(service);

                // An answer that throws is caught by the library: it replies with a service error and keeps serving.
                await service.AddEndpointAsync<byte[]>(
                    async msg =>
                    {
                        if (module.Answer(msg.Data ?? []) is { } reply)
                        {
                            await msg.ReplyAsync(reply, cancellationToken: cancellation).ConfigureAwait(false);
                        }
                    },
                    name: "hello",
                    subject: module.Subject,
                    cancellationToken: cancellation).ConfigureAwait(false);

                if (module is ILedgerModule ledger)
                {
                    await AddEndpointAsync(service, ledger.AnswerLedgerAsync, "book", Subjects.EconomyBook, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, ledger.AnswerLedgerAsync, "sum", Subjects.EconomySum, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, ledger.AnswerLedgerAsync, "things", Subjects.EconomyThings, cancellation).ConfigureAwait(false);
                }

                if (module is ISavingModule saving)
                {
                    await AddEndpointAsync(service, saving.AnswerSavingAsync, "save", Subjects.SavingSave, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, saving.AnswerSavingAsync, "load", Subjects.SavingLoad, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, saving.AnswerSavingAsync, "loadthing", Subjects.SavingLoadThing, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, saving.AnswerSavingAsync, "persons", Subjects.SavingPersons, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, saving.AnswerSavingAsync, "remember", Subjects.SavingRemember, cancellation).ConfigureAwait(false);
                    await AddEndpointAsync(service, saving.AnswerSavingAsync, "loadplayers", Subjects.SavingLoadPlayers, cancellation).ConfigureAwait(false);
                }
            }

            // The feeding runs until cancelled; should it fail, the host fails with it instead of fencing nothing.
            var waiting = Task.Delay(Timeout.Infinite, cancellation);
            var keepers = modules.OfType<IFenceKeeper>().ToArray();
            var feeding = keepers.Length > 0
                ? Task.WhenAll(FollowMapsAsync(keepers, cancellation), AskForMapAsync(keepers, cancellation))
                : waiting;

            await log.WriteLineAsync(RollCall.ListeningLine(modules)).ConfigureAwait(false);
            await RollCall.CallAsync(modules, AskAsync, RollCall.Every, RollCall.Limit, cancellation).ConfigureAwait(false);
            await log.WriteLineAsync(RollCall.AnsweredLine(modules)).ConfigureAwait(false);
            await (await Task.WhenAny(feeding, waiting).ConfigureAwait(false)).ConfigureAwait(false);
        }
        finally
        {
            foreach (var service in services)
            {
                await service.DisposeAsync().ConfigureAwait(false);
            }
        }

        // The fences come from every partition change, and from one map asked for at start, both through FenceFeed.
        async Task FollowMapsAsync(IFenceKeeper[] keepers, CancellationToken token)
        {
            await foreach (var message in nats.SubscribeAsync<byte[]>(Subjects.PartitionChanged, cancellationToken: token).ConfigureAwait(false))
            {
                await FeedAsync(keepers, message.Data ?? []).ConfigureAwait(false);
            }
        }

        async Task AskForMapAsync(IFenceKeeper[] keepers, CancellationToken token)
        {
            using var timer = new PeriodicTimer(MapEvery);
            do
            {
                if (await AskOnceAsync(Subjects.WorldMap, [], MapEvery, token).ConfigureAwait(false) is { } answer
                    && Codec.TryDecodeInternal<PartitionMap>(answer) is not null)
                {
                    await FeedAsync(keepers, answer).ConfigureAwait(false);
                    return;
                }
            }
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
        }

        async Task FeedAsync(IFenceKeeper[] keepers, byte[] data)
        {
            IReadOnlyList<string> lines;
            lock (said)
            {
                lines = FenceFeed.Take(keepers, data, said);
            }

            foreach (var line in lines)
            {
                await log.WriteLineAsync(line).ConfigureAwait(false);
            }
        }

        Task<byte[]?> AskAsync(string subject, byte[] request, CancellationToken token) =>
            AskOnceAsync(subject, request, RollCall.Every, token);

        async Task<byte[]?> AskOnceAsync(string subject, byte[] request, TimeSpan timeout, CancellationToken token)
        {
            try
            {
                var reply = await nats.RequestAsync<byte[], byte[]>(subject, request, replyOpts: new NatsSubOpts { Timeout = timeout }, cancellationToken: token).ConfigureAwait(false);
                return reply.Data;
            }
            catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
            {
                return null;
            }
        }
    }
}

using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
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
    private static Task AddLedgerEndpointAsync(INatsSvcServer service, ILedgerModule ledger, string name, string subject, CancellationToken cancellation) =>
        service.AddEndpointAsync<byte[]>(
            async msg =>
            {
                if (await ledger.AnswerLedgerAsync(subject, msg.Data ?? [], cancellation).ConfigureAwait(false) is { } reply)
                {
                    await msg.ReplyAsync(reply, cancellationToken: cancellation).ConfigureAwait(false);
                }
            },
            name: name,
            subject: subject,
            cancellationToken: cancellation).AsTask();

    public static async Task RunAsync(INatsClient nats, IReadOnlyList<IServiceModule> modules, TextWriter log, CancellationToken cancellation)
    {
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
                    await AddLedgerEndpointAsync(service, ledger, "book", Subjects.EconomyBook, cancellation).ConfigureAwait(false);
                    await AddLedgerEndpointAsync(service, ledger, "sum", Subjects.EconomySum, cancellation).ConfigureAwait(false);
                    await AddLedgerEndpointAsync(service, ledger, "things", Subjects.EconomyThings, cancellation).ConfigureAwait(false);
                }
            }

            await log.WriteLineAsync(RollCall.ListeningLine(modules)).ConfigureAwait(false);
            await RollCall.CallAsync(modules, AskAsync, RollCall.Every, RollCall.Limit, cancellation).ConfigureAwait(false);
            await log.WriteLineAsync(RollCall.AnsweredLine(modules)).ConfigureAwait(false);
            await Task.Delay(Timeout.Infinite, cancellation).ConfigureAwait(false);
        }
        finally
        {
            foreach (var service in services)
            {
                await service.DisposeAsync().ConfigureAwait(false);
            }
        }

        async Task<byte[]?> AskAsync(string subject, byte[] request, CancellationToken token)
        {
            try
            {
                var reply = await nats.RequestAsync<byte[], byte[]>(subject, request, replyOpts: new NatsSubOpts { Timeout = RollCall.Every }, cancellationToken: token).ConfigureAwait(false);
                return reply.Data;
            }
            catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
            {
                return null;
            }
        }
    }
}

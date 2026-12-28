using System.Globalization;
using Gametest.Rules.Protocol;
using NATS.Client.Core;

namespace Gametest.ServiceHost;

// A world that is kept (docs/superpowers/specs/2026-12-26-inventory-design.md, "A world that is kept"): who lay down when all was
// closed, and where one stood in a world where a body outlives its window, is known before anyone is answered, or closing the
// window would be a way home with what one carried.
public sealed partial class WorldHost
{
    private static readonly TimeSpan KeptAnswerIn = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan KeptAskEvery = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan KeptSayEvery = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets a value indicating whether the world is kept from one evening to the next (<c>WORLD</c> is set): then the saved players
    /// are read before the world module answers anyone.
    /// </summary>
    public bool KeepsWorld { get; init; }

    /// <summary>
    /// Asks the saving for every player that is kept until it answers, and says what it waits for: at once when the first ask is
    /// not answered, and every ten seconds for as long as it takes.
    /// </summary>
    private async Task ResumeAsync(CancellationToken cancellation)
    {
        var request = Codec.EncodeInternal(new LoadPlayersRequest([]));
        var from = time.GetTimestamp();
        long? saidAt = null;
        while (true)
        {
            if (await AskKeptAsync(request, cancellation).ConfigureAwait(false) is { } kept)
            {
                world.Resume(kept.Players);
                await log.WriteLineAsync(string.Create(CultureInfo.InvariantCulture, $"the saving gave the {kept.Players.Length} players that are kept")).ConfigureAwait(false);
                return;
            }

            if (saidAt is null)
            {
                saidAt = time.GetTimestamp();
                await log.WriteLineAsync("waiting for the saving to give the players that are kept").ConfigureAwait(false);
            }
            else if (time.GetElapsedTime(saidAt.Value) >= KeptSayEvery)
            {
                saidAt = time.GetTimestamp();
                await log.WriteLineAsync(string.Create(
                    CultureInfo.InvariantCulture,
                    $"still waiting for the saving to give the players that are kept, after {(int)time.GetElapsedTime(from).TotalSeconds} s; nobody comes in before that")).ConfigureAwait(false);
            }

            await Task.Delay(KeptAskEvery, time, cancellation).ConfigureAwait(false);
        }
    }

    // Null when no answer came, or one that cannot be read.
    private async Task<LoadPlayersReply?> AskKeptAsync(byte[] request, CancellationToken cancellation)
    {
        try
        {
            var answer = await nats.RequestAsync<byte[], byte[]>(
                Subjects.SavingLoadPlayers, request, replyOpts: new NatsSubOpts { Timeout = KeptAnswerIn }, cancellationToken: cancellation).ConfigureAwait(false);
            return answer.Data is { } data && Codec.TryDecodeInternal<LoadPlayersReply>(data) is { } reply && reply.IsValid() ? reply : null;
        }
        catch (NatsException)
        {
            return null;
        }
    }
}

using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Gametest.Client.Net;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;

namespace Gametest.Bot;

/// <summary>
/// A run of bots in one process: each bot is a player with its own <see cref="Connection"/> to the gateway, the
/// client's own. One loop polls them all 20 times a second and sends each welcomed bot's state every 100 ms, by
/// <see cref="BotWalk"/> from its <c>Welcome</c> place. At the end each bot says goodbye and its record is kept.
/// </summary>
public sealed class BotRun(IPAddress address, int count, TimeSpan length, TextWriter log)
{
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan SendEvery = TimeSpan.FromMilliseconds(100);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Runs the bots for the run's length and returns each bot's record, in the bots' order.</summary>
    public async Task<IReadOnlyList<BotRecord>> RunAsync(CancellationToken cancellation)
    {
        var bots = Enumerable.Range(0, count).Select(i => new Bot(i, BotWalk.PatternOf(i, count), address, log)).ToList();
        try
        {
            foreach (var bot in bots)
            {
                bot.Connect();
            }

            var clock = Stopwatch.StartNew();
            var sent = TimeSpan.Zero;
            using var timer = new PeriodicTimer(PollEvery);
            while (clock.Elapsed < length && await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
            {
                foreach (var bot in bots)
                {
                    bot.Poll();
                }

                if (clock.Elapsed - sent >= SendEvery)
                {
                    sent = clock.Elapsed;
                    foreach (var bot in bots)
                    {
                        bot.SendState();
                    }
                }
            }
        }
        finally
        {
            foreach (var bot in bots)
            {
                bot.Dispose();
            }
        }

        return [.. bots.Select(b => b.Record)];
    }

    /// <summary>One bot's record as one JSON line: <c>{"player":…,"welcomedAt":"…","leftAt":"…","handOvers":…}</c>, times in UTC.</summary>
    public static string ToLine(BotRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return JsonSerializer.Serialize(
            new
            {
                player = record.Player,
                welcomedAt = record.WelcomedAt.UtcDateTime,
                leftAt = record.LeftAt.UtcDateTime,
                handOvers = record.HandOvers,
            },
            Json);
    }

    private sealed class Bot : IDisposable
    {
        private readonly int index;
        private readonly WalkPattern pattern;
        private readonly Connection connection;
        private readonly TextWriter log;
        private readonly DateTimeOffset startedAt = DateTimeOffset.UtcNow;
        private readonly Stopwatch sinceWelcome = new();

        private Welcome? welcome;
        private DateTimeOffset welcomedAt;
        private uint turn;
        private int? cellServer;
        private int handOvers;
        private DateTimeOffset? leftAt;

        public Bot(int index, WalkPattern pattern, IPAddress address, TextWriter log)
        {
            this.index = index;
            this.pattern = pattern;
            this.log = log;
            connection = new Connection(address);
            connection.Received += OnReceived;
            connection.Refused += reason => End($"was refused: {reason}");
            connection.Lost += reason => End($"lost its connection: {reason}");
        }

        /// <summary>The bot's record; a bot never welcomed has player 0, and its times are those of its try.</summary>
        public BotRecord Record => welcome is { } w
            ? new BotRecord(w.PlayerId, welcomedAt, leftAt ?? DateTimeOffset.UtcNow, handOvers)
            : new BotRecord(0, startedAt, leftAt ?? DateTimeOffset.UtcNow, 0);

        public void Connect() => connection.Connect();

        public void Poll()
        {
            if (leftAt is null)
            {
                connection.Poll();
            }
        }

        public void SendState()
        {
            if (welcome is { } w && leftAt is null)
            {
                connection.Send(new PlayerState(turn++, BotWalk.At(pattern, index, w.Place, sinceWelcome.Elapsed)));
            }
        }

        /// <summary>Says goodbye to the gateway: the bot leaves.</summary>
        public void Dispose()
        {
            leftAt ??= DateTimeOffset.UtcNow;
            connection.Dispose();
        }

        private void OnReceived(IMessage message)
        {
            switch (message)
            {
                case Welcome w when welcome is null:
                    welcome = w;
                    turn = w.Turn;
                    welcomedAt = DateTimeOffset.UtcNow;
                    sinceWelcome.Start();
                    break;
                case TestInfo info:
                    if (cellServer is { } before && before != info.CellServer)
                    {
                        handOvers++;
                    }

                    cellServer = info.CellServer;
                    break;
            }
        }

        private void End(string why)
        {
            if (leftAt is null)
            {
                leftAt = DateTimeOffset.UtcNow;
                log.WriteLine($"bot {index} {why}");
            }
        }
    }
}

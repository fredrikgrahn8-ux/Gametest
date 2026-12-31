using System.Collections.Concurrent;
using System.Text;
using Gametest.CellServer;
using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Services.Economy;
using Gametest.Services.Saving;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>
/// One cell server that runs, with the real saving and the real ledger behind it, and the world module and the gateway in the
/// test's hand. Another one with the same stores is the next evening, or the server that takes over.
/// </summary>
internal sealed class OneCellServer : IAsyncDisposable
{
    public static readonly State AtLocker = At(OutpostPlace.Locker);
    public static readonly State FarOut = new(-900, 0, 9_000);

    // As in the evening's preset.
    private const int Border = -150_000;

    private const string Json = """{ "name": "one", "handToHand": false, "silo": true, "outpost": true, "distress": true, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly int server;
    private readonly long fence;
    private readonly int border;
    private readonly FakeNats nats = new();
    private readonly SavingModule saving;
    private readonly EconomyModule economy;
    private readonly CancellationTokenSource stopping = new();
    private readonly ConcurrentQueue<(string Subject, byte[] Data)> published = new();
    private readonly ConcurrentQueue<(string Subject, byte[] Data, NatsHeaders Headers)> headed = new();
    private readonly ConcurrentQueue<(string Subject, byte[] Data, string ReplyTo)> held = new();
    private readonly ConcurrentQueue<(string Subject, string ReplyTo)> asked = new();
    private readonly ConcurrentQueue<(byte[] Data, string ReplyTo)> reports = new();
    private readonly Lines log;
    private volatile bool worldIsSilent;
    private volatile Neighbour? toNeighbour;
    private readonly Task<bool> running;
    private readonly CellInbox inbox;

    /// <summary>Starts it.</summary>
    /// <param name="saves">The saved world.</param>
    /// <param name="ledger">The ledger.</param>
    /// <param name="server">Its number.</param>
    /// <param name="owners">Who owns the west of the border, with the town, and the east of it, with the silo; null when it has all.</param>
    /// <param name="keepsWorld">Whether the world has a name.</param>
    /// <param name="fence">Its fencing number.</param>
    /// <param name="cell">Its cell; null for a new one.</param>
    /// <param name="logOut">Whether a body stands on when its window is gone.</param>
    /// <param name="handToHand">Whether its world is one of the bots', where a thing is put on the ground.</param>
    /// <param name="ledgerTrial">Whether trial changes are booked for its players.</param>
    /// <param name="border">The x of the border.</param>
    /// <param name="silentTo">The subjects that nobody answers yet (<see cref="AnswerHeldAsync"/>).</param>
    public OneCellServer(ISaveStore saves, ILedgerStore ledger, int server = 1, (int West, int East)? owners = null, bool keepsWorld = true, long fence = 10, Cell? cell = null, bool logOut = false, bool handToHand = false, bool ledgerTrial = false, int border = Border, params string[] silentTo)
    {
        this.server = server;
        this.fence = fence;
        this.border = border;
        saving = new SavingModule(saves);
        economy = new EconomyModule(ledger);
        Silent = [.. silentTo];
        log = new Lines(() => published.Count);
        nats.Published = (subject, data) =>
        {
            published.Enqueue((subject, data));
            if (subject == toNeighbour?.Subject)
            {
                toNeighbour.Server.Give(subject, data);
            }

            WhenPublished?.Invoke();
            if (subject == Subjects.ToPlayer && Codec.DecodeEnvelope(data).Gone)
            {
                WhenGone?.Invoke();
            }
        };
        nats.Headed = (subject, data, headers) =>
        {
            headed.Enqueue((subject, data, headers));
            WhenHandedOver?.Invoke();
        };
        nats.Asked = Ask;
        var preset = Preset.Parse(handToHand ? Json.Replace("\"handToHand\": false", "\"handToHand\": true", StringComparison.Ordinal) : Json);
        var (west, east) = owners ?? (server, server);
        Map = Partition.SplitAtX(border, west, east).ToMap(1, []);
        Cell = cell ?? new Cell { Outpost = true, Distress = true, Silo = true, TakesOre = true, SideBySide = true, TwoHands = true, LogOut = logOut };
        inbox = CellInbox.OpenAsync(nats, server, stopping.Token).GetAwaiter().GetResult();
        var host = new CellHost(Cell, preset, server, fence, Map, "abc", nats, inbox, log) { Clock = default, KeepsWorld = keepsWorld, LedgerTrial = ledgerTrial };
        running = host.RunAsync(stopping.Token);
    }

    /// <summary>Gets the cell; only for a test that has stopped the server, or that made it.</summary>
    public Cell Cell { get; }

    public PartitionMap Map { get; private set; }

    /// <summary>Gets the subjects whose questions are not answered; they are held, and can be answered later.</summary>
    public ConcurrentBag<string> Silent { get; private set; }

    /// <summary>Gets or sets what is done in the very turn in which the gateway is told that a body is gone, before the next one.</summary>
    public Action? WhenGone { get; set; }

    /// <summary>Gets or sets what is done in the very turn in which it publishes anything, each time; the turn takes as long as this does.</summary>
    public Action? WhenPublished { get; set; }

    /// <summary>Gets or sets what is done in the very turn in which it hands a player over, each time, before the next one.</summary>
    public Action? WhenHandedOver { get; set; }

    /// <summary>Gets what it has said, a line each.</summary>
    public IReadOnlyList<string> Log => [.. log.Said.Select(s => s.Line)];

    /// <summary>Gets every save that was sent, in order.</summary>
    public IReadOnlyList<SaveRequest> Saves => [.. All<SaveRequest>(Subjects.SavingSave)];

    public static State At(OutpostPlace place) => new(Outpost.Of(place).XCm + 100, Outpost.Of(place).ZCm, 0);

    /// <summary>A turn of an evening before this one.</summary>
    /// <param name="turnsAgo">How long ago.</param>
    /// <returns>The turn.</returns>
    public static uint Ago(uint turnsAgo = 5_000) => TurnClock.TurnAt(DateTimeOffset.UtcNow) - turnsAgo;

    /// <summary>What a player has on it when it comes: its suit and its tool, out of its locker.</summary>
    /// <param name="ledger">The ledger.</param>
    /// <param name="player">The player.</param>
    /// <returns>The suit and the tool.</returns>
    public static async Task<(int Suit, int Tool)> FetchAsync(ILedgerStore ledger, int player = 1)
    {
        var stock = Locker.StockOf(player);
        var (suit, tool) = (stock.Single(s => s.Recipe == GearThings.TestSuit).Id, stock.Single(s => s.Recipe == GearThings.TestTool).Id);
        var economy = new EconomyModule(ledger);
        foreach (var booking in OutpostBookings.StockLocker(player).Concat([OutpostBookings.TakeFromLocker(suit, player, 1), OutpostBookings.TakeFromLocker(tool, player, 1)]))
        {
            var reply = Codec.DecodeInternal<BookReply>((await economy.AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(booking), CancellationToken.None))!);
            Assert.Equal(BookOutcome.Booked, (BookOutcome)reply.Outcome);
        }

        return (suit, tool);
    }

    /// <summary>A save as a cell server sent it on an evening before.</summary>
    /// <param name="saves">The saved world.</param>
    /// <param name="by">The cell server.</param>
    /// <param name="player">A player, or null.</param>
    /// <param name="silo">The silo, or null.</param>
    /// <param name="turn">The turn; <see cref="Ago"/> for 0.</param>
    /// <returns>When it is kept.</returns>
    public static async Task SavedAsync(ISaveStore saves, int by, HandOver? player = null, SavedSilo? silo = null, uint turn = 0)
    {
        var request = new SaveRequest(by, 1, turn == 0 ? Ago() : turn, player is null ? [] : [new SavedPlayer(player, 0, 0, 0)], silo);
        Assert.NotNull(await new SavingModule(saves).AnswerSavingAsync(Subjects.SavingSave, Codec.EncodeInternal(request), CancellationToken.None));
    }

    /// <summary>What the world module knows when it has read the players that are kept.</summary>
    /// <param name="saves">The saved world.</param>
    /// <param name="preset">The preset it is played in.</param>
    /// <returns>The world.</returns>
    public static async Task<World> ResumedAsync(ISaveStore saves, Preset preset)
    {
        var world = new World(preset, new Registry(preset.Partition, preset.CellManager));
        var reply = await new SavingModule(saves).AnswerSavingAsync(Subjects.SavingLoadPlayers, Codec.EncodeInternal(new LoadPlayersRequest([])), CancellationToken.None);
        world.Resume(Codec.DecodeInternal<LoadPlayersReply>(reply!).Players);
        return world;
    }

    public IEnumerable<T> All<T>(string subject)
        where T : class, IInternalMessage => published.Where(p => p.Subject == subject).Select(p => Codec.DecodeInternal<T>(p.Data));

    /// <summary>What a player was sent, in order.</summary>
    /// <typeparam name="T">The kind of message.</typeparam>
    /// <param name="player">The player.</param>
    /// <returns>The messages.</returns>
    public IReadOnlyList<T> Told<T>(int player = 1)
        where T : IMessage => [.. ToPlayer(player).Where(e => !e.Gone).Select(e => Codec.Decode(e.Payload)).OfType<T>()];

    /// <summary>Everything about a player that the gateway was sent, in order.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The envelopes.</returns>
    public IReadOnlyList<Envelope> ToPlayer(int player = 1) =>
        [.. published.Where(p => p.Subject == Subjects.ToPlayer).Select(p => Codec.DecodeEnvelope(p.Data)).Where(e => e.PlayerId == player)];

    /// <summary>
    /// What a player was sent in each turn that the server ran, in order; of the last, some may be missing. The turns are told apart
    /// by the list that a neighbour is sent once in each, before the players are sent anything, and not by their numbers: on the clock
    /// two can have the same, and one can be passed over.
    /// </summary>
    /// <param name="neighbour">The neighbour's number.</param>
    /// <param name="player">The player.</param>
    /// <returns>The messages of each turn.</returns>
    public IReadOnlyList<IReadOnlyList<IMessage>> TurnsRun(int neighbour, int player = 1)
    {
        List<List<IMessage>> turns = [];
        foreach (var (subject, data) in published)
        {
            if (subject == Subjects.Cell(neighbour, "shadows"))
            {
                turns.Add([]);
            }
            else if (turns.Count > 0 && subject == Subjects.ToPlayer && Codec.DecodeEnvelope(data) is { Gone: false } to && to.PlayerId == player)
            {
                turns[^1].Add(Codec.Decode(to.Payload));
            }
        }

        return turns;
    }

    /// <summary>The subjects of all it has published, in order; that a body is gone is "gone".</summary>
    /// <returns>The subjects.</returns>
    public IReadOnlyList<string> Order() =>
        [.. published.Select(p => p.Subject == Subjects.ToPlayer && Codec.DecodeEnvelope(p.Data).Gone ? "gone" : p.Subject)];

    /// <summary>Where in all that it has published something comes.</summary>
    /// <param name="so">What it is, by its subject and its bytes.</param>
    /// <param name="skip">How many of them come before it.</param>
    /// <returns>Its place, from 0; <see cref="int.MaxValue"/> when it does not come.</returns>
    public int IndexOf(Func<string, byte[], bool> so, int skip = 0) =>
        published.Select((p, i) => (p.Subject, p.Data, At: i)).Where(p => so(p.Subject, p.Data)).Skip(skip).Select(p => p.At).FirstOrDefault(int.MaxValue);

    /// <summary>The turns a player is shown from some place in all that it has published.</summary>
    /// <param name="at">The place (<see cref="IndexOf"/>).</param>
    /// <param name="player">The player.</param>
    /// <returns>The turns, in order.</returns>
    public IEnumerable<uint> TurnsShownFrom(int at, int player = 1) => published.Skip(at)
        .Where(p => p.Subject == Subjects.ToPlayer).Select(p => Codec.DecodeEnvelope(p.Data)).Where(e => e.PlayerId == player && !e.Gone)
        .Select(e => Codec.Decode(e.Payload)).OfType<Positions>().Select(p => p.Turn);

    /// <summary>How much it had published when it said a line for the first time: from there on <see cref="Order"/> is what came after.</summary>
    /// <param name="line">The line.</param>
    /// <returns>How many.</returns>
    public int PublishedBefore(string line) => log.Said.First(s => s.Line == line).Published;

    /// <summary>A player's rows in the saves that were sent before the gateway was told that a body is gone, in order.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The rows.</returns>
    public IReadOnlyList<HandOver> RowsBeforeGone(int player = 1) =>
        [.. published.Take(Order().ToList().IndexOf("gone")).Where(p => p.Subject == Subjects.SavingSave)
            .SelectMany(p => Codec.DecodeInternal<SaveRequest>(p.Data).Players).Select(p => p.Player).Where(p => p.PlayerId == player)];

    /// <summary>What the world module was told of players that left, in order.</summary>
    /// <returns>Each player, and where it was; null when that was not known.</returns>
    public IReadOnlyList<(int PlayerId, LastSeen? Last)> LeftTheWorld() =>
        [.. published.Where(p => p.Subject == Subjects.WorldLeft).Select(p => Codec.DecodeEnvelope(p.Data)).Select(e => (e.PlayerId, e.Payload.Length == 0 ? null : Codec.DecodeInternal<LastSeen>(e.Payload)))];

    public void Join(State at, int player = 1, JoinReply? reply = null, int window = 1) =>
        Give("joined", player, Codec.EncodeInternal(reply ?? new JoinReply(server, at, 1)), window);

    /// <summary>The gateway says that a player has a new window, and that the body is here.</summary>
    /// <param name="window">The window's number.</param>
    /// <param name="player">The player.</param>
    public void Back(int window, int player = 1) => Give("back", player, [], window);

    /// <summary>The gateway says that a player's body is on another cell server after all.</summary>
    /// <param name="player">The player.</param>
    public void IsElsewhere(int player = 1) => nats.Give(Subjects.Cell(server, "left"), Codec.EncodeEnvelope(new Envelope(player, true, [], Gone: true)));

    public void Leave(int player = 1) => Give("left", player, []);

    public void Send(IMessage message, int player = 1) => Give("state", player, Codec.Encode(message));

    /// <summary>The other cell server hands a player over.</summary>
    /// <param name="handOver">The player.</param>
    public void HandOver(HandOver handOver) => nats.Give(Subjects.Cell(server, "handover"), Codec.EncodeInternal(handOver));

    /// <summary>What another cell server has sent to this one with headers, as its hand-overs are, comes here.</summary>
    /// <param name="other">The other.</param>
    public void HearsWhatWasSentBy(OneCellServer other)
    {
        foreach (var (subject, data, headers) in other.headed.Where(h => h.Subject == Subjects.Cell(server, "handover")))
        {
            nats.Give(subject, data, headers);
        }
    }

    /// <summary>From now on another cell server gets what this one sends it of its players near the border, turn for turn.</summary>
    /// <param name="other">The other.</param>
    public void IsHeardBy(OneCellServer other) => toNeighbour = new(Subjects.Cell(other.server, "shadows"), other);

    /// <summary>The gateway says that a player's cells have come here from a server that fell.</summary>
    /// <param name="player">The player.</param>
    /// <param name="away">Whether nobody sits at its window.</param>
    public void IsGiven(int player = 1, bool away = false) => Give("taken", player, away ? Codec.EncodeInternal(new Taken(true)) : []);

    /// <summary>Someone on another cell server shoots a player who is hurt already, and it goes down.</summary>
    /// <param name="player">The player.</param>
    public void Downs(int player = 1)
    {
        var turn = TurnClock.TurnAt(DateTimeOffset.UtcNow);
        nats.Give(Subjects.Cell(server, "shadows"), Codec.EncodeInternal(new ShadowCopies(server + 1, [new Other(77, FarOut, ShotTurn: turn, ShotTarget: player, ShotDamage: 30)])));
    }

    /// <summary>The other cell server says that it runs, with nobody near the border; one that says nothing gets no player.</summary>
    public void TheOtherSpeaks() => nats.Give(Subjects.Cell(server, "shadows"), Codec.EncodeInternal(new ShadowCopies(server + 1, [])));

    /// <summary>The world module does not answer the reports for now, so that no hand-over is sent.</summary>
    public void WorldFallsSilent() => worldIsSilent = true;

    /// <summary>The world module accepts all that was reported, and answers again.</summary>
    public void WorldAnswers()
    {
        worldIsSilent = false;
        while (reports.TryDequeue(out var report))
        {
            Accept(report.Data, report.ReplyTo);
        }
    }

    /// <summary>The world module gives another server's cells to this one, or a server that came back its own.</summary>
    /// <param name="from">The server that had them.</param>
    public void TakesOverFrom(int from) => GetsAll([new Move(from, server)]);

    /// <summary>The world module gives the cells east of the border to a third server, since the one that had them fell.</summary>
    /// <param name="from">The server that fell.</param>
    /// <param name="to">The third.</param>
    public void TheEastGoes(int from, int to) => Changes(Partition.SplitAtX(border, server, to), [new Move(from, to)]);

    /// <summary>The world module moves the other server's cells to this one while both live.</summary>
    public void IsGivenTheRest() => GetsAll([]);

    /// <summary>Answers what was asked and not answered, as it is now, and all that is asked after it.</summary>
    /// <param name="subject">The subject.</param>
    /// <returns>When it is answered.</returns>
    public async Task AnswerHeldAsync(string subject)
    {
        Silent = [.. Silent.Where(s => s != subject)];
        while (held.TryDequeue(out var ask))
        {
            await AnswerAsync(ask.Subject, ask.Data, ask.ReplyTo);
        }
    }

    /// <summary>Where the first question on a subject was to be answered.</summary>
    /// <param name="subject">The subject.</param>
    /// <returns>Where.</returns>
    public string FirstReplyTo(string subject) => asked.First(a => a.Subject == subject).ReplyTo;

    /// <summary>
    /// The ledger's answer to what each holds, as it is now, to the last time it was asked, so that a server that asks every two
    /// seconds has not to be waited for. A server that asked before a player came takes nothing of the answer for it, so it is given
    /// again, to the newest question of the time, until what is waited for has come.
    /// </summary>
    /// <param name="so">What is waited for.</param>
    /// <returns>When it has come.</returns>
    public async Task TellThingsUntilAsync(Func<bool> so)
    {
        var until = DateTimeOffset.UtcNow + Patience;
        while (!so() && DateTimeOffset.UtcNow < until)
        {
            await AnswerAsync(Subjects.EconomyThings, Codec.EncodeInternal(new ThingsRequest(true)), asked.Last(a => a.Subject == Subjects.EconomyThings).ReplyTo);
            await Task.Delay(50);
        }

        await UntilAsync(so);
    }

    /// <summary>Puts an answer in its inbox by hand.</summary>
    /// <param name="replyTo">Where it was asked to come.</param>
    /// <param name="data">The answer.</param>
    public void Give(string replyTo, byte[] data) => nats.Give(replyTo, data);

    public async Task UntilAsync(Func<bool> so)
    {
        var until = DateTimeOffset.UtcNow + Patience;
        while (!so())
        {
            Assert.True(DateTimeOffset.UtcNow < until, $"it never came to that; the log: {string.Join(Environment.NewLine, Log)}");
            await Task.Delay(10);
        }
    }

    /// <summary>Waits until a turn in which every player is saved is well past.</summary>
    /// <returns>When it is.</returns>
    public Task PastASaveTurnAsync()
    {
        var turn = TurnClock.TurnAt(DateTimeOffset.UtcNow);
        while (!Cell.SavesAt(++turn))
        {
        }

        return UntilAsync(() => TurnClock.TurnAt(DateTimeOffset.UtcNow) > turn + 2);
    }

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        Assert.True(await running, string.Join(Environment.NewLine, Log));
        await inbox.DisposeAsync();
        stopping.Dispose();
    }

    private void GetsAll(Move[] moves) => Changes(Partition.SplitAtX(border, server, server), moves);

    private void Changes(Partition partition, Move[] moves)
    {
        Map = partition.ToMap(Map.Version + 1, []);
        nats.Give(Subjects.PartitionChanged, Codec.EncodeInternal(new PartitionChanged(Map, moves)));
    }

    private void Give(string what, int player, byte[] payload, int window = 0) =>
        nats.Give(Subjects.Cell(server, what), Codec.EncodeEnvelope(new Envelope(player, true, payload, Window: window)));

    private void Ask(string subject, byte[] data, string replyTo)
    {
        asked.Enqueue((subject, replyTo));
        if (subject == Subjects.WorldOwned)
        {
            if (worldIsSilent)
            {
                reports.Enqueue((data, replyTo));
            }
            else
            {
                Accept(data, replyTo);
            }

            return;
        }

        if (Silent.Contains(subject))
        {
            held.Enqueue((subject, data, replyTo));
            return;
        }

        _ = AnswerAsync(subject, data, replyTo);
    }

    private void Accept(byte[] report, string replyTo) =>
        nats.Give(replyTo, Codec.EncodeInternal(new OwnedReply(Verdict.Accepted, fence, Map, Codec.DecodeInternal<OwnedReport>(report).Number)));

    private async Task AnswerAsync(string subject, byte[] data, string replyTo)
    {
        var answer = subject.StartsWith("service.saving.", StringComparison.Ordinal)
            ? await saving.AnswerSavingAsync(subject, data, CancellationToken.None)
            : await economy.AnswerLedgerAsync(subject, data, CancellationToken.None);
        if (answer is not null)
        {
            nats.Give(replyTo, answer);
        }
    }

    private sealed record Neighbour(string Subject, OneCellServer Server);

    private sealed class Lines(Func<int> published) : TextWriter
    {
        public ConcurrentQueue<(string Line, int Published)> Said { get; } = new();

        public override Encoding Encoding => Encoding.UTF8;

        public override void WriteLine(string? value) => Said.Enqueue((value ?? string.Empty, published()));

        public override Task WriteLineAsync(string? value)
        {
            WriteLine(value);
            return Task.CompletedTask;
        }
    }
}

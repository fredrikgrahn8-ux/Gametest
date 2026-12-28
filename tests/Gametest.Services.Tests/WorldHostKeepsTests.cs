using System.Globalization;
using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.ServiceHost;
using Gametest.Services.Saving;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>The world module of a world that is kept reads its players before it answers anyone, and says what it waits for.</summary>
public sealed class WorldHostKeepsTests : IDisposable
{
    private const string Json = """{ "name": "one", "outpost": true, "distress": true, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    private static readonly State Fell = new(50_000, 4_000, 0);

    private readonly FakeNats nats = new();
    private readonly StringWriter log = new();
    private readonly List<string> asked = [];

    public void Dispose() => log.Dispose();

    [Fact]
    public async Task WithoutANameNoPlayerIsAskedFor()
    {
        var reply = await JoinAsync(keepsWorld: false, TimeProvider.System);

        Assert.Equal(new JoinReply(1, new State(0, 0, 0), 1), reply);
        Assert.Empty(asked);
        Assert.DoesNotContain("saved", log.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("saving", log.ToString(), StringComparison.Ordinal);
    }

    // The saving starts beside the world module and may be long about it. Whoever came in meanwhile who lay down would stand in
    // town with its ore, so the world answers no one; and it says so, again and again, for as long as it takes.
    [Fact]
    public async Task TheWorldAnswersNoOneBeforeItKnowsWhoLayDownAndSaysWhatItWaitsFor()
    {
        var saves = new MemorySaveStore();
        await OneCellServer.SavedAsync(saves, 2, new HandOver(1, Fell, 40, Suit: 0, Body: (byte)BodyState.Downed));
        await OneCellServer.SavedAsync(saves, 1, new HandOver(2, Fell, 40));
        var saving = new SavingModule(saves);
        var silent = 25;
        nats.Answer = async (subject, data) =>
        {
            asked.Add(subject);
            return silent-- > 0
                ? silent % 2 == 0 ? throw new NatsNoRespondersException() : []
                : (await saving.AnswerSavingAsync(subject, data, CancellationToken.None))!;
        };

        var reply = await JoinAsync(keepsWorld: true, new Hurried(50));

        Assert.Equal((Fell, (byte)BodyState.Downed), (reply.Place, reply.Body));
        Assert.Equal(26, asked.Count);
        Assert.All(asked, s => Assert.Equal(Subjects.SavingLoadPlayers, s));
        var lines = log.ToString().Split(Environment.NewLine).Where(l => l.Contains("saving", StringComparison.Ordinal) || l.Contains("saved", StringComparison.Ordinal)).ToList();
        Assert.Equal("waiting for the saving to give the players that are kept", lines[0]);
        Assert.Equal("the saving gave the 2 players that are kept", lines[^1]);

        // How many it says depends on how loaded this machine is; that ten seconds of its clock go to each does not.
        const string still = "still waiting for the saving to give the players that are kept, after ";
        int[] after = [.. lines[1..^1].Select(l => int.Parse(l[still.Length..].Split(' ')[0], CultureInfo.InvariantCulture))];
        Assert.All(lines[1..^1], l => Assert.StartsWith(still, l, StringComparison.Ordinal));
        Assert.NotEmpty(after);
        Assert.All(after.Index(), a => Assert.True(a.Item >= 10 * (a.Index + 1), $"line {a.Index + 1} says {a.Item} s"));
    }

    // The place is that of the row also for one who stood, where a body outlives its window; else it begins at the preset's.
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task OneWhoStoodStandsThereTheNextEveningOnlyWithTheRuleAndANamedWorld(bool logOut, bool keepsWorld)
    {
        var saves = new MemorySaveStore();
        await OneCellServer.SavedAsync(saves, 1, new HandOver(1, Fell, 40, Suit: 60, Away: true, LeavesAt: 90));
        var saving = new SavingModule(saves);
        nats.Answer = async (subject, data) => (await saving.AnswerSavingAsync(subject, data, CancellationToken.None))!;

        var reply = await JoinAsync(keepsWorld, TimeProvider.System, logOut ? Json.Replace("\"distress\"", "\"logOut\": true, \"distress\"", StringComparison.Ordinal) : Json);

        Assert.Equal(logOut && keepsWorld ? new JoinReply(1, Fell, 1, Suit: 60, Returns: true) : new JoinReply(1, new State(0, 0, 0), 1), reply);
    }

    [Fact]
    public async Task ItStopsWhileItWaits()
    {
        using var stopping = new CancellationTokenSource();
        nats.Answer = (_, _) => throw new NatsNoReplyException();
        var running = Host(keepsWorld: true, TimeProvider.System).RunAsync(stopping.Token);
        await Task.Delay(200);
        Assert.False(running.IsCompleted);

        await stopping.CancelAsync();

        Assert.True(await running.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    // Runs the world module, and asks for player 1 to come in from the beginning.
    private async Task<JoinReply> JoinAsync(bool keepsWorld, TimeProvider time, string json = Json)
    {
        var answer = new TaskCompletionSource<JoinReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        nats.Published = (subject, data) =>
        {
            if (subject == "reply")
            {
                answer.TrySetResult(Codec.DecodeInternal<JoinReply>(data));
            }
        };
        using var stopping = new CancellationTokenSource();
        var running = Host(keepsWorld, time, json).RunAsync(stopping.Token);
        nats.Say("world.>", Subjects.WorldJoin, Codec.EncodeInternal(new JoinRequest(1)), "reply");
        var reply = await answer.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await stopping.CancelAsync();
        Assert.True(await running);
        return reply;
    }

    private WorldHost Host(bool keepsWorld, TimeProvider time, string json = Json)
    {
        var preset = Preset.Parse(json);
        var registry = new Registry(preset.Partition, preset.CellManager);
        return new WorldHost(new World(preset, registry), registry, new MemoryRegistryStore(), json, nats, TextWriter.Synchronized(log), time) { KeepsWorld = keepsWorld };
    }

    // A clock that goes so many times faster.
    private sealed class Hurried(int times) : TimeProvider
    {
        private readonly long from = System.GetTimestamp();

        public override long TimestampFrequency => System.TimestampFrequency;

        public override long GetTimestamp() => from + ((System.GetTimestamp() - from) * times);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            base.CreateTimer(callback, state, Shorter(dueTime), Shorter(period));

        private TimeSpan Shorter(TimeSpan span) => span <= TimeSpan.Zero ? span : span / times;
    }
}

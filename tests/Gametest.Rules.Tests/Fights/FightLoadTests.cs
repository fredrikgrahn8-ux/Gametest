using System.Diagnostics;
using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Gametest.Rules.Load;
using Gametest.Rules.Protocol;
using Xunit.Abstractions;

namespace Gametest.Rules.Tests.Fights;

/// <summary>How much fighting a cell server bears: what it allocates and answers everywhere, and its time only where it is asked for.</summary>
public class FightLoadTests(ITestOutputHelper output)
{
    private const ulong Seed = 0x9E3779B97F4A7C15;
    private const int WarmUpTurns = 100;
    private const int MeasuredTurns = 600;

    // Figures of the test's own, all unlike those of cluster/fight.json: a turned one breaks no test.
    private static readonly FightFigures Ours = new()
    {
        PauseTurns = 10,
        BetweenRepliesTurns = 8,
        PressKeptTurns = 0,
        SuitTenths = 1000,
        BodyTenths = 300,
        HarmVariesPerMille = 200,
        HeatCools = 30,
        HeatCostsFrom = 4000,
        HeatCostsPerMille = 400,
        HeatOverFrom = 6000,
        OverHarmPerMille = 1250,
        LockGrows = 800,
        LockGrowsSlow = 200,
        ShowsTurns = 40,
        LockLostPerTenth = 5,
        StoppedHeatPerMille = 300,
        StoppedRecoveryPerMille = 600,
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = new(FightKind.Action, 0, 210, 900, 0, false),
            [FightAbility.CoveringFire] = new(FightKind.Heavy, 6, 1000, 2500, 55, false),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -2000, 90, true),
        },
    };

    [Theory]
    [InlineData(40, FightSpread.OneHeap)]
    [InlineData(40, FightSpread.GroupsOfFour)]
    [InlineData(300, FightSpread.OneHeap)]
    [InlineData(300, FightSpread.GroupsOfFour)]
    internal void EveryPressIsAnsweredOnceAndNothingIsAllocated(int count, FightSpread spread)
    {
        const uint warmUp = 300;
        var crowd = new FightCrowd(count, spread, Ours);
        var fight = new FightTurn(Ours, Seed);
        var events = new List<FightEvent>(10_000);
        long bytes = 0;
        var pressed = 0;
        var told = new List<FightEvent>();
        for (uint turn = 1; turn <= 2 * warmUp; turn++)
        {
            crowd.Step(turn);
            events.Clear();
            if (turn % 10 == 0)
            {
                // What .NET keeps only until the next collection, such as the names of an enum, is then built anew and counted.
                GC.Collect();
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            fight.Run(turn, crowd.People, crowd.Presses, crowd, events);
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (turn > warmUp)
            {
                bytes += after - before;
                pressed += crowd.Presses.Length;
                told.AddRange(events);
            }
        }

        // What was refused is in the count of the bytes, and so are the falls.
        Assert.Equal(0, bytes);
        var began = told.Count(e => e.Kind == FightEventKind.Began);
        var refused = told.Count(e => e.Kind == FightEventKind.Refused);
        var went = told.Count(e => e.Kind == FightEventKind.Went && e.Ability != FightAbility.CoveringFire);
        Assert.Equal(pressed, began + refused + went);
        Assert.True(began > 0 && refused > 0, $"{began} began and {refused} were refused");
        Assert.Contains(told, e => e is { Kind: FightEventKind.Went, Ability: FightAbility.CoveringFire, HarmTenths: > 0 });
        Assert.Contains(told, e => e is { Kind: FightEventKind.Went, Ability: FightAbility.ControlledBurst, HarmTenths: > 0 });
        Assert.Contains(told, e => e.Kind == FightEventKind.Fell);
    }

    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TheServersCrowdWalksAndIsSent(FightSpread spread)
    {
        var crowd = new FightCrowd(40, spread, Ours);
        var server = new FightServer(crowd);
        var seen = new HashSet<Movement>();
        for (uint turn = 1; turn <= 30; turn++)
        {
            crowd.Step(turn);
            Assert.All(crowd.People.Keys, id => Assert.Equal(UpdateResult.Updated, server.Step(turn, id)));
            seen.UnionWith(crowd.People.Keys.Select(server.MovementOf));
            Assert.True(server.Turn(turn) > 0, $"nothing was sent in turn {turn}");
        }

        // Nobody runs: one who does gives off more, and the server would have more to do than with this crowd.
        Assert.Equal([Movement.Still, Movement.Walking], seen.Order());
    }

    [FightLoadFact]
    public void HowMuchFightingTheServerBears()
    {
        var figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
        foreach (var count in new[] { 40, 100, 300 })
        {
            foreach (var spread in Enum.GetValues<FightSpread>())
            {
                var today = Measured(new FightCrowd(count, spread, figures), withServer: true);
                var beside = Measured(new FightCrowd(count, spread, figures), withServer: true, figures);
                var lookedUp = Measured(new FightCrowd(count, spread, figures), withServer: true, figures, looksUp: true);
                var alone = Measured(new FightCrowd(count, spread, figures), withServer: false, figures);
                output.WriteLine($"{count} people in {(spread == FightSpread.OneHeap ? "one heap" : "groups of four")}, {MeasuredTurns} turns. A turn has {TurnClock.TurnMilliseconds} ms.");
                output.WriteLine($"  the server as it is today:              {today.Said}");
                output.WriteLine($"  and the new rules beside it:            {beside.Said}");
                output.WriteLine($"  and everybody looked up at each press:  {lookedUp.Said}      (as each of today's shots does)");
                output.WriteLine($"  the new rules alone:                    {alone.Said}; {alone.Presses} presses and {alone.Shots} shots a turn");
                output.WriteLine(string.Empty);
            }
        }

        output.WriteLine("Not counted: the network, encryption, other programs on the machine, telling people what happened (no message carries it yet), and bots that really fight.");
        output.WriteLine("This is the AI's own run on its own machine. It is a warning if it is bad, and no evidence if it is good.");
    }

    // The turns of one crowd, each timed whole but for the crowd's own feet. The presses come before the tick, as they do in CellHost.
    private static (string Said, string Presses, string Shots) Measured(FightCrowd crowd, bool withServer, FightFigures? rules = null, bool looksUp = false)
    {
        int[] ids = [.. crowd.People.Keys];
        var server = withServer ? new FightServer(crowd) : null;
        var fight = rules is null ? null : new FightTurn(rules, Seed);
        var events = new List<FightEvent>(10_000);
        var load = new LoadFigures(1);
        long bytes = 0;
        var presses = 0;
        var shots = 0;
        var updates = 0;
        GC.Collect();
        for (uint turn = 1; turn <= WarmUpTurns + MeasuredTurns; turn++)
        {
            crowd.Step(turn);
            events.Clear();
            var before = GC.GetAllocatedBytesForCurrentThread();
            var from = Stopwatch.GetTimestamp();
            if (server is not null)
            {
                foreach (var id in ids)
                {
                    updates += server.Step(turn, id) == UpdateResult.Updated ? 1 : 0;
                }
            }

            fight?.Run(turn, crowd.People, crowd.Presses, crowd, events);
            if (looksUp)
            {
                foreach (var press in crowd.Presses)
                {
                    server!.LookUp(press.Who);
                }
            }

            server?.Turn(turn);
            var took = Stopwatch.GetElapsedTime(from);
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (turn > WarmUpTurns)
            {
                load.Turn(took, ids);
                bytes += after - before;
                presses += crowd.Presses.Length;
                foreach (var told in events)
                {
                    shots += told is { Kind: FightEventKind.Went, At: not null } ? 1 : 0;
                }
            }
        }

        Assert.Equal(withServer ? ids.Length * (WarmUpTurns + MeasuredTurns) : 0, updates);
        var window = load.TakeWindow();
        Assert.NotNull(window);
        Assert.Equal(MeasuredTurns, window.Turns);
        var said = string.Create(
            CultureInfo.InvariantCulture,
            $"half within {window.MedianTurnMicros / 1000.0:0.0} ms, 99 of 100 within {window.P99TurnMicros / 1000.0:0.0}, the longest {window.LongestTurnMicros / 1000.0:0.0}; {bytes / 1024 / MeasuredTurns} kB of new memory a turn");
        return (said, ATurn(presses), ATurn(shots));
    }

    private static string ATurn(int count) => (count / (double)MeasuredTurns).ToString("0.0", CultureInfo.InvariantCulture);
}

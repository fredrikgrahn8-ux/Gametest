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
    private static readonly int[] Counts = [40, 100, 300];

    // What a press does on the server that is measured.
    private enum Shooting
    {
        Nothing,
        LookedUp,
        Today,
        InTheCell,
    }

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

    // The same crowd presses the same keys on today's server and in the fight. Today every press has the server build anew what
    // everybody can perceive; the fight puts down once a turn where everybody stands. That whoever fires shows, and that suits and locks
    // are told to all, is in both counts: the fight tells of three shots where today's goes once, for its pause is shorter.
    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TheFightInTheCellCostsNoMoreMemoryThanTodaysShots(FightSpread spread)
    {
        const uint turns = 300;
        var (today, todayByItself) = BytesOf(Shooting.Today);
        var (fight, fightByItself) = BytesOf(Shooting.InTheCell);
        output.WriteLine($"{spread}: today's shots take {today / turns} bytes of new memory a turn, {todayByItself / turns} of them by themselves; the fight in the cell {fight / turns}, and {fightByItself / turns}");
        Assert.True(fight <= today, $"the fight in the cell takes {fight / turns} bytes a turn, and today's shots {today / turns}");
        Assert.True(10 * fightByItself <= todayByItself, $"the fight by itself takes {fightByItself / turns} bytes a turn, and today's shots {todayByItself / turns}");

        (long All, long ByItself) BytesOf(Shooting how)
        {
            var crowd = new FightCrowd(40, spread, Ours);
            var server = new FightServer(crowd, how == Shooting.InTheCell ? Ours : null);
            var (all, byItself) = (0L, 0L);
            for (uint turn = 1; turn <= WarmUpTurns + turns; turn++)
            {
                crowd.Step(turn);
                var before = GC.GetAllocatedBytesForCurrentThread();
                StepAll(crowd, server, turn);
                var from = GC.GetAllocatedBytesForCurrentThread();
                Shoot(how, crowd, server, turn);
                var to = GC.GetAllocatedBytesForCurrentThread();
                server.Turn(turn);
                if (turn > WarmUpTurns)
                {
                    all += GC.GetAllocatedBytesForCurrentThread() - before;
                    byItself += to - from;
                }

                server.StandUpAgain();
            }

            return (all, byItself);
        }
    }

    // What is measured is a fight that goes on, with as many in it at the end as at the start.
    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TheCrowdFightsToTheEnd(FightSpread spread)
    {
        const uint turns = 700;
        var crowd = new FightCrowd(40, spread, Ours);
        var server = new FightServer(crowd, Ours);
        var (falls, first, last) = (0, 0, 0);
        for (uint turn = 1; turn <= turns; turn++)
        {
            crowd.Step(turn);
            Assert.Equal((turn, 0), (turn, server.Lying));
            Assert.Equal(crowd.People.Count, StepAll(crowd, server, turn));
            foreach (var told in server.Fight(turn))
            {
                falls += told.Kind == FightEventKind.Fell ? 1 : 0;
                var hits = told is { Kind: FightEventKind.Went, HarmTenths: > 0 } ? 1 : 0;
                first += turn <= 100 ? hits : 0;
                last += turn > turns - 100 ? hits : 0;
            }

            server.Turn(turn);
            server.StandUpAgain();
        }

        output.WriteLine($"{spread}: {falls} falls, {first} hits in the first hundred turns and {last} in the last");
        Assert.True(falls > 0, "nobody fell");
        Assert.True(first > 0 && 2 * last >= first, $"{first} hits in the first hundred turns and {last} in the last");
    }

    [FightLoadFact]
    public void HowMuchFightingTheServerBears()
    {
        var figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
        var asked = Environment.GetEnvironmentVariable(FightLoadFactAttribute.Variable);
        var crowds = Counts.SelectMany(count => Enum.GetValues<FightSpread>().Select(spread => (Count: count, Spread: spread)))
            .Where(c => asked == "1" || asked == $"{c.Count}" || asked == $"{c.Count} {c.Spread}").ToList();
        Assert.True(crowds.Count > 0, $"{FightLoadFactAttribute.Variable} is \"{asked}\", and no crowd is called so");
        foreach (var (count, spread) in crowds)
        {
            var today = Measured(new FightCrowd(count, spread, figures), withServer: true);
            var beside = Measured(new FightCrowd(count, spread, figures), withServer: true, figures);
            var lookedUp = Measured(new FightCrowd(count, spread, figures), withServer: true, figures, Shooting.LookedUp);
            var fired = Measured(new FightCrowd(count, spread, figures), withServer: true, how: Shooting.Today);
            var inTheCell = Measured(new FightCrowd(count, spread, figures), withServer: true, figures, Shooting.InTheCell);
            var alone = Measured(new FightCrowd(count, spread, figures), withServer: false, figures);
            output.WriteLine($"{count} people in {(spread == FightSpread.OneHeap ? "one heap" : "groups of four")}, {MeasuredTurns} turns. A turn has {TurnClock.TurnMilliseconds} ms.");
            output.WriteLine($"  the server as it is today:              {today.Said}");
            output.WriteLine($"  and the new rules beside it:            {beside.Said}");
            output.WriteLine($"  and everybody looked up at each press:  {lookedUp.Said}      (as each of today's shots does)");
            output.WriteLine($"  today's shots, fired at each press:     {fired.Said}; {fired.Shots} shots a turn");
            output.WriteLine($"  the fight in the cell:                  {inTheCell.Said}; {inTheCell.Shots} shots a turn");
            output.WriteLine($"    by itself:                            {inTheCell.ByItself}");
            output.WriteLine($"    today's look-ups by themselves:       {lookedUp.ByItself}");
            output.WriteLine($"    today's shots by themselves:          {fired.ByItself}");
            output.WriteLine($"  the new rules alone:                    {alone.Said}; {alone.Presses} presses and {alone.Shots} shots a turn");
            output.WriteLine(string.Empty);
        }

        output.WriteLine("Not counted: the network, encryption, other programs on the machine, telling people what happened (no message carries it yet) but for the answers in the cell's own fight, and bots that really fight.");
        output.WriteLine("In the cell every shot hits, today's too, for the crowd's walls are not there: more work than a fight with cover. Whoever falls is up again in the next turn. The first three lines have nobody fire on the server, so that nobody shows by it and nothing is told of it.");
        output.WriteLine("This is the AI's own run on its own machine. It is a warning if it is bad, and no evidence if it is good.");
    }

    // The turns of one crowd, each timed whole but for the crowd's own feet. The presses come before the tick, as they do in CellHost.
    private static (string Said, string ByItself, string Presses, string Shots) Measured(FightCrowd crowd, bool withServer, FightFigures? rules = null, Shooting how = Shooting.Nothing)
    {
        int[] ids = [.. crowd.People.Keys];
        var server = withServer ? new FightServer(crowd, how == Shooting.InTheCell ? rules : null) : null;
        var fight = rules is null || how == Shooting.InTheCell ? null : new FightTurn(rules, Seed);
        var events = new List<FightEvent>(10_000);
        var load = new LoadFigures(1);
        var byItself = new LoadFigures(1);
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
            updates += server is null ? 0 : StepAll(crowd, server, turn);
            fight?.Run(turn, crowd.People, crowd.Presses, crowd, events);
            var ownFrom = Stopwatch.GetTimestamp();
            var fired = server is null ? 0 : Shoot(how, crowd, server, turn);
            var ownTook = how == Shooting.InTheCell ? server!.FightTook : Stopwatch.GetElapsedTime(ownFrom);
            server?.Turn(turn);
            var took = Stopwatch.GetElapsedTime(from);
            var after = GC.GetAllocatedBytesForCurrentThread();
            server?.StandUpAgain();
            if (turn > WarmUpTurns)
            {
                load.Turn(took, ids);
                byItself.Turn(ownTook, ids);
                bytes += after - before;
                presses += crowd.Presses.Length;
                shots += fired + events.Count(e => e is { Kind: FightEventKind.Went, At: not null });
            }
        }

        Assert.Equal(withServer ? ids.Length * (WarmUpTurns + MeasuredTurns) : 0, updates);
        var window = load.TakeWindow();
        Assert.NotNull(window);
        Assert.Equal(MeasuredTurns, window.Turns);
        var said = string.Create(
            CultureInfo.InvariantCulture,
            $"half within {window.MedianTurnMicros / 1000.0:0.0} ms, 99 of 100 within {window.P99TurnMicros / 1000.0:0.0}, the longest {window.LongestTurnMicros / 1000.0:0.0}; {bytes / 1024 / MeasuredTurns} kB of new memory a turn");
        var own = byItself.TakeWindow()!;
        var ownSaid = string.Create(CultureInfo.InvariantCulture, $"half within {own.MedianTurnMicros / 1000.0:0.00} ms, 99 of 100 within {own.P99TurnMicros / 1000.0:0.00}");
        return (said, ownSaid, ATurn(presses), ATurn(shots));
    }

    // Everybody's state of a turn; how many of them were taken.
    private static int StepAll(FightCrowd crowd, FightServer server, uint turn)
    {
        var updated = 0;
        foreach (var id in crowd.People.Keys)
        {
            updated += server.Step(turn, id) == UpdateResult.Updated ? 1 : 0;
        }

        return updated;
    }

    // All that the crowd presses in a turn; how many shots went.
    private static int Shoot(Shooting how, FightCrowd crowd, FightServer server, uint turn)
    {
        var went = 0;
        switch (how)
        {
            case Shooting.LookedUp:
                foreach (var press in crowd.Presses)
                {
                    server.LookUp(press.Who);
                }

                break;
            case Shooting.Today:
                foreach (var press in crowd.Presses)
                {
                    went += server.Fire(press.Who) ? 1 : 0;
                }

                break;
            case Shooting.InTheCell:
                foreach (var told in server.Fight(turn))
                {
                    went += told.Kind == FightEventKind.Went ? 1 : 0;
                }

                break;
        }

        return went;
    }

    private static string ATurn(int count) => (count / (double)MeasuredTurns).ToString("0.0", CultureInfo.InvariantCulture);
}

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Load;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Xunit.Abstractions;
using Wire = Gametest.Rules.Protocol.Protocol;

namespace Gametest.Rules.Tests.Fights;

/// <summary>How much fighting a cell server bears: what it allocates and answers everywhere, and its time only where it is asked for.</summary>
public partial class FightLoadTests(ITestOutputHelper output)
{
    private const ulong Seed = 0x9E3779B97F4A7C15;
    private const int WarmUpTurns = 100;
    private const int MeasuredTurns = 600;
    private const int TurnsToCompare = 3000;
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
        SuitTenths = 2800,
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
        LockKeptTurns = 30,
        ThinLets = 700,
        SolidLets = 250,
        Reach = new(130, 60),
        Abilities = new Dictionary<FightAbility, FightAbilityFigures>
        {
            [FightAbility.ControlledBurst] = new(FightKind.Action, 0, 210, 900, 0, false),
            [FightAbility.CoveringFire] = new(FightKind.Heavy, 6, 1000, 2500, 55, false, OnlyWalksTurns: 14, OnlyWalksRestTurns: 9),
            [FightAbility.CoolingPulse] = new(FightKind.Reply, 0, 0, -2000, 90, true),
        },
    };

    [Theory]
    [InlineData(40, FightSpread.OneHeap)]
    [InlineData(40, FightSpread.GroupsOfFour)]
    [InlineData(300, FightSpread.OneHeap)]
    [InlineData(300, FightSpread.GroupsOfFour)]
    [InlineData(40, FightSpread.AtTheCar)]
    [InlineData(100, FightSpread.AtTheCar)]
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

    // What stands between is asked most where people stand close together among things. A crowd whose lines miss the things would
    // measure nothing, and one that is put back at every step, or that stands inside a hull, would measure something else.
    [Theory]
    [InlineData(40)]
    [InlineData(100)]
    internal void TheCrowdStandsAmongTheThings(int count)
    {
        const uint turns = 20;
        var place = TheCar.Place;
        Obstacle[] things = [.. place.Things.Select(t => t.Solid.On)];
        var round = new Obstacle(things.Min(t => t.MinXCm), things.Min(t => t.MinZCm), things.Max(t => t.MaxXCm), things.Max(t => t.MaxZCm));
        var solids = SolidWorld.Of(silo: false, outpost: false, car: true);
        var crowd = new FightCrowd(count, FightSpread.AtTheCar, Ours);
        var server = new FightServer(crowd, Ours, FightServer.TheCarsWorld);
        var begins = crowd.People.Keys.ToDictionary(id => id, crowd.At);
        var walked = begins.ToDictionary(b => b.Key, _ => 0);
        Assert.True(server.HasTheCar);
        for (uint turn = 1; turn <= turns; turn++)
        {
            crowd.Step(turn);
            Assert.Equal(count, StepAll(crowd, server, turn));
            State[] at = [.. crowd.People.Keys.Select(crowd.At)];
            Assert.All(at, a => Assert.DoesNotContain(things, t => t.Contains(a.XCm, a.ZCm)));
            Assert.All(at, a => Assert.InRange(Math.Sqrt(Square(a.XCm - place.XCm) + Square(a.ZCm - place.ZCm)), 0, 3000));
            var beside = at.Count(a => things.Any(t => Square(a.XCm - Math.Clamp(a.XCm, t.MinXCm, t.MaxXCm)) + Square(a.ZCm - Math.Clamp(a.ZCm, t.MinZCm, t.MaxZCm)) <= Square(150)));
            Assert.True(2 * beside >= count, $"{beside} of {count} are beside something in turn {turn}");
            var through = at.SelectMany((a, i) => at.Skip(i + 1).Select(b => round.Crossed(a.XCm, a.ZCm, b.XCm, b.ZCm))).Count(crossed => crossed is not null);
            Assert.True(4 * through >= count * (count - 1), $"{through} of {count * (count - 1) / 2} pairs have a line through the box round the things in turn {turn}");
            var hidden = at.SelectMany((a, i) => at.Skip(i + 1).Select(b => solids.Between(Ground.SmallWorld, a.XCm, a.ZCm, b.XCm, b.ZCm))).Count(isHidden => isHidden);
            Assert.True(hidden > 0, $"nobody is hidden from anybody in turn {turn}");
            if (turn == turns)
            {
                output.WriteLine($"{count} at the car: {beside} beside something; of {count * (count - 1) / 2} pairs {through} have a line through the box round the things, and {hidden} are hidden from each other");
            }

            foreach (var id in crowd.People.Keys)
            {
                walked[id] = Math.Max(walked[id], Cell.DistanceCm(begins[id], crowd.At(id)));
            }

            server.Fight(turn);
            Assert.True(server.Turn(turn) > 0, $"nothing was sent in turn {turn}");
            server.KeepStanding();
        }

        Assert.All(walked, w => Assert.True(w.Value >= 100, $"{w.Key} came {w.Value} cm from where he began"));

        static double Square(double way) => way * way;
    }

    // Without it the measurement says nothing of what a heavy shot costs, nor of those it slows: refused aims and refused steps are cheap.
    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TheHeavyShotsGoInTheCellAndWhoeverTheySlowWalks(FightSpread spread)
    {
        const uint turns = 300;
        var crowd = new FightCrowd(40, spread, Ours);
        var server = new FightServer(crowd, Ours);
        var told = new List<FightEvent>();
        var pressed = 0;
        var ways = new HashSet<(bool OnlyWalks, double Cm)>();
        for (uint turn = 1; turn <= turns; turn++)
        {
            var before = crowd.People.Keys.ToDictionary(id => id, crowd.At);
            crowd.Step(turn);
            foreach (var id in crowd.People.Keys)
            {
                ways.Add((server.OnlyWalks(id, turn), Math.Abs(crowd.At(id).XCm - before[id].XCm)));
                Assert.Equal((turn, id, UpdateResult.Updated), (turn, id, server.Step(turn, id)));
            }

            foreach (var press in crowd.Presses)
            {
                pressed += press.Ability == FightAbility.CoveringFire ? 1 : 0;
            }

            told.AddRange(server.Fight(turn).Where(e => e.Ability == FightAbility.CoveringFire));
            server.Turn(turn);
            server.KeepStanding();
        }

        // Every aim goes, but for those that are not done yet.
        var (began, broke, stopped, went) = (Of(FightEventKind.Began), Of(FightEventKind.Broke), Of(FightEventKind.Stopped), Of(FightEventKind.Went));
        output.WriteLine($"{spread}: {pressed} pressed, {began} began, {broke} broke, {stopped} stopped, {went} went, {server.Aiming} not done yet; {server.MadeWhole} times somebody was made whole");
        Assert.True(10 * began >= 9 * pressed, $"{began} aims began of {pressed} presses");
        Assert.Equal((0, 0), (broke, stopped));
        Assert.Equal((began, 0), (went + server.Aiming, server.Falls));
        Assert.All(told.Where(e => e.Kind == FightEventKind.Went), e => Assert.True(e.HarmTenths > 0));

        // Nobody goes faster than he may, and both the slowed and the others do go. A turn has one or two of the client's, and where one
        // turns round the way is shorter.
        Assert.Equal(Longest(FootSpeeds.StrollCmPerSecond), ways.Where(w => w.OnlyWalks).Max(w => w.Cm));
        Assert.Equal(Longest(FootSpeeds.WalkCmPerSecond), ways.Where(w => !w.OnlyWalks).Max(w => w.Cm));

        int Of(FightEventKind kind) => told.Count(e => e.Kind == kind);

        static double Longest(int cmPerSecond) => Math.Ceiling(cmPerSecond * 2.0 / Wire.ClientTurnsPerSecond);
    }

    // The same crowd on today's server, where a press is a shot when today's pause is over, and in the fight. Today every shot has the
    // server build anew what everybody can perceive, three times; the fight puts down once a turn where everybody stands. That whoever
    // fires shows, and that suits and locks are told to all, is in both counts: the fight tells of two shots where today's goes once,
    // for its pause is shorter. Nobody falls in either.
    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TheFightInTheCellCostsNoMoreMemoryThanTodaysShots(FightSpread spread)
    {
        const uint turns = 300;
        var (today, todayByItself) = BytesOf(Shooting.Today);
        var (fight, fightByItself) = BytesOf(Shooting.InTheCell);
        output.WriteLine($"{spread}, {(typeof(Cell).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration)}: today's shots take {today / turns} bytes of new memory a turn, {todayByItself / turns} of them by themselves; the fight in the cell {fight / turns}, and {fightByItself / turns}");
        Assert.True(fight <= today, $"the fight in the cell takes {fight / turns} bytes a turn, and today's shots {today / turns}");
        Assert.True(10 * fightByItself <= todayByItself, $"the fight by itself takes {fightByItself / turns} bytes a turn, and today's shots {todayByItself / turns}");

        (long All, long ByItself) BytesOf(Shooting how)
        {
            var crowd = new FightCrowd(40, spread, Ours);
            var server = new FightServer(crowd, how == Shooting.InTheCell ? Ours : null);
            var (all, byItself, pressed, went) = (0L, 0L, 0, 0);
            for (uint turn = 1; turn <= WarmUpTurns + turns; turn++)
            {
                crowd.Step(turn);
                var before = GC.GetAllocatedBytesForCurrentThread();
                StepAll(crowd, server, turn);
                var from = GC.GetAllocatedBytesForCurrentThread();
                var (presses, shots) = Shoot(how, crowd, server, turn);
                var to = GC.GetAllocatedBytesForCurrentThread();
                pressed += presses;
                went += shots;
                server.Turn(turn);
                if (turn > WarmUpTurns)
                {
                    all += GC.GetAllocatedBytesForCurrentThread() - before;
                    byItself += to - from;
                }

                server.KeepStanding();
            }

            // Nobody fell, and today's server was asked for nothing but shots that went.
            Assert.Equal(0, server.Falls);
            Assert.True(how != Shooting.Today || (went > 0 && pressed == went), $"{went} shots went of {pressed} presses");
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
        var crowds = Counts.SelectMany(count => new[] { FightSpread.OneHeap, FightSpread.GroupsOfFour }.Select(spread => (Count: count, Spread: spread)))
            .Where(c => asked == "1" || asked == $"{c.Count}" || asked == $"{c.Count} {c.Spread}").ToList();
        Assert.True(crowds.Count > 0, $"{FightLoadFactAttribute.Variable} is \"{asked}\", and no crowd is called so");
        var first = Environment.GetEnvironmentVariable(FightLoadFactAttribute.First) ?? "today";
        Assert.True(first is "today" or "fight", $"{FightLoadFactAttribute.First} is \"{first}\", and is to be today or fight");

        // Thrown away: .NET builds what is run often anew in the first seconds, and the first crowd would pay for it.
        foreach (var how in Enum.GetValues<Shooting>())
        {
            Measured(new FightCrowd(Counts[0], FightSpread.OneHeap, figures), withServer: true, how == Shooting.InTheCell ? figures : null, how);
        }

        foreach (var (count, spread) in crowds)
        {
            // The same server first and last: when the two are not alike, something else was going on meanwhile, and nothing here can be compared.
            var today = Measured(new FightCrowd(count, spread, figures), withServer: true);
            var lookedUp = Measured(new FightCrowd(count, spread, figures), withServer: true, how: Shooting.LookedUp);
            var inTheCell = first == "fight" ? Measured(new FightCrowd(count, spread, figures), withServer: true, figures, Shooting.InTheCell) : default;
            var fired = Measured(new FightCrowd(count, spread, figures), withServer: true, how: Shooting.Today);
            inTheCell = first == "fight" ? inTheCell : Measured(new FightCrowd(count, spread, figures), withServer: true, figures, Shooting.InTheCell);
            var alone = Measured(new FightCrowd(count, spread, figures), withServer: false, figures);
            var again = Measured(new FightCrowd(count, spread, figures), withServer: true);
            output.WriteLine($"{count} people in {(spread == FightSpread.OneHeap ? "one heap" : "groups of four")}, {MeasuredTurns} turns. A turn has {TurnClock.TurnMilliseconds} ms. Of the two that are compared, {(first == "fight" ? "the fight" : "today's shots")} came first.");
            output.WriteLine($"  the server as it is today:              {today.Said}");
            output.WriteLine($"  the same again, last of all:            {again.Said}");
            output.WriteLine($"  and everybody looked up at each press:  {lookedUp.Said}      (as each of today's shots does)");
            output.WriteLine($"  today's shots, when their pause is over: {fired.Said}; {fired.Presses} presses and {fired.Shots} shots a turn");
            output.WriteLine($"  the fight in the cell:                  {inTheCell.Said}; {inTheCell.Presses} presses and {inTheCell.Shots} shots a turn");
            output.WriteLine($"    of its heavy shots:                   {inTheCell.Heavies}");
            output.WriteLine($"    by itself:                            {inTheCell.ByItself}");
            output.WriteLine($"    today's look-ups by themselves:       {lookedUp.ByItself}");
            output.WriteLine($"    today's shots by themselves:          {fired.ByItself}");
            output.WriteLine($"  the new rules alone:                    {alone.Said}; {alone.Presses} presses and {alone.Shots} shots a turn");
            output.WriteLine($"    of their heavy shots:                 {alone.Heavies}");
            output.WriteLine($"  on their feet:                          {fired.Feet} with today's shots; {inTheCell.Feet} in the fight");
            output.WriteLine($"  the largest turn to one person:         {fired.MostToOne} bytes with today's shots; {inTheCell.MostToOne} in the fight");
            output.WriteLine($"  made whole:                             {fired.Whole} a turn with today's shots; {inTheCell.Whole} in the fight");
            output.WriteLine(string.Empty);
        }

        output.WriteLine("Not counted: the network, encryption, other programs on the machine, and bots that really fight. The fight in the cell is with its answers and with who is told of its shots; by itself too, but for two things that are only in the whole turn: to note, inside the tick, who sees those that the shots are about, and what is heard of the shots. So the fight by itself is a little more than its line says.");
        output.WriteLine("In the cell every shot hits, today's too, for the crowd's walls are not there: more work than a fight with cover. Every sixth of the crowd's presses is a heavy shot, and whoever fires it stands from the press to the shot. As many aims were under way when the measuring began as when it ended, or nearly so. Whoever a heavy slows walks as slowly as he must, so the crowd goes a shorter way in the fight than with today's shots, but as many are on their feet. Nobody falls: whoever's suit is spent, and in the fight whoever the next shot could fell, is whole in the next turn, for the turn after somebody gets up costs one more verdict of everybody on everybody, and the two ways of shooting do not fell equally many. The first three lines have nobody fire on the server, so that nobody shows by it and nothing is told of it.");
        output.WriteLine("This is the AI's own run on its own machine. It is a warning if it is bad, and no evidence if it is good.");
    }

    // What a rule of cover will be compared with, before and after: the same crowds, the same turns and the same words each time. The
    // turns in which everybody is judged anew are counted by themselves, for they ask twice as often and would hide in the median.
    [FightLoadFact]
    public void WhatATurnCostsAmongTheThings()
    {
        var figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
        var asked = Environment.GetEnvironmentVariable(FightLoadFactAttribute.Variable);
        int[] counts = [.. Counts.Where(count => count <= 100 && (asked == "1" || asked == $"{count}"))];
        Assert.True(counts.Length > 0, $"{FightLoadFactAttribute.Variable} is \"{asked}\", and is to be 1, 40 or 100");

        // Thrown away, as in the long measurement.
        Compared(Counts[0], FightSpread.AtTheCar, figures);
        Compared(Counts[0], FightSpread.OneHeap, figures);
        output.WriteLine($"The whole turn with the fight in the cell, {TurnsToCompare} turns of each crowd after {WarmUpTurns} to warm up. A turn has {TurnClock.TurnMilliseconds} ms.");
        foreach (var count in counts)
        {
            foreach (var spread in Enum.GetValues<FightSpread>().Reverse())
            {
                Compared(count, spread, figures).ForEach(output.WriteLine);
            }
        }

        output.WriteLine("Asks: how many times a turn it is asked whether one person sees another. One a lock and one a shot come to them.");
        output.WriteLine("This is the AI's own run on its own machine. It is a warning if it is bad, and no evidence if it is good.");
    }

    private static List<string> Compared(int count, FightSpread spread, FightFigures figures)
    {
        var world = spread == FightSpread.AtTheCar ? FightServer.TheCarsWorld : "evening";
        var crowd = new FightCrowd(count, spread, figures);
        var server = new FightServer(crowd, figures, world);
        int[] ids = [.. crowd.People.Keys];
        var ordinary = (Said: "ordinary turns", Load: new LoadFigures(1), Asks: 0L);
        var everyFifth = (Said: "every fifth", Load: new LoadFigures(1), Asks: 0L);
        var heavies = new int[(int)Enum.GetValues<FightEventKind>()[^1] + 1];
        var updates = 0;
        GC.Collect();
        for (uint turn = 1; turn <= WarmUpTurns + TurnsToCompare; turn++)
        {
            crowd.Step(turn);
            var from = Stopwatch.GetTimestamp();
            updates += StepAll(crowd, server, turn);
            var events = server.Fight(turn);
            server.Turn(turn);
            var took = Stopwatch.GetElapsedTime(from);
            if (turn > WarmUpTurns)
            {
                ref var kind = ref FightServer.JudgesAnewIn(turn) ? ref everyFifth : ref ordinary;
                kind.Load.Turn(took, ids);
                kind.Asks += server.SightAsks;
                CountHeavies(events, heavies);
            }

            server.KeepStanding();
        }

        // Nobody was put back, and nobody lay there: every turn is a turn of the whole crowd.
        Assert.Equal(ids.Length * (WarmUpTurns + TurnsToCompare), updates);
        Assert.Equal(0, server.Falls);
        return [Line(ordinary), Line(everyFifth), $"{count,3} {spread,-12} in {world,-9} {"heavy shots",-14}: {OfHeavies(heavies)}"];

        string Line((string Said, LoadFigures Load, long Asks) kind)
        {
            var window = kind.Load.TakeWindow()!;
            return string.Create(CultureInfo.InvariantCulture, $"{count,3} {spread,-12} in {world,-9} {kind.Said,-14}: half within {window.MedianTurnMicros / 1000.0:0.00} ms, 99 of 100 within {window.P99TurnMicros / 1000.0:0.00}, {kind.Asks / window.Turns} asks a turn, {window.Turns} turns");
        }
    }

    // The turns of one crowd, each timed whole but for the crowd's own feet. The presses come before the tick, as they do in CellHost.
    private static (string Said, string ByItself, string Presses, string Shots, string Heavies, string Feet, int MostToOne, string Whole) Measured(FightCrowd crowd, bool withServer, FightFigures? rules = null, Shooting how = Shooting.Nothing)
    {
        int[] ids = [.. crowd.People.Keys];
        var server = withServer ? new FightServer(crowd, how == Shooting.InTheCell ? rules : null) : null;
        var fight = rules is null || how == Shooting.InTheCell ? null : new FightTurn(rules, Seed);
        var events = new List<FightEvent>(10_000);
        var load = new LoadFigures(1);
        var byItself = new LoadFigures(1);
        long bytes = 0;
        var (sent, sentOfShots) = (0L, 0L);
        var presses = 0;
        var shots = 0;
        var updates = 0;
        var collections = 0;
        var heavies = new int[(int)Enum.GetValues<FightEventKind>()[^1] + 1];
        var (moved, slowly, mostToOne, madeWhole) = (0, 0, 0, 0);
        var stood = new State[ids.Length + 1];
        GC.Collect();
        for (uint turn = 1; turn <= WarmUpTurns + MeasuredTurns; turn++)
        {
            foreach (var id in ids)
            {
                stood[id] = crowd.At(id);
            }

            crowd.Step(turn);
            var (goes, goesSlowly) = (ids.Count(id => crowd.At(id) != stood[id]), ids.Count(id => crowd.At(id) != stood[id] && crowd.OnlyWalks(id, turn)));
            events.Clear();
            var collected = GC.CollectionCount(0);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var from = Stopwatch.GetTimestamp();
            updates += server is null ? 0 : StepAll(crowd, server, turn);
            fight?.Run(turn, crowd.People, crowd.Presses, crowd, events);
            var ownFrom = Stopwatch.GetTimestamp();
            var (pressed, fired) = server is null ? (crowd.Presses.Length, 0) : Shoot(how, crowd, server, turn, turn > WarmUpTurns ? heavies : null);
            var ownTook = Stopwatch.GetElapsedTime(ownFrom);
            var turnBytes = server?.Turn(turn) ?? 0;
            var took = Stopwatch.GetElapsedTime(from);
            var after = GC.GetAllocatedBytesForCurrentThread();
            if (turn > WarmUpTurns)
            {
                ownTook = how == Shooting.InTheCell ? server!.FightTook : ownTook; // with who is told of it, which comes after the tick
                sent += turnBytes;
                sentOfShots += server?.ShotBytes ?? 0;
                collections += GC.CollectionCount(0) - collected;
                load.Turn(took, ids);
                byItself.Turn(ownTook, ids);
                bytes += after - before;
                presses += pressed;
                shots += fired + events.Count(e => e is { Kind: FightEventKind.Went, At: not null });
                CountHeavies(events, heavies);
                (moved, slowly, mostToOne) = (moved + goes, slowly + goesSlowly, Math.Max(mostToOne, server?.MostToOne ?? 0));
            }

            madeWhole -= turn > WarmUpTurns ? server?.MadeWhole ?? 0 : 0;
            server?.KeepStanding();
            madeWhole += turn > WarmUpTurns ? server?.MadeWhole ?? 0 : 0;
        }

        Assert.Equal(0, server?.Falls ?? 0);
        Assert.Equal(withServer ? ids.Length * (WarmUpTurns + MeasuredTurns) : 0, updates);
        var window = load.TakeWindow();
        Assert.NotNull(window);
        Assert.Equal(MeasuredTurns, window.Turns);
        var said = string.Create(
            CultureInfo.InvariantCulture,
            $"half within {window.MedianTurnMicros / 1000.0:0.00} ms, 99 of 100 within {window.P99TurnMicros / 1000.0:0.00}, the longest {window.LongestTurnMicros / 1000.0:0.0}; {bytes / 1024 / MeasuredTurns} kB of new memory, {ATurn(collections)} collections and {ATurn(server?.Falls ?? 0)} falls a turn; {ToEach(sent)} bytes a turn to each, {ToEach(sentOfShots)} of them of shots");
        var own = byItself.TakeWindow()!;
        var ownSaid = string.Create(CultureInfo.InvariantCulture, $"half within {own.MedianTurnMicros / 1000.0:0.00} ms, 99 of 100 within {own.P99TurnMicros / 1000.0:0.00}");
        return (said, ownSaid, ATurn(presses), ATurn(shots), OfHeavies(heavies), $"{ATurn(moved)} of {ids.Length} a turn, {ATurn(slowly)} of them slowed", mostToOne, ATurn(madeWhole));

        string ToEach(long all) => (all / (double)MeasuredTurns / ids.Length).ToString("0", CultureInfo.InvariantCulture);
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

    // All that the crowd presses in a turn: how many presses the server got, and how many shots went.
    private static (int Presses, int Shots) Shoot(Shooting how, FightCrowd crowd, FightServer server, uint turn, int[]? heavies = null)
    {
        var (pressed, went) = (crowd.Presses.Length, 0);
        switch (how)
        {
            case Shooting.LookedUp:
                foreach (var press in crowd.Presses)
                {
                    server.LookUp(press.Who);
                }

                break;
            case Shooting.Today:
                pressed = 0;
                foreach (var press in crowd.Presses)
                {
                    if (server.CanFire(press.Who, turn))
                    {
                        pressed++;
                        went += server.Fire(press.Who, turn) ? 1 : 0;
                    }
                }

                break;
            case Shooting.InTheCell:
                var events = server.Fight(turn);
                foreach (var told in events)
                {
                    went += told.Kind == FightEventKind.Went ? 1 : 0;
                }

                CountHeavies(events, heavies);
                break;
        }

        return (pressed, went);
    }

    // What came of the heavy shots of a turn, each kind by its number.
    private static void CountHeavies(IReadOnlyList<FightEvent> events, int[]? heavies)
    {
        for (var i = 0; heavies is not null && i < events.Count; i++)
        {
            heavies[(int)events[i].Kind] += events[i].Ability == FightAbility.CoveringFire ? 1 : 0;
        }
    }

    private static string OfHeavies(int[] heavies) =>
        $"{heavies[(int)FightEventKind.Began]} aims began, {heavies[(int)FightEventKind.Broke]} broke, {heavies[(int)FightEventKind.Stopped]} stopped and {heavies[(int)FightEventKind.Went]} went, {heavies[(int)FightEventKind.Refused]} refused";

    private static string ATurn(int count) => (count / (double)MeasuredTurns).ToString("0.0", CultureInfo.InvariantCulture);
}

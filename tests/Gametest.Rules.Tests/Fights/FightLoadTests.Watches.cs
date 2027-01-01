using System.Diagnostics;
using System.Globalization;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Gametest.Rules.Load;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// What one who keeps watch costs a cell server beside a hundred who fight: twenty of him, against twenty more players who go the same way.
public partial class FightLoadTests
{
    private const int More = 20;

    // Who is there besides the hundred.
    private enum Besides
    {
        Nobody,
        Players,
        Watches,
        TheCellsOwn,
    }

    // Else the two that are compared are not alike, or one of them does nothing.
    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TwentyMoreGoTheSameWayWhetherTheyArePlayersOrKeepWatch(FightSpread spread)
    {
        const uint turns = 80;
        var figures = FightFile.Parse(OurFight.Json);
        var (players, watches) = (With(keepWatch: false), With(keepWatch: true));
        for (uint turn = 1; turn <= turns; turn++)
        {
            foreach (var (crowd, server, walkers) in new[] { players, watches })
            {
                crowd.Step(turn);
                walkers.Step(turn);
                StepAll(crowd, server, turn);
                Assert.Equal((turn, More), (turn, server.StepWalkers(turn)));
                server.Fight(turn);
                server.Turn(turn);
                server.KeepStanding();
                Assert.All(walkers.Ids, id => Assert.InRange(server.MarkedBy(id) ?? 0, 1, crowd.People.Count));
            }

            Assert.Equal(players.Walkers.Ids.Select(players.Walkers.At), watches.Walkers.Ids.Select(watches.Walkers.At));
        }

        // All the others are sent something in every turn. Those who keep watch are told nothing but what goes into their eyes, and think of it as soon as it is
        // old enough.
        Assert.Equal(Enumerable.Range(1, 40 + More), players.Server.SentTo);
        Assert.Equal(Enumerable.Range(1, 40), watches.Server.SentTo);
        Assert.Equal(0, players.Walkers.Thoughts);
        Assert.True(watches.Walkers.Thoughts >= More * (turns - 40), $"they knew of somebody {watches.Walkers.Thoughts} times");

        (FightCrowd Crowd, FightServer Server, RoundWalkers Walkers) With(bool keepWatch)
        {
            var crowd = new FightCrowd(40, spread, figures);
            var walkers = new RoundWalkers(More, crowd, figures.Opponent!, keepWatch);
            return (crowd, new FightServer(crowd, figures, walkers: walkers), walkers);
        }
    }

    // The one that a cell bears and steers itself is in the crowd too, sees it and acts on it: that is what is timed.
    [Theory]
    [InlineData(FightSpread.OneHeap)]
    [InlineData(FightSpread.GroupsOfFour)]
    internal void TheCellsOwnWatchSeesTheCrowdAndMarks(FightSpread spread)
    {
        var figures = FightFile.Parse(OurFight.Json);
        var crowd = new FightCrowd(40, spread, figures);
        var server = new FightServer(crowd, figures, watched: RoundWalkers.About(crowd));
        var did = new List<WatchDid>();
        for (uint turn = 1; turn <= 80; turn++)
        {
            crowd.Step(turn);
            Assert.Equal(40, StepAll(crowd, server, turn));
            did.AddRange(server.SteerTheWatch(turn).Select(s => s.Did));
            server.Fight(turn);
            server.Turn(turn);
            server.KeepStanding();
        }

        Assert.Equal(WatchDid.Born, did[0]);
        Assert.Contains(WatchDid.Raises, did);
        Assert.True(server.WatchSees!.Others.Length > 10, $"he is told of {server.WatchSees.Others.Length}");
        Assert.Equal(Enumerable.Range(1, 40), server.SentTo);
    }

    [FightLoadFact]
    public void WhatTwentyWatchesCost()
    {
        var figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));
        var first = Environment.GetEnvironmentVariable(FightLoadFactAttribute.First) ?? "players";
        Assert.True(first is "players" or "watches", $"{FightLoadFactAttribute.First} is \"{first}\", and is to be players or watches");

        // Thrown away, as in HowMuchFightingTheServerBears.
        foreach (var besides in Enum.GetValues<Besides>())
        {
            MeasuredWith(besides, FightSpread.OneHeap, figures, 40);
        }

        foreach (var spread in Enum.GetValues<FightSpread>())
        {
            var nobody = MeasuredWith(Besides.Nobody, spread, figures, 100);
            var watches = first == "watches" ? MeasuredWith(Besides.Watches, spread, figures, 100) : default;
            var players = MeasuredWith(Besides.Players, spread, figures, 100);
            watches = first == "watches" ? watches : MeasuredWith(Besides.Watches, spread, figures, 100);
            var one = MeasuredWith(Besides.TheCellsOwn, spread, figures, 100);
            var again = MeasuredWith(Besides.Nobody, spread, figures, 100);
            output.WriteLine($"{(spread == FightSpread.OneHeap ? "One heap" : "Groups of four")}: 100 people who fight, {MeasuredTurns} turns, the {first} first of the two that are compared. Half the turns are within, and 99 of 100:");
            Say("nobody besides", nobody);
            Say("the same again, last of all", again);
            Say($"{More} players more", players);
            Say($"{More} who keep watch more", watches);
            Say("the one that the cell steers", one);
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  one who keeps watch, by himself: {one.OwnMicros} us half the turns and {one.OwnP99Micros} us 99 of 100 (as the cell steers him); {watches.OwnMicros / (double)More:0.0} us and {watches.OwnP99Micros / (double)More:0.0} us each of the {More}; with what the whole turn has more for him, {(watches.Micros - ((nobody.Micros + again.Micros) / 2.0)) / More:0.0} us each"));
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"COST {spread} {first} {nobody.Micros} {again.Micros} {players.Micros} {watches.Micros} {one.OwnMicros} {watches.OwnMicros / (double)More:0.0}"));
        }

        output.WriteLine("This is the AI's own run on its own machine. It is a warning if it is bad, and no evidence if it is good.");

        void Say(string who, (long Micros, long P99Micros, long OwnMicros, long OwnP99Micros) m) =>
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {who + ":",-32} {m.Micros / 1000.0:0.00} ms, {m.P99Micros / 1000.0:0.00} ms"));
    }

    private static (long Micros, long P99Micros, long OwnMicros, long OwnP99Micros) MeasuredWith(Besides besides, FightSpread spread, FightFigures figures, int count)
    {
        var crowd = new FightCrowd(count, spread, figures);
        var walkers = besides is Besides.Players or Besides.Watches ? new RoundWalkers(More, crowd, figures.Opponent!, besides == Besides.Watches) : null;
        var server = new FightServer(crowd, figures, walkers: walkers, watched: besides == Besides.TheCellsOwn ? RoundWalkers.About(crowd) : null);
        var (whole, own) = (new LoadFigures(1), new LoadFigures(1));
        int[] ids = [.. crowd.People.Keys];
        GC.Collect();
        for (uint turn = 1; turn <= WarmUpTurns + MeasuredTurns; turn++)
        {
            crowd.Step(turn);
            walkers?.Step(turn);
            var from = Stopwatch.GetTimestamp();
            StepAll(crowd, server, turn);
            Assert.Equal(walkers is null ? 0 : More, walkers is null ? 0 : server.StepWalkers(turn));
            if (besides == Besides.TheCellsOwn)
            {
                server.SteerTheWatch(turn);
            }

            server.Fight(turn);
            server.Turn(turn);
            if (turn > WarmUpTurns)
            {
                whole.Turn(Stopwatch.GetElapsedTime(from), ids);
                own.Turn(server.WalkersTook, ids);
            }

            server.KeepStanding();
        }

        Assert.Equal(0, server.Falls);
        var (all, his) = (whole.TakeWindow()!, own.TakeWindow()!);
        return (all.MedianTurnMicros, all.P99TurnMicros, his.MedianTurnMicros, his.P99TurnMicros);
    }
}

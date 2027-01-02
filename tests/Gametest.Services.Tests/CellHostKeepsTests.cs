using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Ledger;
using Gametest.Services.Economy;
using Gametest.Services.Saving;

namespace Gametest.Services.Tests;

/// <summary>
/// A cell server of a world that is kept reads what one wore and how the silo was left, and writes nothing over it before it has
/// (<see cref="OneCellServer"/>).
/// </summary>
public class CellHostKeepsTests
{
    private const byte Chest = (byte)GearPlace.ChestPlate;
    private const byte Hand = (byte)GearPlace.Tool;

    // Two of the four steps done, and ore gone.
    private static readonly SavedSilo HalfDone = new([0, 1], 900, 70, 100, 0, false, 0, [], [], []);

    // As it is filled, but for some ore: worth saving, and with no step done.
    private static readonly SavedSilo HardlyTouched = new([], 990, 70, 100, 0, false, 0, [], [], []);

    private static readonly State AtSilo = new(Silo.XCm - 250, Silo.ZCm, 9_000);

    private readonly MemorySaveStore saves = new();
    private readonly MemoryLedgerStore ledger = new();

    [Fact]
    public async Task WithoutANameNoRowIsAskedForAtAJoin()
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 1, Wearing(suit, tool), HalfDone);
        await using var server = new OneCellServer(saves, ledger, keepsWorld: false);
        server.Join(OneCellServer.AtLocker);
        await server.PastASaveTurnAsync();
        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Carried.Length == 2));
        server.Leave();
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 0);

        Assert.Empty(server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers));
        Assert.Empty(server.All<LoadThingRequest>(Subjects.SavingLoadThing));
        Assert.All(server.Told<BackpackNow>(), b => Assert.All(b.Places!, p => Assert.Equal(0, p)));
        Assert.All(server.Saves, s => Assert.True(Cell.SavesAt(s.Turn), "a save out of its turn"));
        Assert.DoesNotContain(server.Log, l => l.Contains("asks for", StringComparison.Ordinal) || l.Contains("as it was", StringComparison.Ordinal) || l.Contains("is kept", StringComparison.Ordinal));
    }

    // Nothing of it is written while its row has not come: what it wore would be written over by what it has not put on yet.
    [Fact]
    public async Task NoOneIsSavedBeforeItsRowHasCome()
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool));
        await using var server = new OneCellServer(saves, ledger, silentTo: Subjects.SavingLoadPlayers);
        server.Join(OneCellServer.AtLocker);
        await server.PastASaveTurnAsync();
        await server.UntilAsync(() => server.Log.Contains("the saving has not said yet what player 1 had on; it is asked again"));

        Assert.DoesNotContain(server.Saves, s => s.Players.Length > 0);
        var asked = server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).ToList();
        Assert.All(asked, a => Assert.Equal([1], a.PlayerIds));
        Assert.InRange(asked.Count, 3, 40);

        // It comes late, and as many times as it was asked for.
        await server.AnswerHeldAsync(Subjects.SavingLoadPlayers);

        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Length > 0));
        Assert.Equal([Hand, Chest], server.Told<BackpackNow>()[^1].Places!);
        Assert.Equal([Hand, Chest], server.Saves.First(s => s.Players.Length > 0).Players[0].Player.Places);
        Assert.Single(server.Log, "gear: player 1 has 2 things on, as it was saved");
        Assert.Single(server.Log, l => l.Contains("has not said yet", StringComparison.Ordinal));
        var said = server.Told<BackpackNow>().Count(b => b.Places!.Contains(Chest));
        await server.PastASaveTurnAsync();
        Assert.Equal(said, server.Told<BackpackNow>().Count(b => b.Places!.Contains(Chest)));
    }

    // One evening it takes its tool in its hand and closes the window; the next, on the other cell server, it holds it.
    [Fact]
    public Task WhatOneHasInHandIsThereTheNextEvening() => TwoEveningsAsync(saves, ledger);

    // The same over the stores that a kept world has.
    [PostgresFact]
    public async Task WhatOneHasInHandIsThereTheNextEveningInPostgres()
    {
        await using var database = await PostgresDatabase.NewAsync();
        await TwoEveningsAsync(await PostgresSaveStore.ConnectAsync(database.Source, TextWriter.Null, CancellationToken.None), await database.LedgerAsync());
    }

    [Fact]
    public async Task ALeaverIsSavedBeforeItIsGone()
    {
        await using var server = new OneCellServer(saves, ledger);
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Length > 0));
        var there = OneCellServer.AtLocker with { XCm = OneCellServer.AtLocker.XCm + 30 };

        server.Send(PlayerState.Of(50, there, false, false, 0));
        server.Leave();

        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 0);
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Any(p => p.Player.State == there)));
        await server.PastASaveTurnAsync();
        var last = Assert.Single(server.Saves, s => s.Players.Any(p => p.Player.State == there));
        Assert.Equal(1, Assert.Single(last.Players).Player.PlayerId);
        Assert.Equal(there, Codec.DecodeInternal<HandOver>(Assert.Single(await saves.LoadPlayersAsync([1], CancellationToken.None)).State).State);
    }

    // Else a stop within five seconds after it, with the window still open, would keep it as standing, and it would begin in town
    // with its ore.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OneWhoFallsIsSavedAtOnceInAKeptWorld(bool keepsWorld)
    {
        await using var server = new OneCellServer(saves, ledger, keepsWorld: keepsWorld);
        server.Join(default, reply: new JoinReply(1, OneCellServer.FarOut, 1, Suit: 0, Body: (byte)BodyState.Damaged));
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Length > 0));
        await server.PastASaveTurnAsync();

        server.Downs();

        // It is told in the turn it falls, after that turn's save is sent.
        await server.UntilAsync(() => server.Told<DistressNow>().Any(d => d.State == (byte)DistressState.Down));
        List<SaveRequest> fell = [.. server.Saves.Where(s => s.Players.Any(p => p.Player.Body == (byte)BodyState.Downed))];
        if (keepsWorld)
        {
            Assert.NotEmpty(fell);
            Assert.NotEqual(0u, Assert.Single(fell[0].Players).Player.DownedAt);
        }
        else
        {
            Assert.All(fell, s => Assert.True(Cell.SavesAt(s.Turn), "a save out of its turn"));
        }
    }

    // It came in, and its server fell before it had saved it. The row that server wrote last evening is not of where it stands now.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LastEveningsRowIsNotWhatATakeoverGoesBy(bool keepsWorld)
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool) with { State = OneCellServer.FarOut, Suit = 30, Body = (byte)BodyState.Damaged });
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), keepsWorld: keepsWorld);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());

        server.TakesOverFrom(2);
        await server.UntilAsync(() => server.Log.Any(l => l.StartsWith("loads the save of cell server 2: ", StringComparison.Ordinal)));
        server.IsGiven();
        server.Send(PlayerState.Of(50, OneCellServer.AtLocker, false, false, 0));

        await server.UntilAsync(() => server.Log.Any(l => l.StartsWith("took up 1", StringComparison.Ordinal)));
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Length > 0));
        var saved = server.Saves.First(s => s.Players.Length > 0).Players[0].Player;
        Assert.Contains(keepsWorld ? "took up 1" : "took up 1 from the save", server.Log);
        Assert.Equal(keepsWorld ? ((byte)100, (byte)BodyState.Healthy) : ((byte)30, (byte)BodyState.Damaged), (saved.Suit, saved.Body));

        // What it wore it has on in either case.
        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Carried.Length == 2 && b.Places!.Contains(Chest)));
    }

    // It closed the window before the saving had answered: the row from the evening before still says what it wore.
    [Fact]
    public async Task ALeaverWhoseRowHasNotComeLeavesItAsItWas()
    {
        await OneCellServer.SavedAsync(saves, 1, Wearing(100_014, 100_011));
        await using var server = new OneCellServer(saves, ledger, silentTo: Subjects.SavingLoadPlayers);
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).Any());
        server.Leave();
        await server.PastASaveTurnAsync();
        await server.AnswerHeldAsync(Subjects.SavingLoadPlayers);
        await server.PastASaveTurnAsync();

        Assert.DoesNotContain(server.Saves, s => s.Players.Length > 0);
        Assert.InRange(server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).Count(), 1, 2);
    }

    // It left and came again before the saving answered: the answer to its first time does not do for its second.
    [Fact]
    public async Task AnAnswerFromBeforeItCameAgainIsPassedOver()
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await using var server = new OneCellServer(saves, ledger, silentTo: Subjects.SavingLoadPlayers);
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).Any());
        server.Leave();
        await server.UntilAsync(() => server.Log.Contains("client left 1"));
        await OneCellServer.SavedAsync(saves, 1, Wearing(suit, tool));
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.Log.Count(l => l == "client joined 1") == 2);
        var first = server.FirstReplyTo(Subjects.SavingLoadPlayers);
        server.Give(first, Codec.EncodeInternal(new LoadPlayersReply([1], [])));
        await Task.Delay(500);
        Assert.DoesNotContain(server.Saves, s => s.Players.Length > 0);

        await server.AnswerHeldAsync(Subjects.SavingLoadPlayers);

        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Places!.Contains(Chest)));
    }

    // It lay far out when all was closed, and comes in the cell server's first turn, before the saving answers. Its tool and its ore stay there in a backpack, its suit stays on it, and it wakes in town.
    [Fact]
    public async Task OneWhoLayDownWhenAllWasClosedWakesInTownWithItsSuitOn()
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await BookAsync(ThingBookings.FillSilo());
        await BookAsync(OutpostBookings.StartOre(1, 300));
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool) with { State = OneCellServer.FarOut, Body = (byte)BodyState.Downed, Suit = 0, Ore = 300, DownedAt = OneCellServer.Ago(5_010) });
        var world = await OneCellServer.ResumedAsync(saves, Preset.Parse("""{ "name": "one", "outpost": true, "distress": true, "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }"""));
        var reply = world.Join(1);
        Assert.Equal((OneCellServer.FarOut, (byte)BodyState.Downed), (reply.Place, reply.Body));

        await using var server = new OneCellServer(saves, ledger, silentTo: Subjects.SavingLoadPlayers);
        server.Join(default, reply: reply);

        // The ledger has said what it carries, and its time is up; but which of it is its suit is not known yet.
        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Carried.Length == 2));
        await Task.Delay(300);
        Assert.DoesNotContain(server.All<BookRequest>(Subjects.EconomyBook), b => b.And.Any(l => l.Asset == LedgerAssets.Crate(tool)));
        await server.AnswerHeldAsync(Subjects.SavingLoadPlayers);
        await server.TellThingsUntilAsync(() => server.Log.Contains("distress: player 1 wakes in the outpost"));
        var seen = TurnClock.TurnAt(DateTimeOffset.UtcNow);
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Any(p => p.Player.Body == (byte)BodyState.Healthy)));

        // Saved in the turn it woke, not in the next save turn.
        Assert.InRange(server.Saves.First(s => s.Players.Any(p => p.Player.Body == (byte)BodyState.Healthy)).Turn, 0u, seen);

        var (x, z) = DistressSignal.WakesAt(1);
        var saved = Assert.Single(server.Saves.First(s => s.Players.Any(p => p.Player.Body == (byte)BodyState.Healthy)).Players).Player;
        Assert.Equal((x, z, 0), (saved.State.XCm, saved.State.ZCm, saved.Ore));
        Assert.Equal([(suit, Chest)], saved.Carried.Zip(saved.Places));
        var backpack = Backpacks.IdOf(1, 1);
        var lying = Assert.Single(await ledger.ThingsAsync(CancellationToken.None), t => t.Asset == LedgerAssets.Crate(backpack));
        Assert.Equal((LedgerAccount.Ground, OneCellServer.FarOut.XCm, OneCellServer.FarOut.ZCm), (lying.Owner, lying.XCm, lying.ZCm));
        Assert.Equal(LedgerAccount.Thing(backpack), Assert.Single(await ledger.ThingsAsync(CancellationToken.None), t => t.Asset == LedgerAssets.Crate(tool)).Owner);
        Assert.Equal(300, Assert.Single(await ledger.HoldingsAsync(CancellationToken.None), h => h.Asset == LedgerAssets.Ore && h.Account == LedgerAccount.Thing(backpack)).Amount);
    }

    [Fact]
    public async Task NoSiloIsSavedBeforeItsRowHasCome()
    {
        // Written by the other server last evening, and this one has something of its own that is worth saving.
        await OneCellServer.SavedAsync(saves, 2, silo: HalfDone);
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true };
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(HardlyTouched));
        await using var server = new OneCellServer(saves, ledger, cell: cell, silentTo: Subjects.SavingLoadThing);
        await server.PastASaveTurnAsync();
        await server.UntilAsync(() => server.Log.Contains("the saving has not said yet how the silo was left; it is asked again"));

        Assert.DoesNotContain(server.Saves, s => s.Silo is not null);
        Assert.InRange(server.All<LoadThingRequest>(Subjects.SavingLoadThing).Count(), 3, 40);

        await server.AnswerHeldAsync(Subjects.SavingLoadThing);

        await server.UntilAsync(() => server.Saves.Any(s => s.Silo is not null));
        Assert.Equal([0, 1], server.Saves.First(s => s.Silo is not null).Silo!.Done);
        Assert.Equal(["loads the silo of cell server 2: 2 of 4 steps done, 900 ore"], server.Log.Where(l => l.Contains("load", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ASiloThatNobodyHasSavedIsAsAtTheStart()
    {
        await using var server = new OneCellServer(saves, ledger);
        await server.UntilAsync(() => server.Log.Contains("no silo is kept: it is as at the start"));

        Assert.Single(server.All<LoadThingRequest>(Subjects.SavingLoadThing));
        Assert.Single(server.Log, "asks for the silo as it was left");
    }

    // The other server fell before it had written the silo anew: the row is from last evening, when it was this one's.
    [Fact]
    public async Task ASiloTakenOverIsTheOneThatIsKeptWhoeverWroteIt()
    {
        await OneCellServer.SavedAsync(saves, 1, silo: HalfDone);
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2));
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());
        Assert.Empty(server.All<LoadThingRequest>(Subjects.SavingLoadThing));

        server.TakesOverFrom(2);

        await server.UntilAsync(() => server.Log.Contains("loads the silo of cell server 1: 2 of 4 steps done, 900 ore"));
        await server.UntilAsync(() => server.Saves.Any(s => s.Silo is not null));
        Assert.Equal([0, 1], server.Saves.First(s => s.Silo is not null).Silo!.Done);
    }

    // Without a name a silo that nobody answers for begins anew after a second. Here it has an evening's work in it.
    [Fact]
    public async Task ASiloThatMovedHereIsAskedForUntilItComes()
    {
        await OneCellServer.SavedAsync(saves, 2, silo: HalfDone);
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true };
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(HardlyTouched));
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), cell: cell, silentTo: Subjects.SavingLoadThing);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());

        server.IsGivenTheRest();

        await server.UntilAsync(() => server.All<LoadThingRequest>(Subjects.SavingLoadThing).Count() >= 4);
        await server.PastASaveTurnAsync();
        Assert.DoesNotContain(server.Saves, s => s.Silo is not null);

        await server.AnswerHeldAsync(Subjects.SavingLoadThing);

        await server.UntilAsync(() => server.Saves.Any(s => s.Silo is not null));
        Assert.Equal([0, 1], server.Saves.First(s => s.Silo is not null).Silo!.Done);
        Assert.Single(server.Log, "loads the silo of cell server 2: 2 of 4 steps done, 900 ore");
    }

    // Both questions are answered, that for the fallen server's saves and that for the silo: it is taken once.
    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    public async Task ASiloIsTakenUpOnce(int fallen)
    {
        await OneCellServer.SavedAsync(saves, fallen, silo: HalfDone);
        await using var server = new OneCellServer(saves, ledger, owners: fallen == 1 ? (1, 1) : (1, 2));
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());

        // The other server's cells; or this one came back in time, and has its own again.
        server.TakesOverFrom(fallen);

        // A save turn can pass while the silo is still asked for; it is saved in the next.
        await server.UntilAsync(() => server.Saves.Any(s => s.Silo is not null));
        await server.PastASaveTurnAsync();
        Assert.Equal([$"loads the silo of cell server {fallen}: 2 of 4 steps done, 900 ore"], server.Log.Where(l => l.Contains("the silo of cell server", StringComparison.Ordinal)));
        Assert.Equal([0, 1], server.Saves.First(s => s.Silo is not null).Silo!.Done);
    }

    // The world is started again with a preset that begins the silo with its first steps done: what is kept of it stands, though less is done in it.
    [Fact]
    public async Task AKeptSiloIsTakenOverThePresetsStartAndNeverOverwritten()
    {
        await OneCellServer.SavedAsync(saves, 2, silo: HalfDone);
        await using var server = new OneCellServer(saves, ledger, cell: WithTheLiftLeft(), silentTo: Subjects.SavingLoadThing);
        await server.PastASaveTurnAsync();
        Assert.DoesNotContain(server.Saves, s => s.Silo is not null);

        await server.AnswerHeldAsync(Subjects.SavingLoadThing);

        await server.UntilAsync(() => server.Saves.Any(s => s.Silo is not null));
        Assert.All(server.Saves.Where(s => s.Silo is not null), s => Assert.Equal((2, 900), (s.Silo!.Done.Length, s.Silo.Ore)));
        Assert.Equal(["loads the silo of cell server 2: 2 of 4 steps done, 900 ore"], server.Log.Where(l => l.Contains("load", StringComparison.Ordinal)));
    }

    // One puts its tool and some ore in the open silo and logs out, and all is closed. The next evening one begins in town, with the tool
    // neither in its bag nor in its locker; and another, at the silo, sees both there and takes the tool. The preset is one that would begin
    // the silo with the lift left.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhatWasPutInTheSiloLiesThereTheNextEvening(bool byAnotherServer)
    {
        var (_, tool) = await OneCellServer.FetchAsync(ledger);
        foreach (var booking in new[] { ThingBookings.FillSilo(), OldBookings.TakeOre(1, 475), OldBookings.TakeOre(2, 500) })
        {
            await BookAsync(booking);
        }

        await OneCellServer.SavedAsync(saves, 1, silo: new SavedSilo([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], []));
        await using (var first = new OneCellServer(saves, ledger, logOut: true))
        {
            await first.UntilAsync(() => first.Log.Contains("loads the silo of cell server 1: 4 of 4 steps done, 25 ore"));
            first.Join(AtSilo);
            await first.UntilAsync(() => first.Told<BackpackNow>().Any(b => b.Carried.Length == 2 && b.Ore == 475));
            first.Send(new BesidePress((byte)BesideDo.In, (byte)BesideKind.Silo, Thing: tool));
            await first.UntilAsync(() => first.Told<BackpackNow>()[^1].Carried.Length == 1);
            first.Send(new BesidePress((byte)BesideDo.In, (byte)BesideKind.Silo, Ore: 50));
            await first.UntilAsync(() => first.Told<BackpackNow>()[^1].Ore == 425);
            await first.UntilAsync(() => first.Saves.Any(s => s.Silo is { Ore: 75 }));
        }

        await using var next = new OneCellServer(saves, ledger, server: byAnotherServer ? 2 : 1, fence: 20, cell: WithTheLiftLeft());
        await next.UntilAsync(() => next.Log.Contains("loads the silo of cell server 1: 4 of 4 steps done, 75 ore"));
        next.Join(OneCellServer.AtLocker);
        next.Join(AtSilo, player: 2);
        await next.UntilAsync(() => next.Told<BackpackNow>().Any(b => b.Ore == 425) && next.Told<LockerNow>().Any() && next.Told<BackpackNow>(2).Any(b => b.Ore == 500));
        Assert.All(next.Told<BackpackNow>(), b => Assert.DoesNotContain(b.Carried, t => t.Id == tool));
        Assert.All(next.Told<LockerNow>(), l => Assert.DoesNotContain(l.Things, t => t.Id == tool));

        next.Send(new BesidePress((byte)BesideDo.Open, (byte)BesideKind.Silo), player: 2);
        await next.UntilAsync(() => next.Told<BesideNow>(2).Any());
        var there = next.Told<BesideNow>(2)[0];
        Assert.Equal((75, tool), (there.Ore, Assert.Single(there.Things).Id));

        next.Send(new BesidePress((byte)BesideDo.Out, (byte)BesideKind.Silo, Thing: tool), player: 2);
        await next.UntilAsync(() => next.Told<BackpackNow>(2)[^1].Carried.Any(t => t.Id == tool) && next.Told<BesideNow>(2)[^1].Things.Length == 0);
        Assert.Equal(LedgerAccount.Player(2), Assert.Single(await ledger.ThingsAsync(CancellationToken.None), t => t.Asset == LedgerAssets.Crate(tool)).Owner);
    }

    // Two lift the vessel aboard and take nothing, and all is closed. It was saved open, with all of its ore in it and nobody's name on any;
    // the next evening it lies there, and one who had no part in it takes what it has room for.
    [Fact]
    public async Task AFullOpenSiloLiesThereTheNextEvening()
    {
        await using (var first = new OneCellServer(saves, ledger, cell: WithTheLiftLeft()))
        {
            await first.UntilAsync(() => first.Log.Contains("no silo is kept: it is as at the start"));
            int[] both = [1, 2];
            Assert.All(both, p => first.Join(AtSilo, player: p));
            await first.UntilAsync(() => both.All(p => first.Told<Welcome>(p).Any()));

            // The fast lift is twenty seconds of both.
            for (var turn = 1u; turn < 400 && !first.Saves.Any(s => s.Silo is { Done.Length: 4 }); turn++)
            {
                Assert.All(both, p => first.Send(PlayerState.Of(turn, AtSilo, false, true, (byte)WorkWay.Fast), player: p));
                await Task.Delay(100);
            }

            await first.UntilAsync(() => both.All(p => first.Told<JobNow>(p) is [.., { StepsDone: 4, Ore: Silo.Ore, Carried: 0 }]));
            var saved = first.Saves.First(s => s.Silo is { Done.Length: 4 }).Silo!;
            Assert.Equal((Silo.Ore, 0, 0), (saved.Ore, saved.Holders.Length, saved.HeldOre.Length));
            Assert.All(both, p => Assert.All(first.Told<BackpackNow>(p), b => Assert.Equal(0, b.Ore)));
            Assert.Equal(Silo.Ore, await OreAsync(LedgerAccount.Thing(Silo.ThingId)));
        }

        await using var next = new OneCellServer(saves, ledger, fence: 20, cell: WithTheLiftLeft());
        await next.UntilAsync(() => next.Log.Contains("loads the silo of cell server 1: 4 of 4 steps done, 1000 ore"));
        next.Join(AtSilo, player: 3);
        await next.UntilAsync(() => next.Told<JobNow>(3) is [.., { StepsDone: 4, Ore: Silo.Ore }]);

        // It is refused until the server has heard of the ledger what it holds, and asks again.
        for (var answers = 0; next.Told<Emptied>(3) is [] or [.., { What: (byte)EmptiedWhat.OneAtATime }]; answers++)
        {
            next.Send(new BesidePress((byte)BesideDo.Out, (byte)BesideKind.Silo), player: 3);
            await next.UntilAsync(() => next.Told<Emptied>(3).Count > answers);
        }

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 750, OreLeft: 250, Stays: (byte)EmptiedStays.Room), next.Told<Emptied>(3)[^1]);
        await next.UntilAsync(() => next.Saves.Any(s => s.Silo is { Ore: 250 }));
        Assert.Equal((750L, 250L), (await OreAsync(LedgerAccount.Player(3)), await OreAsync(LedgerAccount.Thing(Silo.ThingId))));
        Assert.Equal(Silo.Ore, (await ledger.HoldingsAsync(CancellationToken.None)).Where(h => h.Asset == LedgerAssets.Ore && h.Amount > 0).Sum(h => h.Amount));
    }

    // Nothing is kept of it, or it moved here and has no row: it begins as the preset says, and that is nobody's work to save.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ThePresetsStartOfTheSiloIsNotSaved(bool keepsWorld)
    {
        var cell = WithTheLiftLeft();
        await using (var server = new OneCellServer(saves, ledger, owners: keepsWorld ? null : (1, 2), keepsWorld: keepsWorld, cell: cell))
        {
            if (!keepsWorld)
            {
                await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());
                server.IsGivenTheRest();
            }

            await server.UntilAsync(() => server.Log.Contains(keepsWorld ? "no silo is kept: it is as at the start" : "the silo moved here has no save; it starts fresh"));
            await server.PastASaveTurnAsync();
            Assert.DoesNotContain(server.Saves, s => s.Silo is not null);
        }

        Assert.Equal([0, 1, 2], cell.SiloSave()!.Done);
    }

    private static Cell WithTheLiftLeft()
    {
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true, SideBySide = true, TwoHands = true };
        cell.BeginSiloAt(3);
        return cell;
    }

    private static HandOver Wearing(int suit, int tool) => new(1, OneCellServer.AtLocker, 40, Carried: [suit, tool], Places: [Chest, Hand]);

    private static async Task TwoEveningsAsync(ISaveStore saves, ILedgerStore ledger)
    {
        var (_, tool) = await OneCellServer.FetchAsync(ledger);
        await using (var evening = new OneCellServer(saves, ledger))
        {
            evening.Join(OneCellServer.AtLocker);
            await evening.UntilAsync(() => evening.Told<BackpackNow>().Any(b => b.Carried.Length == 2));
            evening.Send(new PlaceThing(tool, Hand));
            await evening.UntilAsync(() => evening.Log.Contains($"gear: player 1 put thing {tool} in place {Hand}"));
            var seen = TurnClock.TurnAt(DateTimeOffset.UtcNow);
            await evening.UntilAsync(() => evening.Saves.Any(s => s.Players.Any(p => p.Player.Places.Contains(Hand))));

            // Not in the next save turn, but in the one the move ended in.
            Assert.InRange(evening.Saves.First(s => s.Players.Any(p => p.Player.Places.Contains(Hand))).Turn, 0u, seen);
            evening.Leave();
            await evening.UntilAsync(() => evening.Log.Contains("client left 1"));
        }

        await using var next = new OneCellServer(saves, ledger, server: 2, fence: 20);
        next.Join(OneCellServer.AtLocker);
        await next.UntilAsync(() => next.Told<BackpackNow>().Any(b => b.Places!.Contains(Hand)));

        var told = next.Told<BackpackNow>().First(b => b.Places!.Contains(Hand));
        Assert.Equal((byte)GearPlace.Tool, told.Places![Array.FindIndex(told.Carried, t => t.Id == tool)]);
        Assert.Single(told.Places, p => p != 0);
        await next.UntilAsync(() => next.Saves.Any(s => s.Players.Length > 0));
        Assert.Contains(Hand, next.Saves.First(s => s.Players.Length > 0).Players[0].Player.Places);
    }

    private async Task<long> OreAsync(string account) =>
        (await ledger.HoldingsAsync(CancellationToken.None)).Where(h => h.Account == account && h.Asset == LedgerAssets.Ore).Sum(h => h.Amount);

    private async Task BookAsync(BookRequest booking) =>
        Assert.Equal((byte)BookOutcome.Booked, Codec.DecodeInternal<BookReply>((await new EconomyModule(ledger).AnswerLedgerAsync(Subjects.EconomyBook, Codec.EncodeInternal(booking), CancellationToken.None))!).Outcome);
}

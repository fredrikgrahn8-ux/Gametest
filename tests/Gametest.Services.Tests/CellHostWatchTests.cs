using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Rules;
using Gametest.Rules.Fights;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Fights;

namespace Gametest.Services.Tests;

/// <summary>
/// The one who keeps watch at the cell server, on the real clock (<see cref="OneCellServer"/>): the server that owns his first post bears him,
/// and nothing of him leaves it but what others see of him. One burst fells anybody here, and whoever fell is up again after a second.
/// </summary>
public class CellHostWatchTests
{
    private const byte Burst = (byte)FightAbility.ControlledBurst;

    // The line of the two servers. Lines lie at whole numbers of 250 m, so there the round is the car's, moved to one.
    private const int LineXCm = -125_000;

    private static readonly string Deadly = OurFight.Json.Replace("\"harm\": 21", "\"harm\": 900", StringComparison.Ordinal);

    private static readonly WatchWorld AtTheCar = new(TheCar.Watch);
    private static readonly WatchWorld AtTheLine = new(new WatchRound(LineXCm - 1_000, TheCar.Watch.MiddleZCm, [.. TheCar.Watch.Corners.Select(c => (c.XCm - TheCar.Watch.MiddleXCm + LineXCm - 1_000, c.ZCm))]));

    // Where he leaves one alone, 40 m from the car's middle, and where he does not, a few steps from the leg that he walks first.
    private static readonly State Outside = AtTheCar.FirstPost with { XCm = AtTheCar.FirstPost.XCm + 2_550 };
    private static readonly State Inside = AtTheCar.FirstPost with { XCm = AtTheCar.FirstPost.XCm + 700, ZCm = AtTheCar.FirstPost.ZCm + 800 };

    // Half a minute of him, which three of the tests read.
    private static readonly Lazy<Task<OneCellServer>> ThreeHundredTurns = new(RunAsync);

    // In a world with a town, so that somebody could be out of it. The only player is in town.
    [Fact]
    public async Task TheHostBearsHimAndTheReportDoesNotKnowHim()
    {
        await using var server = New(AtTheCar, outpost: true);
        server.Join(OneCellServer.AtLocker);
        await server.UntilAsync(() => server.Told<ServerFigures>().Count == 1);

        Assert.Equal("watch: born", server.Log.First(l => l.StartsWith("watch:", StringComparison.Ordinal)));
        Assert.Single(server.Log, "watch: born");
        var reports = server.All<OwnedReport>(Subjects.WorldOwned).ToList();
        Assert.Equal([1], reports[^1].Players);
        Assert.All(reports, r =>
        {
            Assert.DoesNotContain(Watch.Id, r.Players);
            Assert.Equal(r.Players.Length, r.Loads.Sum(l => l.Players));
            Assert.False(r.Out);
        });
        Assert.Equal(1, server.Told<ServerFigures>().Single().Clients);
    }

    [Fact]
    public async Task HeWalksHisRoundMarksAndFalls()
    {
        var server = await ThreeHundredTurns.Value;
        var watch = server.Log.Where(l => l.StartsWith("watch:", StringComparison.Ordinal)).ToList();

        Assert.Equal(["watch: born", "watch: looks at player 1"], watch.Take(2));
        Assert.Equal("watch: raises the weapon at player 2", watch.First(l => l.Contains("weapon", StringComparison.Ordinal)));
        Assert.Contains("watch: lowers the weapon, from player 2", watch);
        Assert.DoesNotContain("watch: a step of his is refused", watch);
        Assert.DoesNotContain(watch, l => l.StartsWith("watch: press", StringComparison.Ordinal));

        // He went before he was marked, and is back at his post when he is up.
        var seen = server.Told<Positions>().SelectMany(p => p.Others).Where(o => o.PlayerId == Watch.Id).Select(o => o.State).ToList();
        Assert.Equal(AtTheCar.FirstPost, seen[0]);
        Assert.Contains(seen, s => s.ZCm > AtTheCar.FirstPost.ZCm + 100);

        // He acts before the fight of a turn: that he fell in it he has a turn later, when what the turn told has been sent.
        Assert.True(server.PublishedBefore("watch: lowers the weapon, from player 2") > server.PublishedBefore($"fight: player {Watch.Id} falls"));
        Assert.Contains(AtTheCar.FirstPost, seen.SkipWhile(s => s.ZCm <= AtTheCar.FirstPost.ZCm + 100));
    }

    [Fact]
    public async Task NothingIsBookedOrSavedForHim()
    {
        var server = await ThreeHundredTurns.Value;

        // Everybody is saved every five seconds, and booked something for every ten.
        Assert.True(server.Saves.Count(s => s.Players.Length == 2) >= 2);
        Assert.All(server.Saves.SelectMany(s => s.Players), p => Assert.InRange(p.Player.PlayerId, 1, 2));
        var bookings = server.All<BookRequest>(Subjects.EconomyBook).ToList();
        Assert.Contains(bookings, b => b.To == LedgerAccount.Player(2));
        Assert.All(bookings, b => Assert.DoesNotContain($"{Watch.Id}", $"{b}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NothingIsSentToHim()
    {
        var server = await ThreeHundredTurns.Value;

        Assert.True(server.Told<Positions>().Count >= 290);
        Assert.Empty(server.ToPlayer(Watch.Id));
    }

    // The one he warns has marked him, and so he fights. What he presses and what it came to stands in the log and is sent to nobody; the one he
    // fires at is told of the shot.
    [Fact]
    public async Task HisPressesAreAnsweredInTheLogAlone()
    {
        await using var server = New(AtTheCar, json: OurFight.Json);
        server.Join(Inside);
        await server.UntilAsync(() => server.Told<Effect>().Any(e => e.WarnPercent > 0));
        server.Send(new Mark(Watch.Id));
        await server.UntilAsync(() => server.Log.Contains("watch: press 1 goes") && server.Told<ShotsTold>().Count > 0);

        var watch = server.Log.Where(l => l.StartsWith("watch:", StringComparison.Ordinal)).ToList();
        Assert.Equal(["watch: fights player 1", "watch: press 1, ControlledBurst at player 1", "watch: press 1 goes"], watch.SkipWhile(l => l != "watch: fights player 1").Take(3));
        Assert.DoesNotContain(watch, l => l.Contains("refused", StringComparison.Ordinal));
        Assert.Contains(server.Log, l => l.StartsWith($"fight: player {Watch.Id} at player 1, Controlled Burst", StringComparison.Ordinal));
        Assert.Equal((Watch.Id, 1), server.Told<ShotsTold>()[0].Shots.Select(s => (s.Shooter, s.Target)).Single());
        Assert.Empty(server.Told<PressAnswer>());
        Assert.Empty(server.ToPlayer(Watch.Id));
    }

    // One who has marked him and does not fire is felled by him, is told so as by anybody, and stands up again. Nothing is booked or saved for him.
    [Fact]
    public async Task WhoHeFellsIsFelledAsByAnybody()
    {
        await using var server = New(AtTheCar, ledgerTrial: true);
        server.Join(Inside);
        await server.UntilAsync(() => server.Told<Effect>().Any(e => e.WarnPercent > 0));
        server.Send(new Mark(Watch.Id));
        await server.UntilAsync(() => server.Log.Contains("trial: player 1 stands up"));
        await server.UntilAsync(() => server.All<BookRequest>(Subjects.EconomyBook).Any() && server.Saves.Count > 0);

        Assert.Contains("fight: player 1 falls", server.Log);
        Assert.Contains("watch: press 1 goes", server.Log);
        Assert.Equal((Watch.Id, 1), server.Told<ShotsTold>()[0].Shots.Select(s => (s.Shooter, s.Target)).Single());
        Assert.Contains("trial: player 1 is down", server.Log);
        Assert.Contains(server.Told<TrialNow>(), t => t is { State: (byte)TrialState.Down, What: (byte)TrialHit.ControlledBurst, By: Watch.Place });
        Assert.All(server.All<BookRequest>(Subjects.EconomyBook), b => Assert.DoesNotContain($"{Watch.Id}", $"{b}", StringComparison.Ordinal));
        Assert.All(server.Saves.SelectMany(s => s.Players), p => Assert.Equal(1, p.Player.PlayerId));
        Assert.Empty(server.ToPlayer(Watch.Id));
    }

    [Fact]
    public async Task AMapThatGivesHisPostAwayLetsHimGo()
    {
        await using var server = New(AtTheCar);
        await server.UntilAsync(() => server.Log.Contains("watch: born"));
        server.Join(Outside);
        await server.UntilAsync(() => Rows(server) == 1);

        // The other server says nothing, so the player stays; he goes all the same.
        server.TheEastGoes(1, 3);
        await server.UntilAsync(() => server.Log.Contains("watch: let go") && server.Told<OutOfRange>().Count == 1);
        var gone = server.Told<IMessage>().Count;
        await Task.Delay(500);
        Assert.All(server.Told<IMessage>().Skip(gone).OfType<Positions>(), p => Assert.Empty(p.Others));
        Assert.Equal([Watch.Id], server.Told<PlayerLeft>().Select(l => l.PlayerId));

        server.IsGivenTheRest();
        await server.UntilAsync(() => Rows(server) == 2);
        var told = server.Told<IMessage>().ToList();
        Assert.Equal(2, server.Log.Count(l => l == "watch: born"));
        Assert.Equal([Watch.Id, Watch.Id], server.Told<PlayerLeft>().Select(l => l.PlayerId));
        Assert.True(told.FindLastIndex(m => m is PlayerLeft) < told.FindLastIndex(m => m is Rarely));
        await server.UntilAsync(() => server.Told<Positions>()[^1].Others.Length == 1);
        Assert.Equal(AtTheCar.FirstPost, server.Told<IMessage>().Skip(gone).OfType<Positions>().First(p => p.Others.Length == 1).Others[0].State);

        static int Rows(OneCellServer server) => server.Told<Rarely>().Count(r => r.PlayerId == Watch.Id && r.Place == Watch.Place);
    }

    // He stands in the east, and player 1 a few metres from him in the west. The east falls while each has the other marked and he is hurt.
    [Fact]
    public async Task WhenHisServerFallsInAFightTheOtherBearsHimWhole()
    {
        await using var west = New(AtTheLine, server: 1, owners: (1, 2), json: OurFight.Json);
        await using (var east = New(AtTheLine, server: 2, owners: (1, 2), json: OurFight.Json))
        {
            east.IsHeardBy(west);
            west.IsHeardBy(east);

            // He has gone some steps from his post, so that the new one is known from him.
            await east.UntilAsync(() => east.All<ShadowCopies>(Subjects.Cell(1, "shadows")).LastOrDefault()?.Players.SingleOrDefault()?.State.ZCm > AtTheLine.FirstPost.ZCm + 100);
            west.Join(AtTheLine.FirstPost with { XCm = LineXCm - 300, ZCm = AtTheLine.FirstPost.ZCm + 200 });
            await west.UntilAsync(() => Of<Effect>(west).Any(e => e.WarnPercent > 0));
            west.Send(new Mark(Watch.Id));
            await west.UntilAsync(() => Of<Effect>(west).Any(e => e.YourLock >= 50));
            west.Send(new PressAbility(Burst, 1));
            await west.UntilAsync(() => Of<Rarely>(west).Any(r => r.Suit < 100));
            Assert.Contains("watch: raises the weapon at player 1", east.Log);
        }

        Assert.DoesNotContain("watch: born", west.Log);
        west.TakesOverFrom(2);
        await west.UntilAsync(() => west.Told<PlayerLeft>().Count == 1);
        Assert.Contains("watch: born", west.Log);
        var born = west.Told<IMessage>().ToList().FindIndex(m => m is PlayerLeft { PlayerId: Watch.Id });
        await west.UntilAsync(() => After<Positions>().Any(p => p.Others.Length == 1) && After<Rarely>().Any() && After<Effect>().Any());

        Assert.Equal(AtTheLine.FirstPost, After<Positions>().First(p => p.Others.Length == 1).Others[0].State);
        Assert.Equal((100, (byte)BodyState.Healthy), ((int)After<Rarely>().First().Suit, After<Rarely>().First().Body));
        Assert.Equal(new Effect(Watch.Id, YourLock: 0, Marked: false, WarnPercent: 0), After<Effect>().First());

        IEnumerable<T> After<T>()
            where T : IMessage => west.Told<IMessage>().Skip(born).OfType<T>();

        static IEnumerable<T> Of<T>(OneCellServer server)
            where T : IMessage => server.Told<T>();
    }

    // Where there is one server for the whole place, as where one practises: it falls with everybody on it, and he is born in the next before any
    // of them is there. Whoever comes from the save may still have him where he was, many metres from his post, and is told that that one has gone.
    [Fact]
    public async Task WhoComesFromAFallenServerIsToldThatTheOldOneHasGone()
    {
        var saves = new MemorySaveStore();
        await using (var fell = New(AtTheCar, saves: saves))
        {
            await fell.UntilAsync(() => fell.Log.Contains("watch: born"));
            fell.Join(Outside);
            await fell.UntilAsync(() => fell.Saves.Any(s => s.Players.Length == 1) && fell.Told<Positions>().Any(p => p.Others.Any(o => o.State.ZCm > AtTheCar.FirstPost.ZCm + 100)));
            Assert.Empty(fell.Told<PlayerLeft>());
        }

        await using var next = New(AtTheCar, server: 2, owners: (1, 1), saves: saves);
        next.TakesOverFrom(1);
        await next.UntilAsync(() => next.Log.Contains("watch: born") && next.Log.Any(l => l.StartsWith("loads the save of cell server 1: ", StringComparison.Ordinal)));
        next.IsGiven();
        next.Send(PlayerState.Of(50, Outside, false, false, 0));
        await next.UntilAsync(() => next.Told<Positions>().Any(p => p.Others.Length == 1));

        Assert.Contains("took up 1 from the save", next.Log);
        Assert.Equal([Watch.Id], next.Told<PlayerLeft>().Select(l => l.PlayerId));
        var told = next.Told<IMessage>().ToList();
        Assert.True(told.FindIndex(m => m is PlayerLeft) < told.FindIndex(m => m is Rarely { PlayerId: Watch.Id }));
    }

    // As in fight-car: two meet, one shoots the other down, who stands up, and leaves. Without him the kinds of messages that must arrive come in the
    // order that they came in before anybody kept watch anywhere, the others are of the same kinds, and the log says the same. What is in a message,
    // how often each is sent, the load figures, the report and the saves are not compared here.
    [Fact]
    public async Task AWorldWithoutHimSendsWhatItSent()
    {
        await using var server = New(null);
        server.Join(Outside);
        server.Join(Inside, 2);
        server.Send(new Mark(2));
        await server.UntilAsync(() => server.Told<Effect>().Any(e => e.YourLock == 100));
        server.Send(new PressAbility(Burst, 1));
        await server.UntilAsync(() => server.Told<TrialNow>(2).Count == 4);
        server.Leave(2);
        await server.UntilAsync(() => server.Told<OutOfRange>().Count == 1);

        // What must arrive comes in this order; the load figures and what is made at certain turns come when they come.
        Assert.Equal("Welcome BackpackNow TrialNow Rarely Effect PressAnswer ShotsTold PlayerLeft OutOfRange", Kinds(1, reliable: true));
        Assert.Equal("Welcome BackpackNow TrialNow Rarely Effect ShotsTold PutBack", Kinds(2, reliable: true));
        Assert.Equal(["CoarseMarks", "Positions", "ThingsNear", "TracesNear"], Kinds(1, reliable: false).Split(' ').Order(StringComparer.Ordinal));
        Assert.Equal(["CoarseMarks", "Positions", "ThingsNear", "TracesNear"], Kinds(2, reliable: false).Split(' ').Order(StringComparer.Ordinal));
        Assert.Equal([2], server.Told<PlayerLeft>().Select(l => l.PlayerId));
        Assert.Equal([1, 2], server.Told<Rarely>().Concat(server.Told<Rarely>(2)).Select(r => r.PlayerId).Distinct().Order());
        Assert.Equal(
            [
                "client joined 1", "client joined 2", "fight: player 1 at player 2, Controlled Burst", "fight: player 2 falls", "trial: player 2 is down",
                "trial: player 2 stands up", "trial: all are whole", "client left 2",
            ],
            server.Log.Where(l => l.StartsWith("client", StringComparison.Ordinal) || l.StartsWith("fight", StringComparison.Ordinal) || l.StartsWith("trial", StringComparison.Ordinal) || l.StartsWith("watch", StringComparison.Ordinal))
                .Select(l => string.Join(',', l.Split(',').Take(l.StartsWith("fight", StringComparison.Ordinal) ? 2 : 1))));

        string Kinds(int player, bool reliable) =>
            string.Join(' ', server.ToPlayer(player).Where(e => !e.Gone && e.Reliable == reliable).Select(e => Codec.Decode(e.Payload).GetType().Name).Where(k => k != nameof(ServerFigures)).Distinct());
    }

    // Player 1 stands outside and is only looked at. Player 2 comes in when he has gone some steps, is marked, and shoots him down.
    private static async Task<OneCellServer> RunAsync()
    {
        await using var server = New(AtTheCar, ledgerTrial: true);
        server.Join(Outside);
        await server.UntilAsync(() => server.Told<Positions>().Any(p => p.Others.Any(o => o.State.ZCm > AtTheCar.FirstPost.ZCm + 100)));
        server.Join(Inside, 2);
        await server.UntilAsync(() => server.Told<Effect>(2).Any(e => e.WarnPercent > 0));
        server.Send(new Mark(Watch.Id), 2);

        // At less than half a lock, which his helmet does not warn him of yet, and enough to fell him at the least throw: he has pressed nothing by then.
        await server.UntilAsync(() => server.Told<Effect>(2).Any(e => e.YourLock >= 40));
        server.Send(new PressAbility(Burst, 1), 2);
        await server.UntilAsync(() => server.Log.Contains($"trial: player {Watch.Id} stands up"));
        await server.UntilAsync(() => server.Told<Positions>().Count >= 200);
        await server.UntilAsync(() => server.Told<Positions>().Count >= 300);
        return server;
    }

    private static OneCellServer New(WatchWorld? watch, int server = 1, (int West, int East)? owners = null, bool outpost = false, bool ledgerTrial = false, string? json = null, MemorySaveStore? saves = null)
    {
        json ??= Deadly;
        var isAtTheCar = watch != AtTheLine;
        var cell = new Cell(isAtTheCar ? Ground.SmallWorld : null)
        {
            Car = isAtTheCar,
            Outpost = outpost,
            Fight = new(FightFile.Parse(json), 20_261_231, json),
            Trial = new(new TrialRules(10, 14), place => place == Watch.Place - 1 && watch is not null ? watch.FirstPost : Outside),
            Watch = watch,
        };
        return new(saves ?? new MemorySaveStore(), new MemoryLedgerStore(), server, owners, keepsWorld: false, cell: cell, ledgerTrial: ledgerTrial, border: isAtTheCar ? -150_000 : LineXCm);
    }
}

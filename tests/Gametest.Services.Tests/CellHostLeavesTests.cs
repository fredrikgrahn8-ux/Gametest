using Gametest.CellServer;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;

namespace Gametest.Services.Tests;

/// <summary>
/// What the cell server does with a body whose window is gone (step E6): when it goes, what is said to whom and in what order, and
/// how a window that is back has it (<see cref="OneCellServer"/>). In the town a body goes at once; far out it stands for longer
/// than any of these tests.
/// </summary>
public class CellHostLeavesTests
{
    private const byte Chest = (byte)GearPlace.ChestPlate;
    private const byte Hand = (byte)GearPlace.Tool;

    // As far out, but on the other side of the border from the town.
    private static readonly State Beside = OneCellServer.FarOut with { ZCm = OneCellServer.FarOut.ZCm + 100 };
    private static readonly State BeyondTheBorder = new(-149_000, 2_000, 0);
    private static readonly State BeforeTheBorder = new(-151_500, 2_000, 0);

    private readonly MemorySaveStore saves = new();
    private readonly MemoryLedgerStore ledger = new();

    private static bool IsGone(OneCellServer server, int player = 1) => server.ToPlayer(player).Any(e => e.Gone);

    private static HandOver Wearing(int suit, int tool) =>
        new(1, OneCellServer.AtLocker, 40, Carried: [tool, suit], Places: [Hand, Chest]);

    private async Task<SavedRow> RowAsync() => Assert.Single(await saves.LoadPlayersAsync([1], CancellationToken.None));

    // Is saved, takes a step when nothing is saved any more, and goes. Gives where it stood then.
    private static async Task<State> GoesWhileTheDatabaseIsGoneAsync(OneCellServer server)
    {
        await ComesInAsync(server, OneCellServer.AtLocker);
        await server.PastASaveTurnAsync();
        server.WorldFallsSilent();
        await Task.Delay(CellHost.SaveFreshFor + TimeSpan.FromSeconds(0.5));
        var there = OneCellServer.AtLocker with { XCm = OneCellServer.AtLocker.XCm + 40 };
        server.Send(PlayerState.Of(50, there, false, false, 0));
        await Task.Delay(300);
        server.Leave();
        await server.UntilAsync(() => IsGone(server));
        return there;
    }

    // Comes in, and is in a save.
    private static async Task ComesInAsync(OneCellServer server, State at, int player = 1)
    {
        server.Join(at, player);
        await server.UntilAsync(() => server.Told<Welcome>(player).Count == 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ItGoesWhenItsLastSaveIsAnswered(bool keepsWorld)
    {
        await using var server = new OneCellServer(saves, ledger, keepsWorld: keepsWorld, logOut: true, silentTo: Subjects.SavingSave);
        await ComesInAsync(server, OneCellServer.AtLocker);
        await server.PastASaveTurnAsync();

        server.Leave();

        await server.UntilAsync(() => server.Log.Contains("client left 1"));
        await Task.Delay(1_500);
        Assert.False(IsGone(server));
        Assert.Empty(server.LeftTheWorld());
        var asked = server.Saves.Count(s => s.Players.Length == 1 && !Cell.SavesAt(s.Turn));
        Assert.InRange(asked, 2, 6);

        await server.AnswerHeldAsync(Subjects.SavingSave);

        await server.UntilAsync(() => IsGone(server));
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 0);
        await Task.Delay(500);
        Assert.Single(server.ToPlayer(), e => e.Gone);
        Assert.Equal((1, OneCellServer.AtLocker), (Assert.Single(server.LeftTheWorld()).PlayerId, server.LeftTheWorld()[0].Last!.Place));
        Assert.True(Codec.DecodeInternal<HandOver>(Assert.Single(await saves.LoadPlayersAsync([1], CancellationToken.None)).State).Away);
        Assert.DoesNotContain(server.Log, l => l.Contains("without its last save", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ItGoesAfterTenSecondsWithoutOne()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true, silentTo: Subjects.SavingSave);
        await ComesInAsync(server, OneCellServer.AtLocker);
        server.Leave();
        await server.UntilAsync(() => server.Log.Contains("client left 1"));

        await Task.Delay(8_500);
        Assert.False(IsGone(server));

        await server.UntilAsync(() => IsGone(server));
        Assert.Single(server.Log, "left without its last save: player 1");
        Assert.Single(server.LeftTheWorld());
    }

    // The database is gone, so the world module answers no report and nothing is saved: whoever goes meanwhile is saved as it went
    // once the database is back.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OneWhoGoesWhileTheDatabaseIsGoneIsSavedAsItWentWhenItIsBack(bool logOut)
    {
        await using var server = new OneCellServer(saves, ledger, logOut: logOut);
        var there = await GoesWhileTheDatabaseIsGoneAsync(server);
        Assert.Equal(OneCellServer.AtLocker, Codec.DecodeInternal<HandOver>((await RowAsync()).State).State);
        Assert.Equal(logOut, server.Log.Contains("left without its last save: player 1"));

        server.WorldAnswers();

        await server.UntilAsync(() => server.Saves.SelectMany(s => s.Players).Any(p => p.Player.State == there));
        await Task.Delay(1_500);
        var row = Codec.DecodeInternal<HandOver>((await RowAsync()).State);
        Assert.Equal((there, logOut), (row.State, row.Away));
        Assert.Single(server.Saves, s => s.Players.Any(p => p.Player.State == there));
    }

    // It is sent again as it was, in the turn it went in: one who has come in on another cell server since is not put back.
    [Fact]
    public async Task ASaveThatComesLateReplacesNothingNewer()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        var there = await GoesWhileTheDatabaseIsGoneAsync(server);
        await OneCellServer.SavedAsync(saves, 2, new HandOver(1, OneCellServer.FarOut, 40), turn: OneCellServer.Ago(0) + 5);

        server.WorldAnswers();

        await server.UntilAsync(() => server.Saves.SelectMany(s => s.Players).Any(p => p.Player.State == there));
        await Task.Delay(500);
        Assert.Equal((2, OneCellServer.FarOut), ((await RowAsync()).Server, Codec.DecodeInternal<HandOver>((await RowAsync()).State).State));
    }

    [Fact]
    public async Task WorldIsToldBeforeTheGateway()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        await ComesInAsync(server, OneCellServer.AtLocker);
        await ComesInAsync(server, OneCellServer.AtLocker, 2);
        server.Leave();
        await server.UntilAsync(() => IsGone(server) && server.Told<PlayerLeft>(2).Count == 1);

        var order = server.Order().ToList();
        var world = order.IndexOf(Subjects.WorldLeft);
        Assert.InRange(world, 0, order.IndexOf("gone") - 1);

        // And the last of its rows, from after its window was gone, is on its way before both can lead to a question about it.
        Assert.True(server.RowsBeforeGone()[^1].Away);
    }

    [Fact]
    public async Task NothingIsSentToOneWhoIsAway()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        await ComesInAsync(server, OneCellServer.FarOut);
        await ComesInAsync(server, Beside, 2);
        server.Send(PlayerState.Of(1, Beside, false, false, 0), 2);
        server.Leave();
        await server.UntilAsync(() => server.Log.Contains("client left 1"));
        await Task.Delay(200);
        var (told, other) = (server.ToPlayer().Count, server.ToPlayer(2).Count);

        await server.PastASaveTurnAsync();

        Assert.Equal(told, server.ToPlayer().Count);
        Assert.True(server.ToPlayer(2).Count > other + 5, "nothing was said to the other");
        Assert.DoesNotContain(server.Told<PlayerLeft>(2), l => l.PlayerId == 1);
        Assert.False(IsGone(server));
    }

    // It is welcomed to the body as it stands: first of all that is said to the new window, and with its number.
    [Fact]
    public async Task AWindowBackIsWelcomedToItsBody()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        await ComesInAsync(server, OneCellServer.FarOut);
        await ComesInAsync(server, Beside, 2);
        await server.UntilAsync(() => server.Told<Rarely>().Any(r => r.PlayerId == 2));
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Length > 0));
        var there = OneCellServer.FarOut with { XCm = OneCellServer.FarOut.XCm + 40 };
        server.Send(PlayerState.Of(50, there, false, false, 0));
        server.Leave();
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Any(p => p.Player.Away)));
        var before = server.ToPlayer().Count;
        var rows = server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).Count();

        server.Back(2);

        await server.UntilAsync(() => server.Told<Welcome>().Count == 2);
        await Task.Delay(1_500);
        var after = server.ToPlayer().Skip(before).ToList();
        var welcome = Assert.IsType<Welcome>(Codec.Decode(after[0].Payload));
        Assert.Equal((there, 2), (welcome.Place, after[0].Window));
        Assert.All(after.Skip(1), e => Assert.Equal(0, e.Window));
        Assert.Contains(after, e => Codec.Decode(e.Payload) is BackpackNow);

        // Who stands beside it was told the older window, and is told this one anew.
        Assert.Contains(after, e => Codec.Decode(e.Payload) is Rarely { PlayerId: 2 });

        // It is saved in that turn as one that is here, and its row, which is older than the body, is not asked for.
        Assert.False(server.Saves.SelectMany(s => s.Players).Last(p => p.Player.PlayerId == 1).Player.Away);
        Assert.Equal(rows, server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).Count());
        Assert.False(IsGone(server));
        Assert.Empty(server.LeftTheWorld());
        Assert.Single(server.Log, "client joined 1");
        Assert.Single(server.Log, "client back 1");
    }

    // The window opens in the very turn in which its body goes, and the player is in again before the next one: that window starts from
    // nothing, and what the one before it was told of the others is told anew.
    [Fact]
    public async Task OneThatIsInAgainWithinTheSameTurnIsToldOfTheOthersAnew()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        await ComesInAsync(server, OneCellServer.AtLocker);
        await ComesInAsync(server, OneCellServer.AtLocker, 2);
        await server.UntilAsync(() => server.Told<Rarely>().Any(r => r.PlayerId == 2));
        server.WhenGone = () => server.Join(OneCellServer.AtLocker, window: 2);

        server.Leave();

        await server.UntilAsync(() => server.Told<Welcome>().Count == 2);
        await Task.Delay(1_500);
        var anew = server.ToPlayer().SkipWhile(e => !e.Gone).Skip(1).Select(e => Codec.Decode(e.Payload)).ToList();
        Assert.IsType<Welcome>(anew[0]);
        Assert.Contains(anew, m => m is Rarely { PlayerId: 2 });
    }

    // The saving is silent, so the body waits for its last save when the window is back: the answers that come then let nobody go.
    [Fact]
    public async Task OneThatIsBackWhileItsLastSaveIsWaitedForStays()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true, silentTo: Subjects.SavingSave);
        await ComesInAsync(server, OneCellServer.AtLocker);
        server.Leave();
        await server.UntilAsync(() => server.Saves.Any(s => s.Players.Any(p => p.Player.Away)));
        server.Back(2);
        await server.UntilAsync(() => server.Told<Welcome>().Count == 2);

        await server.AnswerHeldAsync(Subjects.SavingSave);
        await server.PastASaveTurnAsync();

        Assert.False(IsGone(server));
        Assert.Equal([1], server.All<OwnedReport>(Subjects.WorldOwned).Last().Players);
    }

    [Fact]
    public async Task ABodyWithoutAWindowIsTakenUpFromTheSaveAndGoes()
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool), turn: OneCellServer.Ago(30));
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), logOut: true);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());

        server.TakesOverFrom(2);
        server.IsGiven(away: true);

        await server.UntilAsync(() => IsGone(server));
        Assert.Single(server.Log, "took up 1 from the save");
        Assert.Equal((1, OneCellServer.AtLocker), (Assert.Single(server.LeftTheWorld()).PlayerId, server.LeftTheWorld()[0].Last!.Place));
        Assert.Empty(server.Told<BackpackNow>());

        // It has on what the row says, in the one it leaves as well.
        var row = Codec.DecodeInternal<HandOver>(Assert.Single(await saves.LoadPlayersAsync([1], CancellationToken.None)).State);
        Assert.Equal(new byte[] { Hand, Chest }, row.Places);
    }

    // Its window is back before the body is taken up: it waits, and gets the body in the turn that it is there. So does one that took
    // the place of an older window which sat there when the server fell.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AWindowBackBeforeItsBodyIsTakenUpWaitsForIt(bool away)
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool), turn: OneCellServer.Ago(30));
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), logOut: true, silentTo: Subjects.SavingLoad);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());
        server.TakesOverFrom(2);
        server.IsGiven(away: away);
        server.Back(3);
        await Task.Delay(300);
        Assert.Empty(server.ToPlayer());

        await server.AnswerHeldAsync(Subjects.SavingLoad);

        await server.UntilAsync(() => server.Told<BackpackNow>().Any());
        Assert.Equal((OneCellServer.AtLocker, 3), (Assert.Single(server.Told<Welcome>()).Place, server.ToPlayer()[0].Window));
        await server.PastASaveTurnAsync();
        Assert.False(IsGone(server));
        Assert.Equal([1], server.All<OwnedReport>(Subjects.WorldOwned).Last().Players);
    }

    // Neither a save nor a shadow knows of it: it is said to be gone, and comes in again where it was last known to stand.
    [Fact]
    public async Task ABodyThatNobodyKnowsOfIsGivenUp()
    {
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), logOut: true);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());
        server.TakesOverFrom(2);
        server.IsGiven(away: true);
        server.Back(4);

        await server.UntilAsync(() => IsGone(server));

        Assert.Equal([(1, null)], server.LeftTheWorld());
        Assert.Equal(4, Assert.Single(server.ToPlayer()).Window);
        Assert.Single(server.Log, "no body was found of player 1");
    }

    // As when this server has begun again, and the gateway holds that the body is here.
    [Fact]
    public async Task AWindowBackOnNoBodyIsNotLeftOutside()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        server.Back(4);
        await Task.Delay(3_000);
        Assert.Empty(server.ToPlayer());

        await server.UntilAsync(() => IsGone(server));

        Assert.Equal(4, Assert.Single(server.ToPlayer()).Window);
    }

    // The gateway began again and has asked the world anew: there is one body, and it is this window's.
    [Fact]
    public async Task OneThatIsLetInWhileItsBodyStandsHasThatBody()
    {
        await using var server = new OneCellServer(saves, ledger, logOut: true);
        await ComesInAsync(server, OneCellServer.FarOut);
        server.Leave();
        await server.UntilAsync(() => server.Log.Contains("client left 1"));

        server.Join(OneCellServer.AtLocker, window: 1);

        await server.UntilAsync(() => server.Told<Welcome>().Count == 2);
        Assert.Equal(OneCellServer.FarOut, server.Told<Welcome>()[1].Place);
        Assert.Equal([1], server.All<OwnedReport>(Subjects.WorldOwned).Last().Players);
    }

    // It went over the border, and the word that its window is closed comes to the server it left. The next one falls before it has
    // taken it up, and nobody else has it. The word may come while the hand-over still waits for the world module.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LeftForSomeoneElsesPlayerKeepsTheirHandOver(bool isHeld)
    {
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), logOut: true);
        await ComesInAsync(server, BeforeTheBorder);
        server.Send(PlayerState.Of(1, BeforeTheBorder, false, false, 0));
        if (isHeld)
        {
            server.WorldFallsSilent();
        }

        for (var (x, turn) = (BeforeTheBorder.XCm, 2u); x <= BeyondTheBorder.XCm; (x, turn) = (x + 40, turn + 1))
        {
            server.TheOtherSpeaks();
            server.Send(PlayerState.Of(turn, BeforeTheBorder with { XCm = x }, false, false, 0));
            await Task.Delay(100);
            if (HasLeftTheReport())
            {
                break;
            }
        }

        await server.UntilAsync(HasLeftTheReport);
        if (!isHeld)
        {
            await server.UntilAsync(() => server.Log.Contains("handed over 1 to 2"));
        }

        server.Leave();
        await server.UntilAsync(() => server.Log.Contains("client left 1"));
        Assert.Equal(!isHeld, server.Log.Contains("handed over 1 to 2"));
        server.WorldAnswers();
        await server.UntilAsync(() => server.Log.Contains("handed over 1 to 2"));
        await Task.Delay(2_500);
        Assert.False(IsGone(server));
        Assert.Empty(server.LeftTheWorld());

        server.TakesOverFrom(2);

        await server.UntilAsync(() => server.Log.Contains("took back 1: cell server 2 fell"));
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 1);
        await server.UntilAsync(() => server.All<Route>(Subjects.GatewayRoute).Any());
        Assert.Single(server.All<Route>(Subjects.GatewayRoute));

        bool HasLeftTheReport() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 0;
    }

    // The neighbour had taken it up before it fell, and handed it on: the one that waited for it here lets it be.
    [Fact]
    public async Task ABodyThatIsElsewhereIsDroppedWithoutAWord()
    {
        await OneCellServer.SavedAsync(saves, 2, new HandOver(1, OneCellServer.FarOut, 40), turn: OneCellServer.Ago(30));
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), logOut: true);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());
        server.TakesOverFrom(2);
        server.IsGiven(away: true);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 1);

        server.IsElsewhere();

        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 0);
        await Task.Delay(300);
        Assert.Empty(server.ToPlayer());
        Assert.Empty(server.LeftTheWorld());
    }

    // And no window waits for it here any more: after five seconds the world would hear that a player who plays there has left.
    [Fact]
    public async Task AWindowThatWaitedForABodyThatIsElsewhereIsForgotten()
    {
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), logOut: true);
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Any());
        server.TakesOverFrom(2);
        server.IsGiven(away: true);
        server.Back(3);

        server.IsElsewhere();

        await Task.Delay(6_500);
        Assert.Empty(server.LeftTheWorld());
        Assert.Empty(server.ToPlayer());
    }

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    public async Task AReturnerWearsWhatWasWorn(bool keepsWorld, bool returns, bool wears)
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool));
        await using var server = new OneCellServer(saves, ledger, keepsWorld: keepsWorld, logOut: true);

        server.Join(default, reply: new JoinReply(1, OneCellServer.AtLocker, 1, Returns: returns));

        await server.UntilAsync(() => server.Told<BackpackNow>().Any(b => b.Carried.Length == 2));
        await Task.Delay(700);
        Assert.Equal(wears ? new byte[] { Hand, Chest } : [0, 0], server.Told<BackpackNow>()[^1].Places!);
        Assert.Equal(wears, server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers).Any());
    }

    // Its row has not come when it goes: what it wore is in that row, and nothing is written over it.
    [Fact]
    public async Task OneWhoseRowIsAwaitedGoesWithoutASave()
    {
        var (suit, tool) = await OneCellServer.FetchAsync(ledger);
        await OneCellServer.SavedAsync(saves, 2, Wearing(suit, tool));
        await using var server = new OneCellServer(saves, ledger, logOut: true, silentTo: Subjects.SavingLoadPlayers);
        await ComesInAsync(server, OneCellServer.AtLocker);

        server.Leave();

        await server.UntilAsync(() => IsGone(server));
        Assert.Single(server.Log, "left without its last save: player 1");
        Assert.DoesNotContain(server.Saves, s => s.Players.Length > 0);
    }

    // As before the rule: far out, with a saving that never answers, it is gone in the turn its window is.
    [Fact]
    public async Task WithoutTheRuleNothingIsSavedOrWaitedFor()
    {
        await using var server = new OneCellServer(saves, ledger, keepsWorld: false, silentTo: Subjects.SavingSave);
        server.Join(OneCellServer.FarOut, reply: new JoinReply(1, OneCellServer.FarOut, 1, Returns: true));
        await ComesInAsync(server, Beside, 2);
        await server.PastASaveTurnAsync();
        var at = server.Order().Count;

        server.Leave();

        await server.UntilAsync(() => IsGone(server) && server.Told<PlayerLeft>(2).Count == 1);
        Assert.Equal((1, OneCellServer.FarOut), (Assert.Single(server.LeftTheWorld()).PlayerId, server.LeftTheWorld()[0].Last!.Place));
        var after = server.Order().Skip(at).ToList();
        Assert.InRange(after.IndexOf(Subjects.WorldLeft), 0, after.IndexOf("gone") - 1);

        // The one beside it is told something in every turn, and was told nothing between the two: they are of one turn.
        var said = server.PublishedBefore("client left 1");
        var order = server.Order();
        Assert.InRange(server.Told<Positions>(2).Count, 3, int.MaxValue);
        Assert.DoesNotContain(Subjects.ToPlayer, order.Skip(said).TakeWhile(o => o != "gone"));
        Assert.All(server.Saves, s => Assert.True(Cell.SavesAt(s.Turn), "a save out of its turn"));
        Assert.Empty(server.All<LoadPlayersRequest>(Subjects.SavingLoadPlayers));
        Assert.Equal(["client joined 1", "client joined 2", "client left 1"], server.Log.Where(l => l.StartsWith("client", StringComparison.Ordinal)));
        Assert.DoesNotContain(server.Log, l => l.Contains("without its last save", StringComparison.Ordinal));
    }

    // Its own newer window pushed the older out: the body goes, and the gateway asks the world again. And one that was only expected
    // here goes in the same way.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WithoutTheRuleAWindowBackLetsTheBodyGo(bool isHere)
    {
        await using var server = new OneCellServer(saves, ledger, owners: (1, 2), keepsWorld: false);
        if (isHere)
        {
            await ComesInAsync(server, OneCellServer.FarOut with { XCm = BeforeTheBorder.XCm });
        }
        else
        {
            server.TakesOverFrom(2);
            server.IsGiven();
            await Task.Delay(200);
        }

        server.Back(2);

        await server.UntilAsync(() => IsGone(server));
        await server.UntilAsync(() => server.All<OwnedReport>(Subjects.WorldOwned).Last().Players.Length == 0);
        Assert.Equal((1, isHere), (Assert.Single(server.LeftTheWorld()).PlayerId, server.LeftTheWorld()[0].Last is not null));
        Assert.Equal(isHere ? 1 : 0, server.Told<Welcome>().Count);
    }
}

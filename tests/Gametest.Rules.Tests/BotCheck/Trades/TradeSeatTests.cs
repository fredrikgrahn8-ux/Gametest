using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.BotCheck.Trades;

// One bot's seat between its connection and its trade: what goes out, and what is written in the diary.
public class TradeSeatTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AnEveningIsWrittenWhenItBeginsAndWhenItEnds()
    {
        var seat = new Seated(new BotOptions(null, 2, 1500, null, Trade: "silo", Day: 3));
        seat.Step(1);
        Assert.Empty(seat.Written);

        seat.LetIn(at: 1);
        seat.Seat.Take(new BackpackNow([], 0, CellsWh: 250), T);
        seat.Step(2);

        var begun = new DiaryLine(3, 1, 7, "the silo's ore", Part.Taker, WorkWay.Safe, T + TimeSpan.FromSeconds(2), null, null, null, string.Empty, 0, 0, 0, 250, 250, 0, 0);
        Assert.Equal([begun], seat.Written);
        Assert.False(seat.Seat.IsOver);

        // The silo is empty, says the board, and it is at the board from the start.
        seat.Seat.Take(new OutpostNow(60, 20_000, 0, new OrderNow(0, 0, 0), SiloOre: 0), T);
        seat.Step(3);
        seat.Step(4);

        var ended = begun with { Ended = T + TimeSpan.FromSeconds(3), End = EndReason.SiloIsEmpty, Leg = Leg.Town, Detail = "the board says that there is no ore in the silo" };
        Assert.Equal([begun, ended], seat.Written);
        Assert.True(seat.Seat.IsOver);
        Assert.Equal(3, seat.Sent.OfType<PlayerState>().Count());
    }

    [Fact]
    public void ALostConnectionEndsTheEveningAndASecondWelcomeDoesNotBeginItAgain()
    {
        var seat = new Seated();
        seat.LetIn(at: 0);
        seat.Step(1);
        var sent = seat.Sent.Count;

        seat.Seat.Lose("Timeout");
        seat.LetIn(at: 2, player: 8);
        for (var second = 2; second < 60; second++)
        {
            seat.Step(second);
        }

        Assert.Equal(sent, seat.Sent.Count);
        Assert.Equal(2, seat.Written.Count);
        Assert.Equal(
            (7, EndReason.Lost, Leg.Town, "the connection was lost: Timeout"),
            (seat.Written[1].Player, seat.Written[1].End!.Value, seat.Written[1].Leg!.Value, seat.Written[1].Detail));
        Assert.True(seat.Seat.IsOver);
    }

    // It waits for the other then, so its line stays as it is, and the loss is said beside it.
    [Fact]
    public void OneThatLosesItsConnectionAfterItsEndingKeepsTheEndingAndSaysSo()
    {
        var seat = new Seated();
        seat.LetIn(at: 0);
        seat.Seat.Take(new OutpostNow(60, 20_000, 0, new OrderNow(0, 0, 0), SiloOre: 0), T);
        seat.Step(1);
        seat.Step(2);
        Assert.True(seat.Seat.IsOver);
        Assert.Empty(seat.Said);
        var sent = seat.Sent.Count;

        seat.Seat.Lose("Timeout");
        seat.Step(3);

        Assert.Equal(["bots: bot 1 lost its connection after its ending, SiloIsEmpty: Timeout"], seat.Said);
        Assert.Equal((2, sent), (seat.Written.Count, seat.Sent.Count));
    }

    [Fact]
    public void OneTheGatewayRefusesIsInTheDiaryWithItsWords()
    {
        var seat = new Seated();
        seat.Seat.Refuse("the world is full");
        seat.LetIn(at: 0);
        seat.Step(1);

        Assert.Empty(seat.Sent);
        Assert.Equal([null, EndReason.NotLetIn], seat.Written.Select(l => l.End));
        Assert.Equal((0, "the gateway refused it: the world is full"), (seat.Written[1].Player, seat.Written[1].Detail));
    }

    [Fact]
    public void OneThatIsNotLetInHasItsLinesAfterThirtySeconds()
    {
        var seat = new Seated();
        seat.Step(0);
        seat.Step(29.9);
        Assert.Empty(seat.Written);

        seat.Step(30);

        seat.LetIn(at: 31);
        seat.Step(31);
        Assert.Empty(seat.Sent);
        Assert.Equal([null, EndReason.NotLetIn], seat.Written.Select(l => l.End));
        Assert.All(seat.Written, l => Assert.Equal((0, T + TimeSpan.FromSeconds(30)), (l.Player, l.Began)));
    }

    [Fact]
    public void AtTheProgramsCeilingItIsOutOfTimeAndOneThatHasEndedStaysAsItIs()
    {
        var seat = new Seated();
        seat.LetIn(at: 0);
        seat.Step(1);

        seat.Seat.Stop(T + TimeSpan.FromSeconds(5), "the program was given 5 s");
        seat.Seat.Stop(T + TimeSpan.FromSeconds(6), "once more");

        Assert.Equal([null, EndReason.OutOfTime], seat.Written.Select(l => l.End));
        Assert.Equal("the program was given 5 s; 0 of 4 steps were done, and no press was answered", seat.Written[1].Detail);
    }

    [Fact]
    public void ItsCellsBeforeAreThoseItLeftTownWith()
    {
        var things = Locker.StockOf(7).Select(t => new ThingSeen(t.Id, 0, 0, CrateRecipeWire.Of(t.Recipe))).ToArray();
        var seat = new Seated(bot: 2);
        seat.LetIn(at: 0);
        seat.Seat.Take(new BackpackNow(things, 0, CellsWh: 250), T);
        for (var tenth = 0; tenth < 600; tenth++)
        {
            seat.Step(tenth / 10.0);
        }

        seat.Seat.Take(new BackpackNow(things, 0, CellsWh: 900), T + TimeSpan.FromSeconds(60));
        seat.Seat.Stop(T + TimeSpan.FromSeconds(60), "enough");

        Assert.Equal((Leg.Out, 250L, 900L), (seat.Written[1].Leg!.Value, seat.Written[1].WhBefore, seat.Written[1].WhAfter));
    }

    [Theory]
    [InlineData(2, 1, 1, Part.Taker)]
    [InlineData(2, 1, 2, Part.Helper)]
    [InlineData(2, 2, 1, Part.Helper)]
    [InlineData(2, 2, 2, Part.Taker)]
    [InlineData(1, 1, 1, Part.Taker)]
    [InlineData(1, 2, 1, Part.Taker)]
    public void TheFirstTakesTheOrderOnOddDaysAndTheSecondOnEvenAndOneAloneAlways(int count, int day, int bot, Part part)
    {
        var seat = new Seated(new BotOptions(null, count, 1500, null, Trade: "silo", Day: day), bot);
        seat.LetIn(at: 0);
        seat.Step(1);

        Assert.Equal((bot, part), (seat.Written[0].Bot, seat.Written[0].Part));
    }

    [Theory]
    [InlineData(1, null, 0)]
    [InlineData(7, null, 6)]
    [InlineData(8, null, 0)]
    [InlineData(28, null, 6)]
    [InlineData(4, "safe", 0)]
    [InlineData(1, "fast", 1)]
    public void TheHabitIsTheDaysUnlessOneIsAskedFor(int day, string? name, int evening) => Assert.Same(Habits.Week[evening], Habits.Of(day, name));

    [Fact]
    public void TheQuietHabitIsPlayedWhenAskedFor() => Assert.Same(Habits.Quiet, Habits.Of(1, "quiet"));

    // A seat whose wire and diary are lists.
    private sealed class Seated
    {
        public Seated(BotOptions? options = null, int bot = 1) => Seat = new TradeSeat(
            bot, options ?? new BotOptions(null, 2, 1500, null, Trade: "silo"), new TradeWire(Sent.Add, Sent.Add), Written.Add, Said.Add);

        public TradeSeat Seat { get; }

        public List<IMessage> Sent { get; } = [];

        public List<DiaryLine> Written { get; } = [];

        public List<string> Said { get; } = [];

        public void LetIn(double at, int player = 7) =>
            Seat.Take(new Welcome(player, 100, OutpostWorld.At(OutpostPlace.Board), "abc"), T + TimeSpan.FromSeconds(at));

        public void Step(double second) => Seat.Step(T + TimeSpan.FromSeconds(second));
    }
}

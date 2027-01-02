using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Outposts;

/// <summary>
/// The whole expedition on two cells and one ledger, turn by turn, on the real ground with the steps judged, under the
/// preset's own clock and weather: the order read and taken, two things chosen each, out in the rain, the silo opened
/// quietly enough, home loaded past the buoy after sunset, the order filled and the rest sold.
/// </summary>
public class ExpeditionTests
{
    private static readonly State Silo1 = new(Silo.XCm - 250, Silo.ZCm, 9_000);
    private static readonly State Silo2 = new(Silo.XCm + 250, Silo.ZCm, -9_000);

    [Fact]
    public void TwoGoOutAndComeHomePaidAndNothingIsLostOrDoubled()
    {
        var evening = new Evening();

        // 1. Read, and take the order. 2. Two things each.
        Assert.Equal(ToldWhat.OrderIsYours, evening.Press(1, (cell, by, turn) => cell.TryTakeOrder(1, by, turn)));
        evening.WalkBoth(OutpostWorld.At(OutpostPlace.Locker), FootSpeeds.WalkCmPerSecond);
        evening.Fetch(1, 1);
        evening.Fetch(1, 3);
        evening.Fetch(2, 2);
        evening.Fetch(2, 3);

        // 3. Out, straight past the buoy, in the rain: no one hears them.
        var out0 = evening.Minutes;
        evening.WalkBoth(Silo1, FootSpeeds.WalkCmPerSecond, Silo2);
        Assert.Empty(evening.Heard);
        Assert.InRange(evening.Minutes - out0, 2.5, 3.2);
        Assert.Equal((2, 2), (evening.ServerOf(1), evening.ServerOf(2)));

        // 4. The silo, all four steps the safe way, in as many hands as they take.
        var work0 = evening.Minutes;
        evening.OpenTheSilo(WorkWay.Safe);
        Assert.Equal((500, 500), (evening.Cell(1).OreOf(1), evening.Cell(2).OreOf(2)));
        Assert.InRange(evening.Minutes - work0, 4, 6);

        // They wait for the dark, as those who read the order for long do.
        evening.WaitUntil(DayClock.SunsetMs);

        // 5. Home the same way, loaded: slower, and heard.
        var home0 = evening.Minutes;
        var loaded = CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, Math.Max(evening.Cell(1).CarriedG(1), evening.Cell(2).CarriedG(2)));
        evening.WalkBoth(OutpostWorld.At(OutpostPlace.Board), loaded);
        Assert.Equal([1, 2], evening.Heard.Order());
        Assert.Contains(Buoy.Test.Id, evening.By);
        Assert.Equal(2, evening.By.Count(id => id >= BuoyLine.FirstId));
        Assert.InRange(evening.Minutes - home0, 2.8, 3.6);
        Assert.Equal((1, 1), (evening.ServerOf(1), evening.ServerOf(2)));

        // 6. Value: the taker's share goes to the order and the other fills it, and the rest goes to the buyer until her cells
        // are gone.
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(ToldWhat.Delivered, evening.Press(1, (cell, by, turn) => cell.TryDeliver(1, by, turn)));
        }

        Assert.Equal(ToldWhat.DeliveredFor, evening.Press(2, (cell, by, turn) => cell.TryDeliver(2, by, turn, 1)));
        evening.WalkBoth(OutpostWorld.At(OutpostPlace.Counter), loaded);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(ToldWhat.Sold, evening.Press(2, (cell, by, turn) => cell.TrySell(2, by, turn)));
        }

        Assert.Equal(ToldWhat.BuyerIsOut, evening.Press(2, (cell, by, turn) => cell.TrySell(2, by, turn)));
        evening.Run(30);

        var book = evening.World.Book;
        Assert.Equal((48_000L, 19_965L), (book.BalanceOf("player:1"), book.BalanceOf("player:2")));
        Assert.Equal((0L, 23L), (book.BalanceOf("player:1", "ore"), book.BalanceOf("player:2", "ore")));
        Assert.Equal((0, 23), (evening.Cell(1).OreOf(1), evening.Cell(2).OreOf(2)));
        Assert.Equal((600L, 377L), (book.BalanceOf("actor:foundry", "ore"), book.BalanceOf("actor:buyer", "ore")));
        evening.World.Holds();
        Assert.InRange(evening.Minutes, 12, 30);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(20)]
    public void HoweverLongTheyStayInTownTheyWalkOutInRainThatGivesOverAndMeetTheDuskOnTheWayHome(int minutes)
    {
        var evening = new Evening();
        evening.Run(minutes * 600);
        Assert.Equal(("17:10", Weather.Rain), (evening.Face, evening.Weather));

        evening.WalkBoth(OnTheWay(0.45), FootSpeeds.WalkCmPerSecond);
        Assert.Equal(Weather.Rain, evening.Weather);
        evening.WalkBoth(Silo1, FootSpeeds.WalkCmPerSecond, Silo2);
        Assert.Empty(evening.Heard);
        evening.OpenTheSilo(WorkWay.Safe);
        Assert.Equal(Weather.Clear, evening.Weather);

        var walk = CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, evening.Cell(1).CarriedG(1));
        evening.WalkBoth(OnTheWay(0.44), walk);
        Assert.InRange(string.CompareOrdinal(evening.Face, "18:00"), 0, int.MaxValue);
        evening.WalkBoth(OutpostWorld.At(OutpostPlace.Board), walk);
        Assert.NotEmpty(evening.Heard);
    }

    [Fact]
    public void CreepingThroughTheLineAfterSunsetIsNotHeardAndCostsAMinuteInAll()
    {
        var evening = Loaded(out var walk);
        var creep = CarriedLoad.SpeedCmPerSecond(FootSpeeds.CreepCmPerSecond, 20_000);

        // Round the valley buoy, to forty metres short of the line, through its gap at a creep, and on.
        evening.WalkBoth(new State(Buoy.Test.XCm, Buoy.Test.ZCm + 6_200, 0), walk);
        evening.WalkBoth(OnTheWay(0.44), walk);
        var before = evening.Minutes;
        evening.WalkBoth(OnTheWay(0.56), creep);
        Assert.InRange(evening.Minutes - before, 0.9, 1.4);
        evening.WalkBoth(OutpostWorld.At(OutpostPlace.Board), walk);

        Assert.Empty(evening.Heard);
    }

    [Fact]
    public void GoingRoundTheWholeLineAfterSunsetIsNotHeardAndCostsOverTwoMinutes()
    {
        var straight = Loaded(out var walk);
        var before = straight.Minutes;
        straight.WalkBoth(OutpostWorld.At(OutpostPlace.Board), walk);
        var straightTook = straight.Minutes - before;
        Assert.NotEmpty(straight.Heard);

        var round = Loaded(out _);
        before = round.Minutes;
        round.WalkBoth(new State(-117_000, 77_600, 0), walk);
        round.WalkBoth(OutpostWorld.At(OutpostPlace.Board), walk);

        Assert.Empty(round.Heard);
        Assert.InRange(round.Minutes - before - straightTook, 2.5, 3.5);
    }

    // A point on the straight way from the silo to the gate, by its share of the way.
    private static State OnTheWay(double share)
    {
        var gate = Outpost.Of(OutpostPlace.Gate);
        return new(Silo.XCm + (int)((gate.XCm - Silo.XCm) * share), Silo.ZCm + (int)((gate.ZCm - Silo.ZCm) * share), 0);
    }

    // Two at the silo after sunset with half of it each, and their walk with it.
    private static Evening Loaded(out int walk)
    {
        var evening = new Evening(at: Silo1);
        evening.WaitUntil(DayClock.SunsetMs);
        evening.GiveOre(500);
        walk = CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, 20_000);
        return evening;
    }

    // The two cell servers' cells, the ledger and the world's clock, turned one after another as the cell server does it.
    private sealed class Evening
    {
        private const long Start = 1_800_000_000_000;

        private readonly Preset preset = OutpostPresetTests.Load("expedition");
        private WorldClock clock;
        private readonly Dictionary<int, Cell> cells = [];
        private readonly Dictionary<int, int> serverOf = [];
        private readonly Dictionary<int, State> at = [];
        private readonly Dictionary<int, bool> works = [];
        private uint turn = 100;
        private byte way;

        public Evening(State? at = null)
        {
            clock = WorldClock.Start(preset.Clock, Start);
            foreach (var server in new[] { 1, 2 })
            {
                cells[server] = new Cell(Ground.SmallWorld) { Outpost = preset.Outpost, Silo = preset.Silo, TakesOre = preset.Silo, SideBySide = preset.Silo, TwoHands = preset.Silo, BuoyLine = preset.BuoyLine };
                cells[server].Tick(turn);
            }

            foreach (var player in new[] { 1, 2 })
            {
                var place = at ?? OutpostWorld.At(OutpostPlace.Board);
                foreach (var booking in OutpostBookings.StockLocker(player))
                {
                    World.Book.Book(OutpostWorld.ToTransfer(booking));
                }

                serverOf[player] = preset.Partition.OwnerOf(place.XCm, place.ZCm);
                cells[serverOf[player]].Join(player, place, "abc");
                this.at[player] = place;
                works[player] = false;
            }

            Run(30);
        }

        public OutpostWorld World { get; } = new();

        public HashSet<int> Heard { get; } = [];

        public HashSet<int> By { get; } = [];

        public double Minutes => (turn - 100) / 600.0;

        public string Face => DayClock.Face(clock.At(Now));

        public Weather Weather => clock.WeatherAt(Now);

        private long Now => Start + ((turn - 100) * 100L);

        public Cell Cell(int player) => cells[serverOf[player]];

        public int ServerOf(int player) => serverOf[player];

        public void Run(int turns)
        {
            for (var i = 0; i < turns; i++)
            {
                Turn();
            }
        }

        public void WaitUntil(uint dayMs)
        {
            while (clock.At(Now) < dayMs)
            {
                Turn();
            }
        }

        public void GiveOre(int ore)
        {
            foreach (var player in new[] { 1, 2 })
            {
                Assert.Equal(BookOutcome.Booked, World.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.StartOre(player, ore))));
            }

            Run(30);
            Assert.Equal(ore, Cell(1).OreOf(1));
        }

        public ToldWhat Press(int player, Func<Cell, BookedBy, uint, (BookRequest? Booking, Told? Told)> press)
        {
            var (booking, told) = press(Cell(player), OutpostWorld.By(serverOf[player]), turn);
            if (booking is not null)
            {
                told = Cell(player).SettleDeal(booking.Key, World.Book.Book(OutpostWorld.ToTransfer(booking)), turn)!.Value.Message;
            }

            Run(3);
            return (ToldWhat)told!.What;
        }

        public void Fetch(int player, int row)
        {
            var thing = Locker.StockOf(player)[row - 1].Id;
            var booking = Cell(player).TryMoveLocker(player, thing, true, turn).Booking!;
            Cell(player).Settle(booking.Key, World.Book.Book(OutpostWorld.ToTransfer(booking)), turn);
            Run(3);
            Assert.Contains(thing, Cell(player).CarriedBy(player));
        }

        // Both walk the shortest way to a place, past what is solid; every step of theirs is taken.
        public void WalkBoth(State to, int cmPerSecond, State? other = null)
        {
            var ways = new Dictionary<int, Queue<State>> { [1] = Way(at[1], to), [2] = Way(at[2], other ?? to) };
            while (ways.Values.Any(w => w.Count > 0))
            {
                foreach (var (player, way) in ways.Where(w => w.Value.Count > 0))
                {
                    at[player] = Step(at[player], way.Peek(), cmPerSecond / 5);
                    if (at[player] == way.Peek())
                    {
                        way.Dequeue();
                    }
                }

                Run(2);
            }

            Run(2);
        }

        public void OpenTheSilo(WorkWay chosen)
        {
            way = (byte)chosen;
            (works[1], works[2]) = (true, true);
            while (Cell(1).SiloSave()!.Done.Length < Silo.Steps.Count)
            {
                Assert.True(Minutes < 60, "the silo was never opened");
                Turn();
            }

            (works[1], works[2]) = (false, false);
            foreach (var player in new[] { 1, 2 })
            {
                var booking = Cell(player).TryFetchOre(player, OutpostWorld.By(serverOf[player]), turn, 500).Booking!;
                Assert.True(Cell(player).SettleFetch(booking.Key, World.Book.Book(OutpostWorld.ToTransfer(booking)), turn));
            }

            Run(30);
        }

        private static Queue<State> Way(State from, State to) =>
            new(FootWay.Between(from, to) ?? throw new InvalidOperationException($"no way from {from} to {to}"));

        private static State Step(State from, State to, int stepCm)
        {
            double dx = to.XCm - from.XCm, dz = to.ZCm - from.ZCm;
            var left = Math.Sqrt((dx * dx) + (dz * dz));
            return left <= stepCm ? to : new State(from.XCm + (int)(dx * stepCm / left), from.ZCm + (int)(dz * stepCm / left), 0);
        }

        private void Turn()
        {
            turn++;

            // A state every other turn, three client turns apart, so that the speed between two is the walker's own.
            foreach (var (player, state) in at.Where(_ => turn % 2 == 0))
            {
                Assert.Equal(UpdateResult.Updated, Cell(player).Update(player, PlayerState.Of(turn * 3 / 2, state, false, works[player], way), out _));
            }

            cells[1].SetShadows(2, [.. cells[2].CopiesFor(1)], turn);
            cells[2].SetShadows(1, [.. cells[1].CopiesFor(2)], turn);
            foreach (var (server, cell) in cells)
            {
                foreach (var (player, owner) in cell.Leavers(preset.Partition, server, turn))
                {
                    if (!cell.WaitsForThings(player, turn))
                    {
                        cells[owner].Adopt(cell.Release(player)!);
                        serverOf[player] = owner;
                    }
                }
            }

            clock = cells.Values.Any(c => c.SomeoneIsOut) ? clock.LetGo(Now) : clock;
            foreach (var (_, cell) in cells)
            {
                cell.Work(turn);
                cell.SetDay(clock, Now);
                foreach (var (player, message) in cell.Tick(turn))
                {
                    foreach (var notice in message.You!.Sensors!.Where(s => s.Channels != 0))
                    {
                        Heard.Add(player);
                        By.Add(notice.SensorId);
                    }
                }

                foreach (var loss in cell.OreLosses(turn))
                {
                    cell.SettleOre(loss.Key, World.Book.Book(OutpostWorld.ToTransfer(loss)));
                }

                cell.FinishMoves(turn);
                if (cell.AsksThings(turn))
                {
                    World.Tell(cell, turn);
                }
            }
        }
    }
}

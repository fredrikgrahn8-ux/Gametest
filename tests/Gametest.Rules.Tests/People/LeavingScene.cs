using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.People;

// Those who stand at the silo, in a world with the outpost, turned as the cell server turns them. Whoever has a window sends its
// state each turn; one whose window is closed sends none. The ledger answers in the same turn.
internal sealed class LeavingScene
{
    public const int Torch = 7;
    public const int Pack = 18;
    public const int Crate = 30;

    public static readonly State AtSilo = new(Silo.XCm - 200, Silo.ZCm, 0);
    public static readonly State Beside = new(Silo.XCm - 200, Silo.ZCm + 100, 0);

    private readonly OutpostWorld ledger = new();
    private readonly SortedDictionary<int, Window> windows = [];

    public LeavingScene(bool logOut = true, bool distress = false, uint turn = 100)
    {
        Turn = turn;
        Cell = new Cell
        {
            Outpost = true,
            Silo = true,
            SideBySide = true,
            TwoHands = true,
            TakesOre = true,
            Distress = distress,
            LogOut = logOut,
            GroundThings = [(Torch, AtSilo.XCm, AtSilo.ZCm, GearThings.CuttingTorch), (Pack, AtSilo.XCm, AtSilo.ZCm, CellThings.Pack), (Crate, Beside.XCm, Beside.ZCm, CrateRecipe.First)],
            Charges = [(Pack, 30)],
        };
        Cell.Tick(turn);
    }

    // Player 1 at the silo and player 2 beside it, each with a window.
    public static LeavingScene Two(bool logOut = true, bool distress = false)
    {
        var scene = new LeavingScene(logOut, distress);
        scene.Come(1, AtSilo);
        scene.Come(2, Beside);
        return scene;
    }

    public Cell Cell { get; }

    public uint Turn { get; private set; }

    // What the last turn said.
    public IReadOnlyList<(int PlayerId, WorldState Message)> Seen { get; private set; } = [];

    public IReadOnlyList<(int PlayerId, JobNow Message)> Jobs { get; private set; } = [];

    public IReadOnlyList<HandChange> Hands { get; private set; } = [];

    public static BookedBy By => OutpostWorld.By();

    public Window this[int player] => windows[player];

    public State Place(int player) => Cell.Members.Single(m => m.PlayerId == player).State;

    public Other Sees(int player, int whom) => Seen.Single(s => s.PlayerId == player).Message.Others.Single(o => o.PlayerId == whom);

    public Welcome Come(int player, State at, bool returns = false, Condition? condition = null)
    {
        var welcome = Cell.Join(player, at, "abc", condition: condition, returns: returns);
        Open(player);
        return welcome;
    }

    // A new window on a body that is here: it counts its turns and its presses from the start.
    public void Open(int player) => windows[player] = new Window(Turn) { At = Place(player) };

    public bool Close(int player)
    {
        windows.Remove(player);
        return Cell.WindowLeft(player);
    }

    public void Take(int player, int thing)
    {
        var action = Cell.TryPickUp(player, thing, Turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        Cell.Settle(action.Booking!.Key, BookOutcome.Booked, Turn);
    }

    public void RunTurn()
    {
        Turn++;
        foreach (var (player, window) in windows)
        {
            Cell.Update(player, PlayerState.Of(Turn - window.Since, window.At, window.Lamp, window.Works, (byte)window.Way, window.Press));
        }

        Jobs = Cell.Work(Turn);
        Hands = Cell.HandsChanged;
        Seen = Cell.Tick(Turn);
        Cell.DrawLamps(Turn);
        Cell.FinishMoves(Turn);
        foreach (var booking in Cell.Falls(By, Turn))
        {
            Cell.SettleDistress(booking.Key, ledger.Book.Book(OutpostWorld.ToTransfer(booking)), Turn);
        }

        if (Cell.HasDistress)
        {
            ledger.Tell(Cell, Turn);
        }
    }

    // Turns up to and with this one.
    public void RunTo(uint turn)
    {
        while (Turn < turn)
        {
            RunTurn();
        }
    }

    public void Run(uint turns) => RunTo(Turn + turns);

    // Runs to the turn before this one, in which nobody goes, and into it, in which the player does.
    public void GoesAt(uint turn, int player = 1)
    {
        while (Turn < turn - 1)
        {
            RunTurn();
            Assert.False(Cell.Leaving(Turn).Contains(player), $"player {player} goes at turn {Turn} already, not at {turn}");
        }

        RunTurn();
        Assert.Equal([player], Cell.Leaving(Turn));
    }

    public sealed class Window(uint since)
    {
        public uint Since { get; } = since;

        public State At { get; set; }

        public bool Lamp { get; set; }

        public bool Works { get; set; }

        public WorkWay Way { get; set; } = WorkWay.Fast;

        public int Press { get; set; }
    }
}

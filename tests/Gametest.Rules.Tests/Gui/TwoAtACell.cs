using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

/// <summary>
/// Two players at the silo of a real cell with all its rules, and the quiet screen of each, fed as a client is: by the
/// messages the cell sends it and nothing else. The first has the cutting torch in hand and a breaching tool in the
/// bag, the second a breaching tool in hand. Both want the fast way.
/// </summary>
internal sealed class TwoAtACell
{
    private const int Torch = 7;
    private const int Tool = 5;
    private const int SecondTool = 6;
    private const int TurnMs = 100;

    private readonly Cell cell;
    private readonly JobNow?[] jobs = new JobNow?[3];
    private readonly long[] jobAtMs = new long[3];
    private readonly long[] bagAtMs = new long[3];
    private readonly BackpackNow?[] bags = new BackpackNow?[3];
    private readonly bool[] holds = new bool[3];
    private uint turn;

    public TwoAtACell(SiloNumbers numbers)
    {
        cell = new Cell
        {
            Silo = true,
            Disturbs = true,
            SideBySide = true,
            TwoHands = true,
            TakesOre = true,
            SiloNumbers = numbers,
            GroundThings = [(Tool, At(1), Silo.ZCm, GearThings.TestTool), (Torch, At(1), Silo.ZCm, GearThings.CuttingTorch), (SecondTool, At(2), Silo.ZCm, GearThings.TestTool)],
        };
        cell.Join(1, new State(At(1), Silo.ZCm, 0), "abc");
        cell.Join(2, new State(At(2), Silo.ZCm, 0), "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        foreach (var (player, thing) in new[] { (1, Tool), (1, Torch), (2, SecondTool) })
        {
            Run(1);
            cell.Settle(cell.TryPickUp(player, thing, turn).Booking!.Key, BookOutcome.Booked, turn);
        }

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, turn));
        Assert.Equal(ThingRefusal.None, cell.TryPlace(2, SecondTool, (byte)GearPlace.Tool, turn));
        Run(40);
        (bags[1], bags[2]) = (cell.BackpackOf(1), cell.BackpackOf(2));
    }

    /// <summary>Whether a disturbance has come in any turn so far.</summary>
    public bool HasCounted { get; private set; }

    public void Hold(int player, bool held) => holds[player] = held;

    public void Run(int turns)
    {
        for (var i = 0; i < turns; i++)
        {
            turn++;
            foreach (var player in (int[])[1, 2])
            {
                cell.Update(player, PlayerState.Of(turn, new State(At(player), Silo.ZCm, 0), false, holds[player], (byte)WorkWay.Fast));
            }

            foreach (var (player, message) in cell.Work(turn))
            {
                (jobs[player], jobAtMs[player]) = (message, turn * TurnMs);
            }

            HasCounted |= cell.Disturbed.Count > 0;
            cell.Tick(turn);
            foreach (var (player, message) in cell.FinishMoves(turn))
            {
                (bags[player], bagAtMs[player]) = (message, turn * TurnMs);
            }
        }
    }

    public void UntilCounts(int player) => Until(() => jobs[player] is { DisturbancePhase: (byte)DisturbancePhase.Counting, DisturbanceElsewhere: false });

    public void UntilStep(int player, int step) => Until(() => JobText.StepOf(jobs[player]!) == step);

    /// <summary>Presses the first ability of the tool in hand.</summary>
    public void Answer(int player)
    {
        Assert.True(cell.TryUseAbility(player, player == 1 ? Torch : SecondTool, 1)!.Value.Answered);
        Run(1);
    }

    /// <summary>The first player swaps the torch for the tool.</summary>
    public void Swap(int player)
    {
        Assert.Equal(ThingRefusal.None, cell.TryPlace(player, Tool, (byte)GearPlace.Tool, turn));
        (bags[player], bagAtMs[player]) = (cell.BackpackOf(player), turn * TurnMs);
    }

    public SiloHere SiloOf(int player) => GuiMatch.StateOf(Sees(player)).Silo!;

    /// <summary>The card or the countdown on a player's screen.</summary>
    public GuiItem Doing(int player) => Screen(player).Single(i => i.Kind is GuiKind.Card or GuiKind.Countdown);

    public GuiItem Card(int player) => Screen(player).Single(i => i.Kind == GuiKind.Card);

    public string[] Steps(int player) => [.. Screen(player).Where(i => i.Kind == GuiKind.Steps).Select(i => $"{i.Title}: {string.Join(", ", i.Facts)}")];

    private static int At(int player) => Silo.XCm + (player == 1 ? -200 : 200);

    private IReadOnlyList<GuiItem> Screen(int player) => GuiNow.Of(GuiMatch.StateOf(Sees(player)), Learned.Nothing, false);

    private ClientSees Sees(int player)
    {
        var bag = bags[player]!;
        return new ClientSees
        {
            NowMs = turn * TurnMs,
            XCm = At(player),
            ZCm = Silo.ZCm,
            HasSilo = true,
            Job = jobs[player],
            JobAtMs = jobAtMs[player],
            WayWanted = WorkWay.Fast,
            Carried = [.. bag.Carried.Select((c, i) => new ThingCarried(c.Id, c.Recipe.ToRecipe(), (GearPlace)bag.Places![i]))],
            MovingId = bag.MovingThingId,
            MovingTo = (GearPlace)bag.MovingTo,
            MovingTurnsLeft = bag.MovingTurnsLeft,
            MovingAtMs = bagAtMs[player],
            Others = [new(3 - player, (byte)(3 - player), At(3 - player), Silo.ZCm, Perception.Seen)],
        };
    }

    private void Until(Func<bool> there)
    {
        for (var i = 0; !there(); i++)
        {
            Assert.True(i < 2000, "it never came");
            Run(1);
        }
    }
}

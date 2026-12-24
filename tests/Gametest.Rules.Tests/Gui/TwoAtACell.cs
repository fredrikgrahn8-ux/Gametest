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
    private readonly EKey?[] keys = new EKey?[3];
    private readonly bool[] keyIsDown = new bool[3];
    private readonly bool[] fingerWasDown = new bool[3];
    private readonly int[] presses = new int[3];
    private readonly NumberKeys numbers = new();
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

    /// <summary>
    /// The key E of a player, down or up from now on, read as a client reads it: once a turn, against what that player's
    /// own screen says. It decides whether work is held, and takes the tool out when the screen says that it does.
    /// </summary>
    public void Key(int player, bool down)
    {
        keys[player] ??= new EKey();
        keyIsDown[player] = down;
    }

    public void Run(int turns)
    {
        for (var i = 0; i < turns; i++)
        {
            ReadKeys();
            turn++;
            foreach (var player in (int[])[1, 2])
            {
                cell.Update(player, PlayerState.Of(turn, new State(At(player), Silo.ZCm, 0), false, holds[player], (byte)WorkWay.Fast, PressOf(player)));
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

    /// <summary>The key 1 of a player, as a client reads it: it answers, or it takes the tool out first.</summary>
    public void One(int player)
    {
        var pressed = numbers.Look(true, false, false, StateOf(player).Carried.Any(c => c.Place == GearPlace.Tool), Screen(player), turn * TurnMs);
        if (pressed.TakesOut)
        {
            Swap(player);
        }
        else if (pressed.Slot > 0)
        {
            var inHand = bags[player]!.Carried[Array.IndexOf(bags[player]!.Places!, (byte)GearPlace.Tool)].Id;
            Assert.True(cell.TryUseAbility(player, inHand, (byte)pressed.Slot)!.Value.Answered);
            Run(1);
        }
    }

    public EHeld HeldBy(int player) => keys[player]!.Held;

    public SiloHere SiloOf(int player) => StateOf(player).Silo!;

    /// <summary>The card or the countdown on a player's screen.</summary>
    public GuiItem Doing(int player) => Screen(player).Single(i => i.Kind is GuiKind.Card or GuiKind.Countdown);

    public GuiItem Card(int player) => Screen(player).Single(i => i.Kind == GuiKind.Card);

    public string[] Steps(int player) => [.. Screen(player).Where(i => i.Kind == GuiKind.Steps).Select(i => $"{i.Title}: {string.Join(", ", i.Facts)}")];

    private void ReadKeys()
    {
        foreach (var player in (int[])[1, 2])
        {
            if (keys[player] is not { } key)
            {
                continue;
            }

            var does = key.Look(keyIsDown[player], Screen(player), StateOf(player), turn * TurnMs);
            holds[player] = key.Works;
            if (does == GuiDo.TakeOut)
            {
                Swap(player);
            }
        }
    }

    // The number of the press, as a client counts it (WorkHold.Presses): the finger, and not the work that it holds.
    private int PressOf(int player)
    {
        var fingerIsDown = keys[player] is null ? holds[player] : keyIsDown[player];
        presses[player] += fingerIsDown && !fingerWasDown[player] ? 1 : 0;
        fingerWasDown[player] = fingerIsDown;
        return presses[player];
    }

    private static int At(int player) => Silo.XCm + (player == 1 ? -200 : 200);

    private IReadOnlyList<GuiItem> Screen(int player) => GuiNow.Of(StateOf(player), Learned.Nothing, false);

    private GuiState StateOf(int player) => GuiMatch.StateOf(Sees(player));

    private ClientSees Sees(int player)
    {
        var bag = bags[player]!;
        return new ClientSees
        {
            NowMs = turn * TurnMs,
            WorldAtMs = turn * TurnMs,
            E = keys[player]?.Held ?? EHeld.No,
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

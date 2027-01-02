using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

/// <summary>
/// Every sentence with its condition: shown.txt has the exact text of each case, for one who is new, once it is known,
/// and with Alt. A changed word is a change in that file. When the test is red it writes what is shown now beside the
/// test's own files and says where; read it, and copy it over the old one if it is right.
/// </summary>
public class GuiTableTests
{
    private static readonly Carried Tool = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried Torch = new(GearThings.CuttingTorch, GearPlace.None);
    private static readonly Carried Suit = new(GearThings.TestSuit, GearPlace.None);
    private static readonly Carried Pack = new(CellThings.Pack, GearPlace.None, 500);

    // Sixteen crates of 96 g: every slot of a bag is taken.
    private static readonly Carried[] Sixteen = [.. Enumerable.Repeat(new Carried(new CrateRecipe(100, 100, 100, 6, 300, 1), GearPlace.None), 16)];

    // Full to its last kilogram, so that the torch in hand, which weighs more than the tool, has no room in it.
    private static readonly GuiState Full = new()
    {
        Carried = [Torch with { Place = GearPlace.Tool }, Tool, Suit],
        ChosenSlot = 0,
        Ore = Backpack.RoomForOre([Packed.Of(GearThings.TestTool), Packed.Of(GearThings.TestSuit)], 0),
    };

    // What the lift gives beside both tools: 30.0 kg in four slots.
    private static readonly GuiState BesideBothTools = new() { BagOpen = true, Carried = [Tool, Torch], Ore = 475, ChosenSlot = 1 };

    private static readonly Carried ToolInHand = Tool with { Place = GearPlace.Tool };
    private static readonly Carried TorchInHand = Torch with { Place = GearPlace.Tool };

    [Fact]
    public void WhatIsShownIsWordForWordInTheFile()
    {
        var shown = string.Join('\n', Cases().Select(c => Told(c.Name, c.State))) + '\n';
        var written = ClientProject.RepoFile("tests", "Gametest.Rules.Tests", "Gui", "shown.txt").ReplaceLineEndings("\n");
        if (shown == written)
        {
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "shown-now.txt");
        File.WriteAllText(path, shown);
        var (now, then) = (shown.Split('\n'), written.Split('\n'));
        var first = Enumerable.Range(0, Math.Max(now.Length, then.Length)).First(i => now.ElementAtOrDefault(i) != then.ElementAtOrDefault(i));
        Assert.Fail($"Line {first + 1} of shown.txt is\n{then.ElementAtOrDefault(first)}\nand the screen says\n{now.ElementAtOrDefault(first)}\nAll of it is in {path}");
    }

    // The scenes are made by hand, and Take all and why the rest stays by the match: in them it is as the match would have it, but where something is on its way.
    [Fact]
    public void TakeAllIsInTheScenesWhereSomethingWouldMove()
    {
        var open = Cases().Where(c => c.State is { BagOpen: true, Beside: not null } && !c.Name.EndsWith("is on its way", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(open);
        Assert.All(open, c => Assert.True(c.State.Beside!.TakesAll == (Moves(c.State) && !IsInHand(c.State)), c.Name));
        Assert.All(open, c => Assert.True(c.State.Beside!.Stays != RestStays.None == (!Moves(c.State) && c.State.Beside.Slots.Count > 0), c.Name));
        Assert.Contains(open, c => IsInHand(c.State));

        static bool Moves(GuiState state) => state.Beside!.Slots.Any(s => GoesOver(state, s.Index));

        // While a number is asked for or a part hangs the button is away.
        static bool IsInHand(GuiState state) => state.Asks is not null || state.Hangs is not null;
    }

    private static bool GoesOver(GuiState state, int spot) =>
        GuiNow.EDoes(GuiNow.Of(state with { ChosenSlot = spot, HeldSlot = null, ThrowsAway = null, Asks = null, Hangs = null }, Learned.Nothing, false)) == GuiDo.Cross;

    internal static IEnumerable<(string Name, GuiState State)> Cases()
    {
        foreach (var (scene, i) in GuiStates.All.Select((s, i) => (s, i)))
        {
            yield return (string.Create(CultureInfo.InvariantCulture, $"{i + 1}. {scene.Name}"), scene.State);
        }

        foreach (var (step, i) in Silo.Steps.Select((s, i) => (s, i)))
        {
            foreach (var way in WorkWays.Shown)
            {
                yield return ($"{step.Name}, {WorkWays.Name(way)}, the right tool in hand", new() { Silo = At(i, way), Carried = [RightTool(i)] });
            }
        }

        foreach (var (i, name) in new[] { (0, "casing"), (1, "lock") })
        {
            var at = At(i, WorkWay.Fast);
            var other = i == 0 ? ToolInHand : TorchInHand;
            var right = RightTool(i) with { Place = GearPlace.None };
            yield return ($"the {name}, its tool not packed", new() { Silo = at });
            yield return ($"the {name}, its tool in the bag and empty hands", new() { Silo = at, Carried = [right] });
            yield return ($"the {name}, its tool in the bag and the other in hand", new() { Silo = at, Carried = [other, right] });
            yield return ($"the {name}, its disturbance answered", new() { Silo = at with { Phase = DisturbancePhase.Answered } });
            yield return ($"the {name}, its disturbance gone off", new() { Silo = at with { Phase = DisturbancePhase.WentOff } });
        }

        // Only the torch in hand can want for room: it is the heavier tool of the two.
        yield return ("the lock, its tool in a bag too full for a swap", Full with { Silo = At(1, WorkWay.Fast) });
        yield return ("the lock counts: tool in a bag too full for a swap", Full with { Countdown = new(DisturbanceKind.LockCountdown, 8) });
        var fastLock = At(1, WorkWay.Fast);
        yield return ("the lock that breaks (#120), its tool in hand", new() { Silo = fastLock with { BreaksLock = true }, Carried = [ToolInHand] });
        yield return ("the lock that breaks (#120), its tool not packed", new() { Silo = fastLock with { BreaksLock = true } });
        yield return ("the lock that breaks (#120), its tool not packed, working", new() { Silo = fastLock with { BreaksLock = true, Working = true, SecondsDone = 9 } });
        yield return ("the lock that breaks (#120), its tool not packed, begun by someone else", new() { Silo = fastLock with { BreaksLock = true, BegunByOther = true, SecondsDone = 9 } });
        foreach (var way in WorkWays.Shown)
        {
            yield return ($"the lift for two (#120), {WorkWays.Name(way)}", new() { Silo = At(3, way) with { NeedsTwo = true } });
        }

        yield return ("the lift, working", new() { Silo = At(3, WorkWay.Fast) with { Working = true, SecondsDone = 5 } });
        yield return ("let go half way", new() { Silo = At(2, WorkWay.Fast) with { SecondsDone = 9 } });
        yield return ("begun by someone else", new() { Silo = At(2, WorkWay.Fast) with { BegunByOther = true, SecondsDone = 9 } });
        yield return ("someone else is working", new() { Silo = fastLock with { Pause = JobPause.OtherHand } });
        yield return ("walking with E held", new() { Silo = At(2, WorkWay.Fast) with { Pause = JobPause.NotStill } });
        yield return ("too far away with E held", new() { Silo = At(2, WorkWay.Fast) with { Pause = JobPause.OutOfReach } });
        yield return ("busy hands with E held", new() { Silo = At(2, WorkWay.Fast) with { Pause = JobPause.HandsBusy } });
        yield return ("the silo is open", new() { Silo = At(Silo.Steps.Count, WorkWay.Fast) });

        foreach (var (kind, name) in new[] { (DisturbanceKind.CasingBinds, "the casing jams"), (DisturbanceKind.LockCountdown, "the lock counts") })
        {
            var i = kind == DisturbanceKind.CasingBinds ? 0 : 1;
            var counts = new GuiState { Countdown = new(kind, 8), Silo = At(i, WorkWay.Fast) with { Working = true, SecondsDone = 15 } };
            var other = i == 0 ? ToolInHand : TorchInHand;
            var right = RightTool(i) with { Place = GearPlace.None };
            var comes = CellThings.KindOf(right.Recipe);
            yield return ($"{name}: tool in hand", counts with { Carried = [RightTool(i)] });
            yield return ($"{name}: tool in the bag, empty hands", counts with { Carried = [right] });
            yield return ($"{name}: tool in the bag, the other in hand", counts with { Carried = [other, right] });
            yield return ($"{name}: tool on its way, a swap", counts with { Carried = [other, right], Coming = new(comes, 3) { Swaps = true } });
            yield return ($"{name}: tool on its way to an empty hand", counts with { Carried = [right], Coming = new(comes, 2) });
            yield return ($"{name}: a suit on its way, tool in the bag", counts with { Carried = [right, Suit], Coming = new(ThingKind.Suit, 7) { To = GearPlace.ChestPlate } });
            yield return ($"{name}: tool not packed", counts);
            yield return ($"{name}: tool not packed, someone else works", counts with { Silo = At(i, WorkWay.Fast) with { Pause = JobPause.OtherHand } });
        }

        // With a comrade at the silo no words promise that it waits for one who lets go.
        var near = new GuiState { Countdown = new(DisturbanceKind.LockCountdown, 8), Silo = At(1, WorkWay.Fast) with { Working = true, SecondsDone = 17, Party = new(0b001, 0b100, true) } };
        var letGo = near with { Silo = near.Silo! with { Working = false } };
        yield return ("the lock counts, a comrade near: tool in hand", near with { Carried = [ToolInHand] });
        yield return ("the lock counts, a comrade near: tool in the bag, empty hands", near with { Carried = [Tool] });
        yield return ("the lock counts, a comrade near: tool in the bag, the other in hand", near with { Carried = [TorchInHand, Tool] });
        yield return ("the lock counts, a comrade near: tool on its way, a swap", near with { Carried = [TorchInHand, Tool], Coming = new(ThingKind.Tool, 3) { Swaps = true } });
        yield return ("the lock counts, a comrade near: tool on its way to an empty hand", near with { Carried = [Tool], Coming = new(ThingKind.Tool, 2) });
        yield return ("the lock counts, a comrade near: E let go, tool in hand", letGo with { Carried = [ToolInHand] });
        yield return ("the lock counts, a comrade near: E let go, tool in the bag", letGo with { Carried = [Tool] });
        yield return ("the lock counts: no time to take the tool out", near with { Countdown = new(DisturbanceKind.LockCountdown, 2), Carried = [Tool] });
        yield return ("the lock is worked with a comrade near", new() { Silo = near.Silo! with { SecondsDone = 9 }, Carried = [ToolInHand] });
        yield return ("the other window has the keys, and no key hands them over", new() { KeysElsewhere = true, CanHandOver = false });

        yield return ("a swap", new() { Carried = [TorchInHand, Tool], Coming = new(ThingKind.Tool, 3) { Swaps = true } });
        yield return ("a tool to an empty hand", new() { Carried = [Tool], Coming = new(ThingKind.Tool, 3) });
        yield return ("a tool into the bag", new() { Carried = [ToolInHand], Coming = new(ThingKind.Tool, 3) { To = GearPlace.None } });
        yield return ("a suit on", new() { Carried = [Suit], Coming = new(ThingKind.Suit, 9) { To = GearPlace.ChestPlate } });

        foreach (var recipe in new[] { CrateRecipe.First, CellThings.Pack, CellThings.Cassette, GearThings.TestTool, GearThings.CuttingTorch, GearThings.TestSuit })
        {
            yield return ($"a {CrateLook.Name(CellThings.KindOf(recipe))} on the ground", new() { Thing = recipe });
        }

        yield return ("a thing with no slot left in the bag", new() { Thing = CrateRecipe.First, Carried = Sixteen });
        yield return ("a thing too heavy for the bag", new() { Thing = CrateRecipe.Heavy, Carried = [Torch] });
        yield return ("a thing too heavy beside the ore, and nothing to put down", new() { Thing = CellThings.Cassette, Ore = 500 });
        yield return ("a thing too heavy for an empty bag", new() { Thing = new CrateRecipe(1000, 1000, 1000, 30, 300, 1) });
        yield return ("a thing too heavy for any bag, and something in it", new() { Thing = new CrateRecipe(1000, 1000, 1000, 30, 300, 1), Carried = [Torch] });
        yield return ("a comrade at the lock without its tool", new() { Comrade = new(2, ThingKind.Tool) });
        yield return ("a comrade at the casing without the torch", new() { Comrade = new(2, ThingKind.Torch), Silo = At(1, WorkWay.Safe) with { Pause = JobPause.OtherHand } });

        foreach (var (by, how) in new[] { (Channels.Heat, "sees"), (Channels.Sound, "hears"), (Channels.Vibration, "feels") })
        {
            yield return ($"a buoy {how} you", new() { Notice = new(NoticedBy.Buoy, 1, by, GuiSide.Left) });
            yield return ($"a buoy {how} you at work", new() { Notice = new(NoticedBy.Buoy, 1, by, GuiSide.Left), Silo = At(2, WorkWay.Fast) with { Working = true } });
        }

        yield return ("a buoy hears you at quiet work", new() { Notice = new(NoticedBy.Buoy, 2, Channels.Sound, GuiSide.Behind), Silo = At(2, WorkWay.Quiet) with { Working = true } });
        yield return ("a player sees you", new() { Notice = new(NoticedBy.Player, 2, Channels.Light, GuiSide.Ahead) });
        yield return ("a player hears you", new() { Notice = new(NoticedBy.Player, 2, Channels.Sound, GuiSide.Right) });

        yield return ("the alarm sounds", new() { AlarmSounds = true });
        yield return ("the alarm sounds, and a buoy hears you", new() { AlarmSounds = true, Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right) });
        yield return ("the alarm sounds, and a player hears you at work", new() { AlarmSounds = true, Notice = new(NoticedBy.Player, 2, Channels.Sound, GuiSide.Right), Silo = At(2, WorkWay.Fast) with { Working = true } });
        yield return ("the casing at night", new() { Silo = At(0, WorkWay.Fast), Carried = [TorchInHand], Conditions = Conditions.Of(true, Weather.Clear) });
        yield return ("the lift in rain", new() { Silo = At(3, WorkWay.Fast), Conditions = Conditions.Of(false, Weather.Rain) });
        yield return ("the lock counts, with E let go", new() { Countdown = new(DisturbanceKind.LockCountdown, 8), Silo = At(1, WorkWay.Fast) with { SecondsDone = 17 }, Carried = [ToolInHand] });
        yield return ("the lock counts, with E let go and the tool in the bag", new() { Countdown = new(DisturbanceKind.LockCountdown, 8), Silo = At(1, WorkWay.Fast) with { SecondsDone = 17 }, Carried = [Tool] });

        foreach (var more in TwoAtTheSilo().Concat(TheRepair()).Concat(OfTheMoment()).Concat(OfTheTown()))
        {
            yield return more;
        }

        yield return ("X: the walk is chosen", new() { Walks = true, PaceChanged = true });
        yield return ("X: the jog is chosen", new() { Walks = false, PaceChanged = true });
        yield return ("the walk is chosen, and Alt", new() { Walks = true, OtherKeys = GuiMatch.OtherKeys });

        yield return ("the breaching tool at rest", new() { InHand = GuiWords.AbilitiesOf(ThingKind.Tool) });
        yield return ("the breaching tool just taken out", new() { InHand = GuiWords.AbilitiesOf(ThingKind.Tool), InHandChanged = true });
        yield return ("the cutting torch at rest", new() { InHand = GuiWords.AbilitiesOf(ThingKind.Torch) });

        yield return ("the bag, empty", new() { BagOpen = true });
        yield return ("the bag, a cell pack chosen", new() { BagOpen = true, Carried = [Pack], ChosenSlot = 0 });
        yield return ("the bag, seven cell packs, the full pile chosen", new() { BagOpen = true, Carried = [.. Enumerable.Repeat(Pack, 7)], ChosenSlot = 0 });
        yield return ("the bag, both tools and the ore that fits, the torch chosen", BesideBothTools);
        yield return ("the bag, both tools and the ore that fits, the ore chosen", BesideBothTools with { ChosenSlot = 3 });
        yield return ("the bag, more in it than there are slots", new() { BagOpen = true, Carried = [Torch, .. Sixteen], Ore = 60, ChosenSlot = 0 });
        yield return ("the bag, a suit chosen", new() { BagOpen = true, Carried = [Suit], ChosenSlot = 0 });
        yield return ("the bag, a suit chosen and one worn", new() { BagOpen = true, Carried = [Suit with { Place = GearPlace.ChestPlate }, Suit], ChosenSlot = 0 });
        yield return ("the bag, a tool chosen and empty hands", new() { BagOpen = true, Carried = [Tool], ChosenSlot = 0 });
        yield return ("the bag, too full for a swap", Full with { BagOpen = true });
        yield return ("the bag, a tool on its way", new() { BagOpen = true, Carried = [Tool, Torch], ChosenSlot = 0, Coming = new(ThingKind.Tool, 2) });
        yield return ("the bag, a tool on its way and the other chosen", new() { BagOpen = true, Carried = [Tool, Torch], ChosenSlot = 1, Coming = new(ThingKind.Tool, 2) });

        foreach (var more in BesideTheBag())
        {
            yield return more;
        }

        var all = new GuiState
        {
            InHand = GuiWords.AbilitiesOf(ThingKind.Tool),
            Carried = [ToolInHand, Torch],
            ChosenSlot = 0,
            Silo = fastLock with { Working = true, SecondsDone = 17 },
            Countdown = new(DisturbanceKind.LockCountdown, 8),
            Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right),
            Target = new(2, 72),
        };
        yield return ("everything at once", all);
        yield return ("everything at once, the bag open", all with { BagOpen = true });
        yield return ("everything at once, the bag open and the tool in it", all with { BagOpen = true, Carried = [TorchInHand, Tool, Torch], ChosenSlot = 1 });

        foreach (var scene in GuiStates.InAFight)
        {
            yield return (scene.Name, scene.State);
        }

        foreach (var scene in GuiStates.AfterAClick)
        {
            yield return (scene.Name, scene.State);
        }
    }

    // The silo open beside the bag, and what is thrown away.
    private static IEnumerable<(string Name, GuiState State)> BesideTheBag()
    {
        foreach (var scene in GuiStates.BesideTheBag)
        {
            yield return ($"the box: {scene.Name}", scene.State);
        }

        var open = GuiStates.BesideTheBag[0].State;
        var full = open with { Ore = 325, Beside = open.Beside! with { TakesAll = false, Stays = RestStays.TooHeavy } };
        yield return ("the box: ore that is too heavy", full);
        yield return ("the box: ore that fits in part", open with { Ore = 315 });
        yield return ("the box: a thing in it chosen", open with { ChosenSlot = Spots.BoxFirst - 1 });
        yield return ("the box: a thing in it that is too heavy", full with { ChosenSlot = Spots.BoxFirst - 1 });
        yield return ("the box: a thing in it, and no free slot in the bag", open with { Carried = Sixteen, Ore = 0, ChosenSlot = Spots.BoxFirst - 1, Beside = open.Beside! with { TakesAll = false, Stays = RestStays.NoSlot } });
        yield return ("the box: a thing in it chosen, and two of your own go along", open with { ChosenSlot = Spots.BoxFirst - 1, Beside = open.Beside! with { Slots = [.. open.Beside.Slots.Select(s => s with { GoAlong = s.Recipe is null ? null : 0 })] } });
        yield return ("the box: the pile of packs in it chosen", open with { ChosenSlot = Spots.BoxFirst - 2 });
        yield return ("the box: ore in the bag chosen", open with { ChosenSlot = 2 });
        yield return ("the box: a pile of packs in the bag chosen", open with { Carried = [.. Enumerable.Repeat(Pack, 5)], Ore = 0, ChosenSlot = 0 });
        yield return ("the box: no free slot in it for the tool", open with { Carried = [Tool], Ore = 0, ChosenSlot = 0, Beside = new(BesideKind.Silo, [.. Enumerable.Range(1, 15).Select(i => new BagSlotHere(Spots.BoxFirst - i, GearThings.CuttingTorch, 1, 0))]) { TakesAll = true } });
        yield return ("the box: a tool on its way to the hand", open with { Carried = [Tool], ChosenSlot = 0, Coming = new(ThingKind.Tool, 2) });
        yield return ("the box: too heavy, and only two go along", full with { Beside = full.Beside! with { Stays = RestStays.TooHeavy | RestStays.Along } });
        yield return ("the box: what was asked for is on its way", open with { Beside = open.Beside! with { TakesAll = false } });
        yield return ("the box: a thing in it held", open with { HeldSlot = Spots.BoxFirst });
        yield return ("a part: how many of a pile in the bag", open with { Carried = [.. Enumerable.Repeat(Pack, 5)], Ore = 0, ChosenSlot = 0, Asks = new(0, 5, "3"), Beside = open.Beside! with { TakesAll = false } });
        yield return ("a part: 0 is no number", open with { ChosenSlot = Spots.BoxFirst, Asks = new(Spots.BoxFirst, 25, "0"), Beside = open.Beside! with { TakesAll = false } });
        yield return ("a part: two of a pile hang, out of the bag", open with { Carried = [.. Enumerable.Repeat(Pack, 5)], Ore = 0, ChosenSlot = 0, Hangs = (0, 2), Beside = open.Beside! with { TakesAll = false } });
        yield return ("a thing held, the silo shut", new() { BagOpen = true, Carried = [Tool], ChosenSlot = 0, HeldSlot = 0 });
        yield return ("throw it away: a tool", new() { BagOpen = true, Carried = [Tool], ChosenSlot = 0, ThrowsAway = new(0, GearThings.TestTool, 1, 0) });
        yield return ("throw it away: a pile of cell packs", new() { BagOpen = true, Carried = [.. Enumerable.Repeat(Pack, 5)], ChosenSlot = 0, ThrowsAway = new(0, CellThings.Pack, 5, 500) { AllWh = 2_500 } });
        yield return ("throw it away: ore", new() { BagOpen = true, Ore = 75, ChosenSlot = 0, ThrowsAway = new(0, null, 75, 0) });
    }

    // As the match gives them: who does which step is told there, and in what is above it is not.
    private static IEnumerable<(string Name, GuiState State)> TwoAtTheSilo()
    {
        var casing = At(0, WorkWay.Safe) with { Party = new(0, 0, true) };
        var tank = At(2, WorkWay.Safe) with { Party = new(0b001, 0b010, true) };
        var lift = At(3, WorkWay.Fast) with { NeedsTwo = true, Party = new(0b111, 0, true) };
        yield return ("two, the casing first", new() { Silo = casing, Carried = [TorchInHand] });
        yield return ("two, your comrade is at the casing", new() { Silo = casing with { Party = new(0, 1, true) } });
        yield return ("two, your comrade at the lock and the ore tank free for you", new() { Silo = tank });
        yield return ("two, both at work", new() { Silo = tank with { Working = true, SecondsDone = 9 } });
        yield return ("two, nobody at work after the casing", new() { Silo = At(1, WorkWay.Safe) with { Party = new(0b001, 0, true) }, Carried = [ToolInHand] });
        yield return ("two, your comrade is at the last step before the lift", new() { Silo = tank with { Party = new(0b011, 0b100, true) } });
        yield return ("two, your own lock counts, and only your comrade has the tool", new() { Silo = At(1, WorkWay.Fast) with { Working = true, SecondsDone = 17, Party = new(0b001, 0b100, true) }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [TorchInHand] });
        yield return ("two, your comrade's lock counts: tool in hand", new() { Silo = tank with { Working = true, SecondsDone = 9 }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true }, Carried = [ToolInHand] });
        yield return ("two, your comrade's lock counts: tool in the bag", new() { Silo = tank with { Working = true, SecondsDone = 9 }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true }, Carried = [Tool] });
        yield return ("two, your comrade's lock counts: tool not packed", new() { Silo = tank with { Working = true, SecondsDone = 9 }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } });
        yield return ("two, your comrade's cut is jammed: tool in hand", new() { Silo = casing with { Party = new(0, 1, true) }, Countdown = new(DisturbanceKind.CasingBinds, null) { Comrades = true }, Carried = [TorchInHand] });
        var left = casing with { BegunByOther = true, SecondsDone = 15 };
        var cut = new Countdown(DisturbanceKind.CasingBinds, null) { Comrades = true };
        yield return ("two, your comrade has left the casing jammed: tool not packed", new() { Silo = left, Countdown = cut });
        yield return ("two, the same with E still down", new() { Silo = left, Countdown = cut, E = EHeld.Waits });
        yield return ("two, your comrade has left the casing jammed: tool in hand", new() { Silo = left, Countdown = cut, Carried = [TorchInHand] });
        yield return ("two, the same with E still down, tool in the bag", new() { Silo = left, Countdown = cut, Carried = [Torch], E = EHeld.Waits });
        yield return ("two, your comrade has left the lock counting, and you are at the ore tank", new() { Silo = tank with { Working = true, SecondsDone = 9, Party = new(0b001, 0, true) }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true }, Carried = [ToolInHand] });
        yield return ("two, your comrade has begun it, and E is still down", new() { Silo = tank with { BegunByOther = true, SecondsDone = 9, Party = new(0b001, 0, true) }, E = EHeld.Waits });
        yield return ("two, the server asks for a new press", new() { Silo = tank with { BegunByOther = true, SecondsDone = 9, Party = new(0b001, 0, true), Pause = JobPause.PressAgain } });
        yield return ("two, something else done with E, still down", new() { Silo = casing, Carried = [TorchInHand], E = EHeld.Over });
        yield return ("two, your comrade's lock counts, and you are too far away", new() { Silo = At(1, WorkWay.Safe) with { Party = new(0b001, 0b010, true), Pause = JobPause.OutOfReach }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true }, Carried = [ToolInHand] });
        yield return ("your own lock counts, and you are too far away", new() { Silo = At(1, WorkWay.Fast) with { SecondsDone = 17, Pause = JobPause.OutOfReach }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [Tool] });
        yield return ("the lock counts in the window that holds for you", new() { Silo = At(1, WorkWay.Fast) with { Working = true, SecondsDone = 17, HeldForYou = true, Party = new(0b001, 0, true) }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [ToolInHand], KeysElsewhere = true });
        yield return ("the same without its tool", new() { Silo = At(1, WorkWay.Fast) with { Working = true, SecondsDone = 17, HeldForYou = true, Party = new(0b001, 0, true) }, Countdown = new(DisturbanceKind.LockCountdown, 8), KeysElsewhere = true });
        yield return ("the lock counts with E let go, the bag open", new() { Silo = At(1, WorkWay.Fast) with { SecondsDone = 17 }, Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = [Pack], ChosenSlot = 0, BagOpen = true });
        yield return ("a thing beside the work under way", new() { Silo = tank, Thing = CellThings.Pack });
        yield return ("the lift, nobody at it", new() { Silo = lift });
        yield return ("the lift, you hold and wait", new() { Silo = lift with { Pause = JobPause.SecondHand } });
        yield return ("the lift, your comrade holds and waits", new() { Silo = lift with { Party = new(0b111, 0b1000, true) } });
        yield return ("the lift, both of you", new() { Silo = lift with { Working = true, NeedsTwo = false, SecondsDone = 5, Party = new(0b111, 0b1000, true) } });
        yield return ("the lift is done, and you have taken what there was", new() { Silo = At(4, WorkWay.Fast) with { Holds = 450, Ore = 0 } });
        foreach (var goal in new[] { GoalIs.Deliver, GoalIs.TakeOrder, GoalIs.Sell })
        {
            yield return ($"the lift is done, the way home: {goal}", new() { Silo = At(4, WorkWay.Fast) with { Holds = 450, Ore = 0 }, Ore = 450, Goal = new(goal, GuiSide.Behind, 1_480) });
        }

        yield return ("the way home, the lock broken", new() { Silo = Mend(0, WorkWay.Safe), Ore = 450, Carried = [Tool], Goal = new(GoalIs.Deliver, GuiSide.Behind, 1_480) });
        yield return ("the way home, the lock broken, E still down", new() { Silo = Mend(0, WorkWay.Safe), Ore = 450, Goal = new(GoalIs.Deliver, GuiSide.Behind, 1_480), E = EHeld.Works });
        yield return ("the way home, your comrade mends the lock", new() { Silo = Mend(0, WorkWay.Safe) with { Party = new(0, 1, true) }, Ore = 450, Goal = new(GoalIs.Deliver, GuiSide.Behind, 1_480) });
        yield return ("the lift is done, by others", new() { Silo = At(4, WorkWay.Fast) with { Holds = 0, Ore = 0 } });
        foreach (var (name, state) in TheRest())
        {
            yield return (name, state);
        }

        yield return ("this window holds for you", new() { Silo = At(1, WorkWay.Safe) with { Working = true, SecondsDone = 20, HeldForYou = true, Party = new(0b001, 0, true) }, KeysElsewhere = true });
        yield return ("this window holds the lift for you", new() { Silo = lift with { Pause = JobPause.SecondHand, HeldForYou = true }, KeysElsewhere = true });
        yield return ("the other window has the keys", new() { Silo = casing, Carried = [TorchInHand], KeysElsewhere = true });
        yield return ("the other window has the keys, and this one is heard", new() { Silo = casing, Carried = [TorchInHand], KeysElsewhere = true, IsHeard = true });
        yield return ("it goes by itself", new() { Silo = casing with { Working = true, SecondsDone = 20, ByItself = true } });
        yield return ("a lock worn to half has no alarm left", new() { Silo = At(1, WorkWay.Fast) with { Numbers = new(50, 12) } });
    }

    // What the open silo still holds when both tools and 475 ore are in the bag: 25.
    private static IEnumerable<(string Name, GuiState State)> TheRest()
    {
        var full = new GuiState { Silo = At(4, WorkWay.Fast) with { Holds = 475, Ore = 25 }, Ore = 475, Carried = [Tool, Torch] };
        var home = new Goal(GoalIs.Deliver, GuiSide.Behind, 1_480);
        var room = full with { Carried = [Tool], Thing = GearThings.CuttingTorch };
        var mend = Mend(0, WorkWay.Safe) with { Holds = 475, Ore = 25 };
        yield return ("some ore is left: room for it, the tool put down lies there", room);
        yield return ("some ore is left: room for it, E still down from the lift", room with { E = EHeld.Waits });
        yield return ("some ore is left: room for a part of it", full with { Ore = 465 });
        yield return ("some ore is left: too heavy", full);
        yield return ("some ore is left: no slot", full with { Ore = 500, Carried = Sixteen[..14] });
        yield return ("some ore is left: no room, and nothing to put down", full with { Ore = 750, Carried = [] });
        yield return ("some ore is left: too far away for it", room with { Thing = null, Silo = full.Silo! with { Pause = JobPause.OutOfReach } });
        yield return ("some ore is left: no room, the way home", full with { Goal = home });
        yield return ("some ore is left: room for it, the lock broken", room with { Silo = mend, Goal = home });
        yield return ("some ore is left: no room, the lock broken", full with { Silo = mend });
        yield return ("some ore is left: no room, the way home, the lock broken", full with { Silo = mend, Goal = home });
        yield return ("some ore is left: no room, the lock mended", full with { Silo = Mend(3, WorkWay.Safe) with { Lock = LockRepair.Mended(0), Ore = 25 } });
        yield return ("some is left: a thing and no ore", full with { Silo = full.Silo! with { Ore = 0, Inside = 1 } });
        yield return ("some is left: a thing and the ore that fits", full with { Carried = [Tool], Silo = full.Silo! with { Inside = 1 } });
        yield return ("some is left: two things and ore, and no room", full with { Silo = full.Silo! with { Inside = 2 } });
        yield return ("some is left: a thing, too far away for it", full with { Silo = full.Silo! with { Ore = 0, Inside = 1, Pause = JobPause.OutOfReach } });
        yield return ("some is left: a thing, the way home", full with { Silo = full.Silo! with { Ore = 0, Inside = 1 }, Goal = home });
        yield return ("some is left: a thing, the lock broken", full with { Silo = mend with { Ore = 0, Inside = 1 } });
        yield return ("some is left: a thing, the lock mended", full with { Silo = Mend(3, WorkWay.Safe) with { Lock = LockRepair.Mended(0), Inside = 1 } });
    }

    private static IEnumerable<(string Name, GuiState State)> TheRepair()
    {
        foreach (var (step, i) in LockRepair.Steps.Select((s, i) => (s, i)))
        {
            foreach (var way in WorkWays.Shown)
            {
                yield return ($"repair: {step.Name}, {WorkWays.Name(way)}", new() { Silo = Mend(i, way), Carried = [ToolInHand] });
            }
        }

        yield return ("repair: the last step, its tool in the bag", new() { Silo = Mend(2, WorkWay.Safe), Carried = [Tool] });
        yield return ("repair: the last step, its tool not packed", new() { Silo = Mend(2, WorkWay.Fast) });
        yield return ("repair: at work", new() { Silo = Mend(1, WorkWay.Safe) with { Working = true, SecondsDone = 30 } });
        yield return ("repair: your comrade is at it", new() { Silo = Mend(1, WorkWay.Safe) with { Party = new(0b001, 0b010, true) } });
        yield return ("repair: begun by your comrade", new() { Silo = Mend(1, WorkWay.Fast) with { BegunByOther = true, SecondsDone = 9 } });
        yield return ("repair: done", new() { Silo = Mend(3, WorkWay.Safe) with { Lock = LockRepair.Mended(0) } });
    }

    private static IEnumerable<(string Name, GuiState State)> OfTheMoment()
    {
        yield return ("B while you work", new() { Word = new(WordKind.BagAtWork) });
        foreach (var refusal in Enum.GetValues<ThingRefusal>().Where(r => r != ThingRefusal.None))
        {
            yield return ($"refused: {refusal}", new() { Word = new(WordKind.Refused, (int)refusal) });
        }

        foreach (var reason in new[] { SafelyReason.NotAtSilo, SafelyReason.OtherHand, SafelyReason.Clock, SafelyReason.Heard, SafelyReason.Disturbance, SafelyReason.NeedsTwo, SafelyReason.PressAgain })
        {
            yield return ($"not by itself: {reason}", new() { Word = new(WordKind.NotByItself, (int)reason, Silo.Steps[0]) });
        }

        yield return ("a hit", new() { Word = new(WordKind.Hit, 26), Suit = new(74, BodyState.Healthy) });
        yield return ("hurt", new() { Suit = new(0, BodyState.Damaged) });
        yield return ("down", new() { Suit = new(0, BodyState.Downed), Word = new(WordKind.Down) });
        yield return ("aimed at, a simple helmet", new() { AimedAt = new(50, null) });
        yield return ("aimed at, a sensor helmet", new() { AimedAt = new(34, (GuiSide.Left, 60)) });
        yield return ("the lamp shines", new() { Lamp = new(LampIs.On, 28) });
        yield return ("the lamp is empty", new() { Lamp = new(LampIs.Empty) });
        yield return ("the lamp has no cell", new() { Lamp = new(LampIs.NoCell) });
        yield return ("nothing at all, and Alt", new() { Suit = new(100, BodyState.Healthy), OtherKeys = [("B", "Backpack"), ("L", "Lamp on or off")] });
        foreach (var kind in new[] { WordKind.Connecting, WordKind.MakingGround, WordKind.Plainer, WordKind.Trouble, WordKind.Fault, WordKind.Lost })
        {
            yield return ($"{kind}", new() { Word = new(kind), Out = kind == WordKind.Lost ? GuiOut.Lost : null });
        }

        foreach (var look in LandLooks.Round)
        {
            yield return ($"F4: {look}", new() { Word = new(WordKind.Look, (int)look) });
        }

        yield return ("no server ever answered", new() { Word = new(WordKind.Lost, GuiWords.NeverAnswered) });
        yield return ("the server is silent", new() { Word = new(WordKind.Silent, 12) });
        yield return ("the server is silent for long", new() { Word = new(WordKind.Silent, 95) });
    }

    private static IEnumerable<(string Name, GuiState State)> OfTheTown()
    {
        foreach (var scene in GuiStates.InTown)
        {
            yield return ($"outpost: {scene.Name}", scene.State);
        }

        foreach (var scene in GuiStates.WhereOneFell)
        {
            yield return ($"fallen: {scene.Name}", scene.State);
        }

        // The words of the room are said only where the slots stop the ore.
        foreach (var scene in GuiStates.WhereOneFell.Where(s => s.State.Word?.Emptied is { What: (byte)EmptiedWhat.Took } took && ((EmptiedStays)took.Stays).HasFlag(EmptiedStays.Room)))
        {
            yield return ($"fallen: {scene.Name}, every slot taken", scene.State with { Carried = Sixteen });
        }

        var noRoom = new GuiState { Carried = Sixteen, Word = new(WordKind.Emptied) { Emptied = new((byte)EmptiedWhat.NoRoom, OreLeft: 250, Stays: (byte)EmptiedStays.Room) } };
        yield return ("there is no room for the ore, every slot taken", noRoom);
        yield return ("your comrade's backpack, every slot taken", noRoom with { Word = null, Backpack = new(Backpacks.IdOf(2, 1), 450, 2) { Place = 2, Stays = RestStays.NoSlot } });

        foreach (var scene in GuiStates.OfLeaving)
        {
            yield return ($"leaving: {scene.Name}", scene.State);
        }

        OutpostNow told = new(Buyer.LowestPriceWh, 200_000, 9_000, new(OrderNow.NoOne, 350, 350), 0);
        GuiState At(OutpostPlace place, OrderIs order, OutpostNow? now = null) => new() { Town = new(place) { Now = now ?? told, Order = order } };
        yield return ("outpost: the board, the silo emptied", At(OutpostPlace.Board, OrderIs.Free));
        yield return ("outpost: the board, the order yours and no ore", At(OutpostPlace.Board, OrderIs.Yours));
        yield return ("outpost: the board, the order yours, and a tank freed fast in the shut silo", At(OutpostPlace.Board, OrderIs.Yours, told with { SiloOre = Silo.Ore - Silo.OreLost(WorkWay.Fast) }));
        yield return ("outpost: the board, the order yours, and some ore left in the open silo", At(OutpostPlace.Board, OrderIs.Yours, told with { SiloOre = 25 }));
        yield return ("outpost: the board, the order yours and more ore than is wanted", At(OutpostPlace.Board, OrderIs.Yours) with { Ore = 100 });
        yield return ("outpost: the board, the order another's who is not seen", At(OutpostPlace.Board, OrderIs.Anothers));
        yield return ("outpost: the board, the order another's, and ore for it", At(OutpostPlace.Board, OrderIs.Anothers) with { Ore = 100 });
        yield return ("outpost: the board, the order filled", At(OutpostPlace.Board, OrderIs.Filled));
        yield return ("outpost: the counter without ore", At(OutpostPlace.Counter, OrderIs.Free));
        yield return ("outpost: the counter, the buyer has no cells", At(OutpostPlace.Counter, OrderIs.Free, told with { TreasuryWh = 0 }) with { Ore = 100 });
        yield return ("outpost: the counter, the buyer has no cells and you no ore", At(OutpostPlace.Counter, OrderIs.Free, told with { TreasuryWh = 0 }));
        yield return ("outpost: the counter, the buyer has no cells and the order is filled", At(OutpostPlace.Counter, OrderIs.Filled, told with { TreasuryWh = 0 }) with { Ore = 100 });
        yield return ("outpost: nothing told yet", new() { Town = new(OutpostPlace.Counter) });
        foreach (var goal in Enum.GetValues<GoalIs>())
        {
            yield return ($"next: {goal}", new() { Goal = new(goal, GuiSide.Right, 120) });
        }

        foreach (var what in Enum.GetValues<ToldWhat>().Where(w => w != ToldWhat.None))
        {
            yield return ($"outpost tells: {what}", new() { Word = new(WordKind.Deal) { Told = new((byte)what, 100, 6_000, what is ToldWhat.Delivered or ToldWhat.DeliveredFor or ToldWhat.DeliveredForYou ? 250 : 0), Place = 2 } });
        }

        yield return ("outpost tells: the last of the order", new() { Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.Delivered, 50, 4_000) } });
        yield return ("outpost tells: the last of another's order, whose place is not known", new() { Word = new(WordKind.Deal) { Told = new((byte)ToldWhat.DeliveredFor, 50, 4_000) } });
        yield return ("the line of buoys ahead", new() { Word = new(WordKind.BuoysAhead) });
        yield return ("no buoy notices you", new() { Unnoticed = new(BuoyLine.WithWorld[^1].Id, GuiSide.Right, 44) });
        yield return ("another's shot is heard", new() { Heard = new(true, GuiSide.Left, 250) });
        yield return ("an alarm far off is heard", new() { Heard = new(false, GuiSide.Behind, 500) });
        yield return ("a comrade to ask along", new() { ComradeSays = GuiWords.AskAlong });
        yield return ("your comrade does not come", new() { ComradeSays = new("Your comrade cannot get to you", "", true) });
        yield return ("your comrade is near, and Alt", new() { ComradeSays = new("Your comrade comes along", "4 m behind", false) });
    }

    private static SiloHere Mend(int step, WorkWay way) =>
        new(step, way, 0) { Job = JobKind.Repair, Lock = new(0, 100), Party = new((1 << step) - 1, 0, true), Holds = 450 };

    private static SiloHere At(int step, WorkWay way) => new(step, way, 900);

    private static Carried RightTool(int step) => step == 0 ? TorchInHand : ToolInHand;

    private static string Told(string name, GuiState state) => string.Join(
        '\n',
        (string[])[$"== {name}", .. Lines("new", state, Learned.Nothing, false), .. Lines("known", state, Known(state), false), .. Lines("Alt", state, Learned.Nothing, true)]);

    private static IEnumerable<string> Lines(string who, GuiState state, Learned learned, bool more)
    {
        var items = GuiNow.Of(state, learned, more);
        return items.Count == 0 ? [$"{who}: nothing"] : items.Select(i => $"{who}: {Line(i)}");
    }

    private static string Line(GuiItem item)
    {
        var key = item.Key.Length > 0 ? $"{item.KeySays} [{item.Key}] ".TrimStart() : string.Empty;
        var says = item.Action.Length > 0 || item.Kind == GuiKind.Countdown ? Said() + (item.Action.Length > 0 ? $" -> {key}{item.Action}" : string.Empty) : key + Said();
        says += item.Aside.Length > 0 ? $" / {(item.AsideKey.Length > 0 ? $"[{item.AsideKey}] " : string.Empty)}{item.Aside}" : string.Empty;
        var rest = item.Rest is { } r ? string.Create(CultureInfo.InvariantCulture, $", {Math.Round(r * 100)} without") : string.Empty;
        var pale = item.Pale is { } stood ? string.Create(CultureInfo.InvariantCulture, $", pale to {Math.Round(stood * 100)}") : string.Empty;
        var line = item.Progress is { } p ? string.Create(CultureInfo.InvariantCulture, $" (line {Math.Round(p * 100)}{rest}{pale})") : string.Empty;
        line += item.Slot is { } slot ? string.Create(CultureInfo.InvariantCulture, $" <slot {slot}>") : string.Empty;
        line += item.Kind == GuiKind.Marked ? $"corners round: {item.Marks.Kind}" : string.Empty;
        return $"{item.Kind} {item.Place} {{{item.Words}}} {says}{line}{(item.Side is { } side ? $" <{side}>" : string.Empty)}{(item.Why is null ? string.Empty : " // " + item.Why)}{(item.HasMore ? " (more)" : string.Empty)}";

        string Said() => string.Join(", ", ((string[])[item.Title, item.Reach, .. item.Facts]).Where(s => s.Length > 0));
    }

    private static Learned Known(GuiState state) => GuiNow.LearnedOf(state);
}

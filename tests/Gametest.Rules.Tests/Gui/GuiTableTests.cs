using System.Globalization;
using Gametest.Logic;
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

    // Six litres and twenty-four, whatever they hold: what is needed to fill a bag. The cells were once so large.
    private static readonly Carried SmallCrate = new(new CrateRecipe(200, 200, 150, 30, 900, 3), GearPlace.None);
    private static readonly CrateRecipe LargeCrate = new(400, 300, 200, 30, 900, 4);
    private static readonly Carried[] Full = [Torch with { Place = GearPlace.Tool }, Tool with { Chosen = true }, Suit, SmallCrate];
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

    private static IEnumerable<(string Name, GuiState State)> Cases()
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

        // Only the torch in hand can want for room: it is the larger tool of the two.
        yield return ("the lock, its tool in a bag too full for a swap", new() { Silo = At(1, WorkWay.Fast), Carried = Full });
        yield return ("the lock counts: tool in a bag too full for a swap", new() { Countdown = new(DisturbanceKind.LockCountdown, 8), Carried = Full });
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

        yield return ("a swap", new() { Carried = [TorchInHand, Tool], Coming = new(ThingKind.Tool, 3) { Swaps = true } });
        yield return ("a tool to an empty hand", new() { Carried = [Tool], Coming = new(ThingKind.Tool, 3) });
        yield return ("a tool into the bag", new() { Carried = [ToolInHand], Coming = new(ThingKind.Tool, 3) { To = GearPlace.None } });
        yield return ("a suit on", new() { Carried = [Suit], Coming = new(ThingKind.Suit, 9) { To = GearPlace.ChestPlate } });

        foreach (var recipe in new[] { CrateRecipe.First, CellThings.Pack, CellThings.Cassette, GearThings.TestTool, GearThings.CuttingTorch, GearThings.TestSuit })
        {
            yield return ($"a {CrateLook.Name(CellThings.KindOf(recipe))} on the ground", new() { Thing = recipe });
        }

        yield return ("a thing too big for the bag", new() { Thing = LargeCrate, Carried = [Suit, Torch] });
        yield return ("a thing too heavy for the bag", new() { Thing = CrateRecipe.Heavy, Carried = [Torch] });
        yield return ("a thing too big for an empty bag", new() { Thing = new CrateRecipe(1000, 1000, 1000, 6, 300, 1) });
        yield return ("a comrade", new() { Comrade = new(2, ThingKind.Cassette) });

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

        yield return ("the breaching tool at rest", new() { InHand = GuiWords.AbilitiesOf(ThingKind.Tool) });
        yield return ("the breaching tool just taken out", new() { InHand = GuiWords.AbilitiesOf(ThingKind.Tool), InHandChanged = true });
        yield return ("the cutting torch at rest", new() { InHand = GuiWords.AbilitiesOf(ThingKind.Torch) });

        yield return ("the bag, empty", new() { BagOpen = true });
        yield return ("the bag, a cell pack chosen", new() { BagOpen = true, Carried = [Pack with { Chosen = true }] });
        yield return ("the bag, a suit chosen", new() { BagOpen = true, Carried = [Suit with { Chosen = true }] });
        yield return ("the bag, a suit chosen and one worn", new() { BagOpen = true, Carried = [Suit with { Place = GearPlace.ChestPlate }, Suit with { Chosen = true }] });
        yield return ("the bag, a tool chosen and empty hands", new() { BagOpen = true, Carried = [Tool with { Chosen = true }] });
        yield return ("the bag, too full for a swap", new() { BagOpen = true, Carried = Full });
        yield return ("the bag, a tool on its way", new() { BagOpen = true, Carried = [Tool, Torch with { Chosen = true }], Coming = new(ThingKind.Tool, 2) });

        var all = new GuiState
        {
            InHand = GuiWords.AbilitiesOf(ThingKind.Tool),
            Carried = [ToolInHand, Torch with { Chosen = true }],
            Silo = fastLock with { Working = true, SecondsDone = 17 },
            Countdown = new(DisturbanceKind.LockCountdown, 8),
            Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right),
            Target = new(2, 72),
        };
        yield return ("everything at once", all);
        yield return ("everything at once, the bag open", all with { BagOpen = true });
        yield return ("everything at once, the bag open and the tool in it", all with { BagOpen = true, Carried = [TorchInHand, Tool, Torch with { Chosen = true }] });
    }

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
        var key = item.Key.Length > 0 ? $"{(item.Hold ? "hold " : string.Empty)}[{item.Key}] " : string.Empty;
        var says = string.Join(", ", ((string[])[item.Title, .. item.Facts]).Where(s => s.Length > 0));
        var line = item.Progress is { } p ? string.Create(CultureInfo.InvariantCulture, $" (line {Math.Round(p * 100)})") : string.Empty;
        return $"{item.Kind} {item.Place} {{{item.Words}}} {key}{says}{line}{(item.Why is null ? string.Empty : " // " + item.Why)}{(item.HasMore ? " (more)" : string.Empty)}";
    }

    private static Learned Known(GuiState state) => Enumerable.Range(0, Learned.FirstTimes).Aggregate(
        Learned.Nothing,
        (learned, _) => GuiNow.Of(state, learned, true).Concat(GuiNow.Of(state, learned, false)).DistinctBy(i => i.Learns).Where(i => i.Learns.Length > 0).Aggregate(learned, (l, i) => l.With(i.Learns)));
}

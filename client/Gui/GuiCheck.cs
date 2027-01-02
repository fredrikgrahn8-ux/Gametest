using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Measures the interface in the drawn picture against the owner's numbers, started by <c>--gui-check</c>. Each of the
/// twelve moments is drawn as one who is new sees it, as one who knows it does, and with Alt held, in the window sizes of
/// the numbers' file and in one of two windows side by side; and so are some crowded moments that the twelve leave out,
/// with the longest words, and in some of the windows those that the match brings (<see cref="GuiStates.InTheMatch"/>). One line is
/// printed for each, with <c>ok</c> or what breaks which number; it quits with 1 when anything does.
/// <c>--gui-size=1920x1080</c> measures one size only and <c>--gui-out=&lt;folder&gt;</c> keeps the pictures.
/// <c>--gui-half=1/2</c> and <c>--gui-half=2/2</c> do every other measuring each, and together what is done without it
/// (<see cref="GuiHalf"/>). The numbers are
/// <c>thresholds/gui.json</c>, or the tests' copy until that file is there; so it runs from the repository, and it needs
/// a display.
/// </summary>
/// <remarks>
/// Covered is a pixel of which the file's share is hidden: by the words, keys and lines, found by drawing them alone on
/// black and on white, or by the shadow, which takes so much of the brightness as the eye sees it, the picture's stored
/// value, and is found by drawing the world with it and without. It is asked over the grounds that the file names, and the most of
/// them counts. What lies beside the open bag is measured, and not the bag. Contrast is that of the words as drawn
/// against the lightest pixel close to the letters, found by drawing the same picture without the words; it too is asked
/// over the grounds that the file names. The card is also asked how much of the player's own figure it stands over, with the
/// usual camera and with the one over either shoulder; that number is this file's and not the owner's.
/// </remarks>
public partial class GuiCheck : Node
{
    private const string Option = "--gui-check";
    private const string SizePrefix = "--gui-size=";
    private const string OutPrefix = "--gui-out=";
    private const string HalfPrefix = "--gui-half=";
    private const string TheBag = "the open bag";

    // Empty squares that what is held is held over, in the bag and beside it.
    private const int HeldOver = 14;
    private const int HeldBeside = Spots.BoxFirst - 9;

    // The widest and highest picture that Godot gives a machine's pointer, and how far outside the tip its edge may begin.
    private const int PointerAtMost = 256;
    private const int PointerEdgeAtMost = 4;

    // The end of the names of the moments where it is held over the line that throws away, or where the pointer is on Confirm, OK or Take all.
    private const string AndOver = ", under the pointer";

    private const string Close = "close over the ";

    // Half of a screen at 1920 x 1080, as each of a test match's two windows has it: narrow, and the hardest to fit.
    private const string SideBySide = "960x1040";

    // The same without a frame round the window: there the open bag has no room for eight squares in a row, and has four.
    private const string FourInARow = "960x1080";

    // The most of the player's own figure that the card may stand over, in per cent: a hem of the coat, or the few words before the key.
    private const double OverTheFigureAtMostPercent = 4;

    // Where the player's own figure is seen, in shares of the window's height from the middle of its top: measured in pictures of the match on
    // 24 December 2026, with the usual camera as it stands at first, and over the right and the left shoulder. A wall behind the player presses the
    // camera close, and the figure then fills a good part of the picture; in the half of a screen nothing can be beside that one.
    private static readonly (string Name, bool IsRight, Rect2 At)[] Figures =
    [
        ("usual", false, new(-0.058f, 0.455f, 0.115f, 0.315f)),
        ("right shoulder", false, new(-0.31f, 0.39f, 0.265f, 0.61f)),
        ("left shoulder", true, new(0.04f, 0.39f, 0.265f, 0.61f)),
        (Close + "right shoulder", false, new(-0.61f, 0.19f, 0.7f, 0.81f)),
        (Close + "left shoulder", true, new(-0.01f, 0.23f, 0.58f, 0.77f)),
    ];

    // The same of one who lies on the ground, whichever way: measured with the legs up the picture, and as long to the sides.
    private static readonly (string Name, bool IsRight, Rect2 At)[] Lying = [("lying", false, new(-0.25f, 0.755f, 0.5f, 0.245f))];

    // How far from a letter its ground is asked for, in the picture's own pixels, in every window.
    private const int CloseToLetters = 2;

    // From where a name over a head is asked for, in metres: from arm's length to as far as a mark reaches.
    private static readonly int[] NamesFromMetres = [4, 8, 13, 25, 50, 100];

    // How far under the player the camera looks: it does when it is near and high, as with a wall behind it.
    private static readonly int[] LooksDownDegrees = [0, 20];

    // The grounds as the numbers' file names them.
    private static readonly Dictionary<string, GuiBehind> Grounds = new(StringComparer.Ordinal)
    {
        ["the moment's own still"] = GuiBehind.Moment,
        ["sand at noon"] = GuiBehind.Sand,
        ["sky at noon"] = GuiBehind.Sky,
        ["sand at dusk"] = GuiBehind.Dusk,
        ["white, as the sun's disc"] = GuiBehind.Sun,
    };

    private static readonly GuiState AfterTheAlarm = GuiStates.All[6].State with
    {
        AlarmSounds = true,
        Silo = GuiStates.All[6].State.Silo! with { Phase = DisturbancePhase.WentOff },
    };

    private static readonly GuiState PackedTool = GuiStates.All[7].State with
    {
        InHand = [],
        Carried = [GuiStates.All[7].State.Carried[0] with { Place = GearPlace.None }],
    };

    // The silo open beside the bag, with 25 ore, a torch and a pile of cell packs in it, and the cassette chosen in the bag.
    private static readonly GuiState WithTheSilo = GuiStates.BesideTheBag[1].State;

    // All sixteen squares of it filled, with the longest name there is.
    private static readonly BesideHere FullSilo = WithTheSilo.Beside! with
    {
        Slots = [new(Spots.BoxFirst, null, Silo.Ore, 0), .. Enumerable.Range(1, Silo.Squares - 1).Select(i => i % 2 == 0 ? new BagSlotHere(Spots.BoxFirst - i, CellThings.Pack, 10, 500) { AllWh = 5_000 } : new BagSlotHere(Spots.BoxFirst - i, GearThings.TestTool, 1, 0))],
        TakesAll = false,
        Stays = RestStays.TooHeavy | RestStays.Along,
    };

    // What can meet on the screen beside the twelve, and the longest words there are; each on the still of a moment.
    private static readonly (string Name, int Moment, GuiState State)[] Crowded =
    [
        ("everything at once", 7, GuiStates.All[7].State with { Notice = From(GuiSide.Right), Target = GuiStates.All[9].State.Target }),
        ("everything and the bag", 7, GuiStates.All[7].State with { Notice = From(GuiSide.Right), BagOpen = true, ChosenSlot = 0 }),
        ("at work, heard from behind", 7, GuiStates.All[6].State with { Notice = From(GuiSide.Behind) }),
        ("seen from ahead", 1, GuiStates.All[1].State with { Notice = new(NoticedBy.Player, 2, Channels.Light, GuiSide.Ahead) }),
        ("the longest facts, and the left", 5, new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore), Notice = From(GuiSide.Left) }),
        ("the tool is packed", 7, PackedTool),
        ("the tool is packed, beside a comrade", 7, PackedTool with { Silo = PackedTool.Silo! with { Party = new(0b001, 0, true) }, Notice = From(GuiSide.Right) }),
        ("the bag, heard from its side", 10, GuiStates.All[10].State with { Notice = From(GuiSide.Left) }),
        ("the alarm, with a buoy", 7, AfterTheAlarm with { Notice = From(GuiSide.Right) }),
        ("the alarm alone", 7, AfterTheAlarm),
        ("a full bag, and the same", 10, BagWith(12, 5, 260) with { ChosenSlot = 12, Notice = From(GuiSide.Left) }),
        ("nothing but ore in the bag, all that it holds", 10, new() { BagOpen = true, Ore = 750, ChosenSlot = 0 }),
        ("eighteen in the bag", 10, BagWith(17, 0, 0) with { ChosenSlot = 17 }),
        ("only a cassette in the bag", 10, BagWith(0, 0, 0) with { ChosenSlot = 0 }),
        ("ore is chosen in the bag", 10, BagWith(1, 1, 475) with { ChosenSlot = 4 }),
        ("held over another square", 10, BagWith(1, 1, 475) with { ChosenSlot = 0, HeldSlot = 0 }),
        ("the silo open, heard from its side", 10, WithTheSilo with { Notice = From(GuiSide.Left) }),
        ("the silo and the bag are full", 10, BagWith(12, 5, 260) with { Beside = FullSilo, ChosenSlot = 12, Notice = From(GuiSide.Left) }),
        ("held, and both are full", 10, BagWith(12, 5, 260) with { Beside = FullSilo, ChosenSlot = 12, HeldSlot = 12, Notice = From(GuiSide.Left) }),
        ("the silo open, and why the rest stays", 10, WithTheSilo with { Ore = 325, Beside = WithTheSilo.Beside! with { TakesAll = false, Stays = RestStays.TooHeavy } }),
        ("the silo open, and both reasons", 10, WithTheSilo with { Ore = 325, Beside = WithTheSilo.Beside! with { TakesAll = false, Stays = RestStays.NoSlot | RestStays.Along } }),
        ("the silo open, Take all" + AndOver, 10, WithTheSilo),
        ("the silo open, a comrade's lock counts", 10, WithTheSilo with { Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } }),
        ("the silo open, a comrade's lock counts, and heard", 10, WithTheSilo with { Notice = From(GuiSide.Left), Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } }),
        ("held, a comrade's lock counts", 10, WithTheSilo with { HeldSlot = 1, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } }),
        ("asked in a full bag", 10, BagWith(12, 5, 260) with { Beside = FullSilo, ChosenSlot = 0, ThrowsAway = new(0, GearThings.TestTool, 1, 0) }),
        ("asked, a pile in a full bag and no silo", 10, BagWith(12, 5, 260) with { ChosenSlot = 13, ThrowsAway = new(13, CellThings.Pack, 5, 500) { AllWh = 2_500 }, Notice = From(GuiSide.Left) }),
        ("asked, a comrade's lock counts", 10, WithTheSilo with { ThrowsAway = new(1, CellThings.Cassette, 1, 7_000), Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } }),
        ("asked" + AndOver, 10, BagWith(12, 5, 260) with { Beside = FullSilo, ChosenSlot = 0, ThrowsAway = new(0, GearThings.TestTool, 1, 0) }),
        ("how many, in a full bag" + AndOver, 10, BagWith(12, 5, 260) with { Beside = FullSilo with { Stays = RestStays.None }, ChosenSlot = 14, Asks = new(14, 250, "250") }),
        ("how many, a comrade's lock counts", 10, WithTheSilo with { ChosenSlot = 2, Asks = new(2, 100, "88"), Beside = WithTheSilo.Beside! with { TakesAll = false }, Countdown = new(DisturbanceKind.LockCountdown, null) { Comrades = true } }),
        ("throw away" + AndOver, 10, WithTheSilo with { HeldSlot = 1 }),
        ("throw away with no silo" + AndOver, 10, BagWith(12, 5, 260) with { ChosenSlot = 12, HeldSlot = 12, Notice = From(GuiSide.Left) }),
    ];

    private readonly GuiView view = new() { Still = true };
    private readonly GuiBackdrop backdrop = new();
    private readonly ColorRect plain = new();
    private SubViewport viewport = null!;
    private GuiLimits limits = null!;
    private GuiHalf half = null!;
    private string? outFolder;
    private int broken;

    // An open bag with so many breaching tools, whose name is the longest, a cassette, whose own line is, and packs and ore.
    private static GuiState BagWith(int tools, int packs, int ore) => new()
    {
        BagOpen = true,
        Carried =
        [
            .. Enumerable.Repeat(new Carried(GearThings.TestTool, GearPlace.None), tools),
            GuiStates.All[10].State.Carried[2],
            .. Enumerable.Repeat(new Carried(CellThings.Pack, GearPlace.None, 500), packs),
        ],
        Ore = ore,
    };

    private static Notice From(GuiSide side) => GuiStates.All[2].State.Notice! with { Side = side };

    private enum Told
    {
        First,
        Known,
        Alt,
    }

    /// <summary>Whether the command line asks for the measuring.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Contains(Option);

    public override async void _Ready()
    {
        try
        {
            await Measure();
            GD.Print(broken == 0 ? "gui: all within the numbers" : $"gui: {broken} break a number");
            GetTree().Quit(broken == 0 ? 0 : 1);
        }
        catch (Exception e)
        {
            GD.PrintErr($"gui: the measuring stopped: {e.GetType().Name}: {e.Message}");
            GetTree().Quit(1);
        }
    }

    private async Task Measure()
    {
        if (DisplayServer.GetName() == "headless")
        {
            throw new InvalidOperationException("--headless draws nothing; run with a display");
        }

        limits = ReadLimits();
        outFolder = Argument(OutPrefix);
        half = GuiHalf.Of(Argument(HalfPrefix));
        var asked = Argument(SizePrefix);
        viewport = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(viewport);
        foreach (var control in new Control[] { backdrop, plain, view })
        {
            viewport.AddChild(control);
            control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }

        if (half.AsksOnce)
        {
            await AskedOnce();
        }

        IReadOnlyList<string> windows = asked is null ? [.. limits.Windows, SideBySide] : [asked];
        foreach (var size in windows.Select(ReadSize))
        {
            foreach (var i in limits.Moments.Select(MomentOf))
            {
                await MeasureAll(size, $"{i + 1:00} {GuiStates.All[i].Name}", i, GuiStates.All[i].State);
            }

            for (var i = 0; i < Crowded.Length; i++)
            {
                await MeasureAll(size, $"{GuiStates.All.Count + i + 1:00} {Crowded[i].Name}", Crowded[i].Moment, Crowded[i].State);
            }
        }

        // The largest, the smallest and the narrowest say enough of these: what lies between them is between them.
        IReadOnlyList<string> some = asked is null ? [limits.Windows[0], limits.Windows[^1], SideBySide] : [asked];
        foreach (var size in some.Select(ReadSize))
        {
            for (var i = 0; i < GuiStates.InTheMatch.Count; i++)
            {
                var scene = GuiStates.InTheMatch[i];
                await MeasureAll(size, $"{GuiStates.All.Count + Crowded.Length + i + 1:00} {scene.Name}", scene.Still, scene.State);
            }
        }

        if (asked is null)
        {
            await FourInARowIsMeasured();
        }

        if (half.Said is { } said)
        {
            GD.Print($"gui: {said}");
        }
    }

    // What is not of one moment in one window.
    private async Task AskedOnce()
    {
        Ask(
            [(GuiStyle.ComeAndGoSeconds <= limits.ComeAndGoAtMostSeconds, Text($"at most {limits.ComeAndGoAtMostSeconds} s"))],
            Text($"gui: comes and goes in {GuiStyle.ComeAndGoSeconds} s: "));
        await NoGhosts();
        await WhatIsHeldKeepsItsSquare();
        await PointerReachesAll();
        await NoButtonLiesWhereTheDragEnded();
        await WhatIsBesideTheQuestionIsStillRead();
        PointerHasItsShape();
        await TheNameIsBesideThePointer();
        await WhatHangsIsInTheWindow();
        await TheWindowStandsStillWhileOneTypes();
        await CornersAreRoundWhatIsMarked();
        await TheCardLeavesTwoCorners();
        await NamesAreClearOfTheFrame();
    }

    // Only what stands in the bag's place is laid out in another way there.
    private async Task FourInARowIsMeasured()
    {
        var all = GuiStates.All.Select((s, i) => (s.Name, Still: i, s.State))
            .Concat(Crowded.Select(c => (c.Name, Still: c.Moment, c.State)))
            .Concat(GuiStates.InTheMatch.Select(s => (s.Name, s.Still, s.State)));
        foreach (var (moment, i) in all.Select((m, i) => (m, i)).Where(m => m.m.State.BagOpen))
        {
            await MeasureAll(ReadSize(FourInARow), $"{i + 1:00} {moment.Name}", moment.Still, moment.State);
        }
    }

    private static string? Argument(string prefix) =>
        OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];

    // What stands over one who lies there against the frame of one who aims at them.
    private async Task NamesAreClearOfTheFrame()
    {
        const int DarkerIsNoLetter = 40;
        string[] names = [GuiWords.NameOf(1), GuiWords.NameOf(1) + "\n" + GuiWords.LiesThere(false), GuiWords.NameOf(1) + "\n" + GuiWords.LiesThere(true)];
        var camera = new Camera3D { Fov = 75, Current = true };
        var player = GD.Load<PackedScene>("res://Player.tscn").Instantiate<Player>();
        var world = new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Size = ReadSize(SideBySide) };
        AddChild(world);
        world.AddChild(camera);
        world.AddChild(player);
        player.IsPlain = false;
        foreach (var (metres, down) in from metres in NamesFromMetres from down in LooksDownDegrees select (metres, down))
        {
            camera.LookAtFromPosition(new Vector3(0, 3.2f, metres), new Vector3(0, 1.4f, 0));
            camera.RotateObjectLocal(Vector3.Right, -Mathf.DegToRad(down));
            foreach (var name in names)
            {
                player.ShowName(name, true, camera);
                player.KeepNameClear(camera, true);
                var with = await Picture(world);
                player.ShowName(name, false, camera);
                var (whole, bare, size) = (with.GetData(), (await Picture(world)).GetData(), world.Size);
                var rows = Enumerable.Range(0, size.Y).Where(y => Enumerable.Range(0, size.X).Any(x => Sum(whole, ((y * size.X) + x) * 3) - Sum(bare, ((y * size.X) + x) * 3) > DarkerIsNoLetter)).ToList();
                var (ends, frame) = (rows.Count == 0 ? -1 : rows[^1] + 1, AimFrame.Round(camera, player.GlobalPosition).Position.Y);
                Ask(
                    [(rows.Count > 0, "words that are drawn"), (ends <= frame - 1 && frame - ends <= (down == 0 ? 30 : 40), "over the frame of the aim, and close")],
                    Text($"gui: {name.Replace("\n", " ", StringComparison.Ordinal)}, from {metres} m, {down} degrees over the middle: ends at {ends}, the frame begins at {frame:0}: "));
            }
        }

        // One whose head is over the window's upper edge, and one who is wholly over it.
        foreach (var (down, isSeen) in new[] { (40, true), (60, false) })
        {
            camera.LookAtFromPosition(new Vector3(0, 3.2f, 8), new Vector3(0, 1.4f, 0));
            camera.RotateObjectLocal(Vector3.Right, -Mathf.DegToRad(down));
            var (whole, cut) = (AimFrame.Round(camera, player.GlobalPosition), AimFrame.Within(AimFrame.Round(camera, player.GlobalPosition), world.Size));
            Ask(
                [(whole.Position.Y < 0 && whole.End.Y > 0 == isSeen, "a player at the edge"), (cut.Position.Y >= 0 && cut.Size.Y > 9 && (!isSeen || Math.Abs(cut.End.Y - whole.End.Y) < 1), "the frame in the window, and round what is seen")],
                Text($"gui: the frame at the edge, {down} degrees over the middle: ends at {cut.End.Y:0}, round the player at {whole.End.Y:0}: "));
        }

        world.QueueFree();
    }

    // From one moment straight to the next, as the match does it: what is gone may fade, but not through what has come.
    private async Task NoGhosts()
    {
        viewport.Size = ReadSize(limits.Windows[0]);
        await Picture();
        view.Still = false;
        var states = GuiStates.All.Concat(GuiStates.InTheMatch).Select(s => s.State).ToList();
        var ghosts = new List<string>();
        foreach (var (from, to) in from a in states from b in states select (a, b))
        {
            view.Show([]);
            view.Show(GuiNow.Of(from, Learned.Nothing, false), backdrop.TargetAt, backdrop.MarkedAt);
            view.Show(GuiNow.Of(to, Learned.Nothing, false), backdrop.TargetAt, backdrop.MarkedAt);
            ghosts.AddRange(view.Going.Where(g => view.Marks.Any(m => m.Box.Intersects(g.Box))).Select(g => g is WordsMark w ? w.Words : g.Name));
        }

        view.Still = true;
        view.Show([]);
        Ask([(ghosts.Count == 0, $"nothing old through what is new: {string.Join(" | ", ghosts.Distinct().Take(4))}")], Text($"gui: {states.Count * states.Count} changes from one moment to another: "));
    }

    // What is said over the open bag, and Alt, push the squares down: a pointer put on one of them is on that one wherever it is, and the
    // corners stay round what is held. That the squares moved is told each time, so that a pointer that stood still is on nothing.
    private async Task WhatIsHeldKeepsItsSquare()
    {
        const int Held = 12;

        // Pixels. What tells of a move tells of any at all, so that a smaller one than this is told and not counted, and that is red.
        const float SamePlace = 0.001f;
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], FourInARow })
        {
            viewport.Size = ReadSize(size);
            await Picture();
            var bag = BagWith(12, 5, 260) with { ChosenSlot = Held, HeldSlot = Held };
            var heard = bag with { Notice = From(GuiSide.Left) };
            view.Show(GuiNow.Of(bag, GuiNow.LearnedOf(heard), false));
            var (on, round, tops, told, moves) = (new List<string>(), new List<string>(), new HashSet<float>(), 0, 0);
            void Tell()
            {
                told++;
            }

            view.SquaresMove += Tell;
            foreach (var (state, learned, alt) in new[] { (heard, GuiNow.LearnedOf(heard), false), (heard, Learned.Nothing, false), (bag, Learned.Nothing, true), (bag, GuiNow.LearnedOf(heard), false) })
            {
                var before = view.Places!.Bag.Top;
                view.Show(GuiNow.Of(state, learned, alt));
                moves += Math.Abs(view.Places!.Bag.Top - before) < SamePlace ? 0 : 1;
                on.Add(Text($"{view.SlotAt(MiddleOf(HeldOver))}"));
                round.AddRange(view.Marks.OfType<CornerMark>().Where(m => m.Part == GuiPart.Bag).Select(m => Text($"{view.SlotAt(m.Box.GetCenter())}")));
                tops.Add(view.Places!.Bag.Top);
            }

            view.SquaresMove -= Tell;
            view.Show([]);
            Ask(
                [(tops.Count > 1, "squares that move"), (on.TrueForAll(o => o == Text($"{HeldOver}")), Text($"the pointer on square {HeldOver} all the time")), (round.Count == 4 * on.Count && round.TrueForAll(o => o == Text($"{Held}")), "four corners round the held one all the time"), (told == moves && moves > 0, Text($"told of {moves} moves and not {told}"))],
                Text($"gui: {size}, the bag pushed to {tops.Count} places: the pointer is on {string.Join(", ", on)}: "));
        }
    }

    // A pointer put on every square of both sides and on the line that throws away, as the hand puts it there. That line is there only while
    // something is held, and nothing moves for it; what opens or shuts moves the squares.
    private async Task PointerReachesAll()
    {
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow })
        {
            viewport.Size = ReadSize(size);
            await Picture();
            view.Show(GuiNow.Of(WithTheSilo with { HeldSlot = 1 }, Learned.Nothing, false));
            var all = Enumerable.Range(0, Backpack.Slots).Concat(Enumerable.Range(0, Silo.Squares).Select(i => Spots.BoxFirst - i)).Append(Spots.Throw).Append(Spots.TakeAll).ToList();
            var missed = all.Where(s => MiddleOf(s) is var at && (view.SlotAt(at) != s || !view.IsOnWindow(at) || !new Rect2(Vector2.Zero, viewport.Size).HasPoint(at))).ToList();
            var isThere = view.Places!.Throw is not null;
            view.Show(GuiNow.Of(WithTheSilo, Learned.Nothing, false));
            var beside = view.Marks.OfType<WordsMark>().Where(m => m.Part == GuiPart.Bag && !view.IsOnWindow(m.Box.GetCenter())).Select(m => m.Words).ToList();
            view.Show(GuiNow.Of(WithTheSilo with { HeldSlot = 1 }, Learned.Nothing, false));
            var (moved, letGoAt) = (0, MiddleOf(HeldBeside));
            void Tell()
            {
                moved++;
            }

            view.SquaresMove += Tell;
            view.Show(GuiNow.Of(WithTheSilo, Learned.Nothing, false));
            var isGone = view.Places!.Throw is null;
            var stays = view.SlotAt(letGoAt) == HeldBeside && moved == 0;
            view.Show(GuiNow.Of(WithTheSilo with { Beside = null }, Learned.Nothing, false));
            var isTold = moved == 1;
            view.SquaresMove -= Tell;
            view.Show([]);
            Ask(
                [(missed.Count == 0, $"every place reached: not {string.Join(", ", missed)}"), (isThere && isGone, "where to throw only while something is held"), (stays, "all where it was when it was let go"), (isTold, "told that the silo has shut"), (beside.Count == 0, $"all its words its own: not {string.Join(" | ", beside)}")],
                Text($"gui: {size}, the pointer on each of {all.Count} places: "));
        }
    }

    // One lets go of a thing over the line that throws away, and the question comes: neither button is there, nor within a hand's shake of it,
    // for a second press in a hurry. Both can be reached, and nothing behind the question; and what comes is told as a move, so that a pointer
    // that stood still is on nothing.
    private async Task NoButtonLiesWhereTheDragEnded()
    {
        foreach (var (size, (state, thing)) in from size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow } from ask in Questions() select (size, ask))
        {
            viewport.Size = ReadSize(size);
            await Picture();
            view.Show(GuiNow.Of(state with { HeldSlot = 1 }, Learned.Nothing, false));
            var there = view.Places!;
            var ended = there.Throw is null ? default : EdgesOf(Spots.Throw);
            var told = 0;
            void Tell()
            {
                told++;
            }

            view.SquaresMove += Tell;
            view.Show(GuiNow.Of(state with { ThrowsAway = thing }, Learned.Nothing, false));
            view.SquaresMove -= Tell;
            var (confirm, decline) = (EdgesOf(Spots.Confirm), EdgesOf(Spots.Decline));
            var near = new[] { confirm, decline }.Where(b => b.Grow(new GuiSizes(viewport.Size).KeyGap).Intersects(ended)).Count();
            var apart = new[] { (confirm, Spots.Confirm), (decline, Spots.Decline) }.All(b => view.SlotAt(b.Item1.GetCenter()) == b.Item2 && view.IsOnWindow(b.Item1.GetCenter()));
            var behind = Enumerable.Range(0, Backpack.Slots).Where(s => there.Bag.Of(s) is var (left, top, right, bottom) && view.SlotAt(new Vector2(left + right, top + bottom) / 2) is { } on && !Spots.IsButton(on)).ToList();
            view.Show([]);
            Ask(
                [(ended.HasArea(), "where to throw it"), (near == 0, "no button where the thing was let go"), (apart, "both buttons reached"), (behind.Count == 0, $"nothing behind the question: {string.Join(", ", behind)}"), (told == 1, "told that the question has come")],
                Text($"gui: {size}, the question {(state.Beside is null ? "over the bag" : "over the bag and the silo")}, {Math.Abs(ended.Position.Y - confirm.End.Y):0} px from where the thing was let go: "));
        }
    }

    // With things in all the squares and with few, over the bag alone and over the silo too.
    private static (GuiState State, BagSlotHere Thing)[] Questions()
    {
        var (full, tool, cassette) = (BagWith(12, 5, 260) with { ChosenSlot = 1 }, new BagSlotHere(1, GearThings.TestTool, 1, 0), new BagSlotHere(1, CellThings.Cassette, 1, 7_000));
        return [(WithTheSilo, cassette), (WithTheSilo with { Beside = null }, cassette), (full with { Beside = FullSilo }, tool), (full, tool)];
    }

    // A square that the question only touches does not look empty: every word that is clear of it is read as before. And the corners round the
    // square of what the question is about are whole or not there, whichever square it is: beside the question as they are without it.
    private async Task WhatIsBesideTheQuestionIsStillRead()
    {
        foreach (var (size, (state, thing)) in from size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow } from ask in Questions() select (size, ask))
        {
            viewport.Size = ReadSize(size);
            await Picture();
            List<WordsMark> InSquares() => [.. view.Marks.OfType<WordsMark>().Where(m => m.Part == GuiPart.Bag && m.Name.Contains("slot ", StringComparison.Ordinal))];
            view.Show(GuiNow.Of(state, Learned.Nothing, false));
            var before = InSquares();
            int Corners() => view.Marks.Count(m => m is CornerMark && m.Part == GuiPart.Bag);
            var (lost, loose, clear, round) = (new List<string>(), new List<int>(), 0, 0);
            for (var chosen = 0; chosen < Backpack.Slots; chosen++)
            {
                view.Show(GuiNow.Of(state with { ChosenSlot = chosen }, Learned.Nothing, false));
                var alone = Corners();
                view.Show(GuiNow.Of(state with { ThrowsAway = thing with { Index = chosen }, ChosenSlot = chosen }, Learned.Nothing, false));
                var ground = view.Marks.OfType<VeilMark>().Single().Box;
                var (now, corners) = (InSquares(), Corners());
                clear = before.Count(m => !m.Box.Intersects(ground));
                lost = [.. before.Where(m => !m.Box.Intersects(ground) && !now.Exists(n => n.Name == m.Name && n.Box == m.Box)).Select(m => m.Words)];
                if (corners != (EdgesOf(chosen).Intersects(ground) ? 0 : alone))
                {
                    loose.Add(chosen);
                }

                round += corners == 4 ? 1 : 0;
            }

            view.Show([]);
            Ask(
                [(lost.Count == 0, $"every word clear of the question: {string.Join(" | ", lost)}"), (loose.Count == 0, $"the corners whole beside it, and none by a square under it: {string.Join(", ", loose)}")],
                Text($"gui: {size}, beside the question {clear} of the squares' {before.Count} words are clear of it, and {round} squares have their corners: "));
        }
    }

    private Rect2 EdgesOf(int spot)
    {
        var (left, top, right, bottom) = view.Places!.Of(spot);
        return new Rect2(left, top, right - left, bottom - top);
    }

    // The pointer is the machine's, and no picture of the window holds it: its two shapes are drawn and kept here. The tip is what points.
    private void PointerHasItsShape()
    {
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide })
        {
            Vector2 window = ReadSize(size);
            var (free, held, tip) = (GuiPointer.Picture(window, false), GuiPointer.Picture(window, true), (Vector2I)GuiPointer.Tip(window));
            var (first, right) = (free.GetUsedRect(), held.GetUsedRect());
            Ask(
                [
                    (free.GetSize() == held.GetSize() && free.GetWidth() <= PointerAtMost && free.GetHeight() <= PointerAtMost, "both of one size that a machine takes"),
                    (free.GetPixelv(tip).A > 0.5f && tip.X - first.Position.X <= PointerEdgeAtMost && tip.Y - first.Position.Y <= PointerEdgeAtMost, "the tip where it points"),
                    (right.Size.X > first.Size.X, "a dot beside it while something is held"),
                ],
                Text($"gui: {size}, the pointer is {first.Size.X} x {first.Size.Y}, and {right.Size.X} x {right.Size.Y} with something held: "));
            if (outFolder is not null)
            {
                DirAccess.MakeDirRecursiveAbsolute(outFolder);
                free.SavePng($"{outFolder}/{size}-pointer.png");
                held.SavePng($"{outFolder}/{size}-pointer-holds.png");
            }
        }
    }

    // What the pointer in the world is on, said beside it: in every corner of the window and in its middle the words are whole, inside it, beside the
    // arrow and read on every ground; and wherever the pointer goes on a full screen they stand on no other words.
    private async Task TheNameIsBesideThePointer()
    {
        const int Across = 32, Down = 18;
        var ways = new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f), (0.5f, 0.5f) };
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow })
        {
            viewport.Size = ReadSize(size);
            await Picture();
            Vector2 window = viewport.Size;
            var (lost, least) = (new List<string>(), (Contrast: double.PositiveInfinity, Words: string.Empty, Behind: GuiBehind.Moment));
            foreach (var says in new[] { GuiWords.TheBoard, GuiWords.NameOf(1) + "\n" + GuiWords.LiesThere(true) })
            {
                foreach (var (x, y) in ways)
                {
                    view.Show([]);
                    var at = (new Vector2(x, y) * (window - Vector2.One)).Round();
                    var isShown = view.ShowPointed(says, at);
                    var words = view.Marks.OfType<WordsMark>().OrderBy(w => w.Box.Position.Y).ToList();
                    var arrow = new Rect2(at, new GuiSizes(window).Arrow);
                    if (!isShown || !words.Select(w => w.Words).SequenceEqual(says.Split('\n')) || words.Exists(w => !new Rect2(Vector2.Zero, window).Encloses(w.Box) || w.Box.Intersects(arrow)))
                    {
                        lost.Add(Text($"{words.Count} words at {at}"));
                    }

                    var (contrast, said, behind) = await LeastContrast(viewport.Size, 0, words, Text($"pointed {(says.Contains('\n') ? "two lines" : "one line")} {x:0.0} {y:0.0}"));
                    least = contrast < least.Contrast ? (contrast, said, behind) : least;
                }
            }

            var (stands, over) = (0, new List<string>());
            foreach (var crowd in Crowded.Select(c => c.State).Append(WithTheSilo))
            {
                view.Show(GuiNow.Of(crowd, Learned.Nothing, false), backdrop.TargetAt, backdrop.MarkedAt);
                foreach (var i in Enumerable.Range(0, Across * Down))
                {
                    stands += view.ShowPointed(GuiWords.NameOf(1) + "\n" + GuiWords.LiesThere(true), window * new Vector2((i % Across) / (Across - 1f), (i / Across) / (Down - 1f))) ? 1 : 0;
                    if (Collides(viewport.Size) is { } collides)
                    {
                        over.Add(collides);
                    }
                }
            }

            // One points at the marked one again: its corners are lines, and no words stand on them.
            view.Show(GuiNow.Of(GuiStates.AfterAClick[0].State with { Target = new(2, 0) }, Learned.Nothing, false), backdrop.TargetAt, backdrop.MarkedAt);
            var struck = new List<string>();
            foreach (var box in new[] { backdrop.TargetAt, backdrop.MarkedAt })
            {
                var isShown = view.ShowPointed(GuiWords.NameOf(1), box.GetCenter().Round());
                var words = view.Marks.OfType<WordsMark>().Where(w => w.Part == GuiPart.Pointed).ToList();
                if (!isShown || view.Marks.OfType<CornerMark>().Any(c => words.Exists(w => w.Box.Intersects(new Rect2(c.Corner, Vector2.Zero).Expand(c.From)) || w.Box.Intersects(new Rect2(c.Corner, Vector2.Zero).Expand(c.To)))))
                {
                    struck.Add(Text($"{box}"));
                }
            }

            view.ShowPointed(null, Vector2.Zero);
            var gone = !view.Marks.Concat(view.Going).Any(m => m.Part == GuiPart.Pointed);
            view.Show([]);
            Ask(
                [(lost.Count == 0, $"whole, in the window and beside the arrow: {string.Join(", ", lost)}"), (least.Contrast >= limits.ContrastAtLeast, Text($"contrast at least {limits.ContrastAtLeast}")), (over.Count == 0, $"on no other words: {string.Join(", ", over.Distinct().Take(3))}"), (stands > 0, "words on a full screen"), (struck.Count == 0, $"clear of the corners round the one it is of: {string.Join(", ", struck)}"), (gone, "gone at once")],
                Text($"gui: {size}, the name beside the pointer: contrast {least.Contrast:0.00} ({least.Behind}: {least.Words}), {stands} of {(Crowded.Length + 1) * Across * Down} places on full screens have room for it: "));
        }
    }

    // Round the thing and, with the bag open, the person: four corners each, long enough to be seen however far off it is, and beside them no word and no number. They stand
    // under the windows: no corner is on one, and those beside it are left.
    private async Task CornersAreRoundWhatIsMarked()
    {
        var (person, thing) = ("person's corner ", "thing's corner ");
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow })
        {
            viewport.Size = ReadSize(size);
            await Picture();
            var sizes = new GuiSizes(viewport.Size);
            var (few, onWindow, said, whole, cut) = (new List<string>(), 0, 0, 0, 0);
            foreach (var state in new[] { GuiStates.AfterAClick[3].State, GuiStates.AfterAClick[4].State, GuiStates.InTown.First(s => s.State.BagOpen).State with { Target = new(2, 72), Marked = GuiStates.AfterAClick[0].State.Marked } })
            {
                view.Show([]);
                view.Show(GuiNow.Of(state, Learned.Nothing, false));
                said += view.Marks.Count(m => m.Part is GuiPart.Marked or GuiPart.Target);
                var window = view.Marks.Where(m => m.Part == GuiPart.Bag).Select(m => m.Box).Aggregate((a, b) => a.Merge(b));

                // Beside the windows in the window's lowest corner at the right, the one as small as it ever is; and then half under what is open.
                var (small, large) = (Vector2.One * 24, Vector2.One * 24 * 3);
                foreach (var (at, isHalf) in new[] { (((Vector2)viewport.Size) - (large * 1.5f), false), (new Vector2(window.End.X - (large.X / 2), window.Position.Y + sizes.PartGap), true) })
                {
                    view.Show(GuiNow.Of(state, Learned.Nothing, false), new Rect2(at, large), new Rect2(at, isHalf ? large : small));
                    var corners = view.Marks.OfType<CornerMark>().Where(c => c.Part == GuiPart.Marked).ToList();
                    onWindow += corners.Count(c => view.IsOnWindow(c.Corner) || view.IsOnWindow(c.From) || view.IsOnWindow(c.To));
                    said += view.Marks.Count(m => m.Part == GuiPart.Target || (m.Part == GuiPart.Marked && m is not CornerMark));
                    foreach (var named in new[] { person, thing })
                    {
                        var its = corners.Where(c => c.Name.StartsWith(named, StringComparison.Ordinal)).ToList();
                        whole += isHalf ? 0 : its.Count;
                        cut += isHalf ? its.Count : 0;
                        if (its.Count != (isHalf ? 2 : 4) || its.Exists(c => c.Tone != (named == person ? GuiTone.White : GuiTone.Dimmed) || c.Corner.DistanceTo(c.From) < sizes.SmallGap - 1 || c.Corner.DistanceTo(c.To) < sizes.SmallGap - 1))
                        {
                            few.Add(Text($"{named}{(isHalf ? "half under the windows" : "beside them")}: {its.Count}"));
                        }
                    }
                }
            }

            view.Show([]);
            Ask(
                [(few.Count == 0, $"four beside the windows and two half under them, of the right tone and length: {string.Join(", ", few)}"), (onWindow == 0, Text($"none on a window: {onWindow}")), (said == 0, "nothing but the corners, and none round what is not seen")],
                Text($"gui: {size}, the corners round a marked person and a marked thing beside what is open: {whole} beside it, {cut} of those half under it: "));
        }
    }

    // Wherever a marked thing is seen, small or middling, beside and behind the words of the card it has two corners at least, and none of them on what is read; at places between the pixels too. The place with
    // the most of its own four corners on the words is drawn.
    private async Task TheCardLeavesTwoCorners()
    {
        const int Across = 64, Down = 36;
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow })
        {
            viewport.Size = ReadSize(size);
            backdrop.Show(GuiStates.AfterAClick[1].Still, GuiBehind.Moment);
            Vector2 window = viewport.Size;
            var card = GuiNow.Of(GuiStates.AfterAClick[1].State, Learned.Nothing, false);
            var (least, few, onWords, worst) = (4, 0, 0, (Hidden: -1, At: default(Rect2)));
            foreach (var frame in new[] { new Vector2(36, 36), new Vector2(70, 50), new Vector2(110, 70) })
            {
                foreach (var i in Enumerable.Range(0, Across * Down))
                {
                    var at = new Rect2((window - frame) * new Vector2((i % Across) / (Across - 1f), (i / Across) / (Down - 1f)), frame);
                    view.Show(card, default, at);
                    var read = view.Marks.Where(m => m is WordsMark or KeyMark).Select(m => m.Box).ToList();
                    var corners = view.Marks.OfType<CornerMark>().Where(m => m.Part == GuiPart.Marked).ToList();
                    onWords += corners.Count(m => read.Exists(b => b.Intersects(m.Box)));
                    few += corners.Count < 2 ? 1 : 0;
                    least = Math.Min(least, corners.Count);
                    var hidden = new[] { at.Position, at.End, new Vector2(at.Position.X, at.End.Y), new Vector2(at.End.X, at.Position.Y) }.Count(p => read.Exists(b => b.HasPoint(p)));
                    worst = hidden > worst.Hidden ? (hidden, at) : worst;
                }
            }

            view.Show(card, default, worst.At);
            var drawn = await Picture();
            if (outFolder is not null)
            {
                DirAccess.MakeDirRecursiveAbsolute(outFolder);
                drawn.SavePng($"{outFolder}/{size}-marked-behind-the-card.png");
            }

            view.Show([]);
            Ask(
                [(few == 0, Text($"two corners at least everywhere: fewer at {few} places")), (onWords == 0, Text($"none on words or a key: {onWords}"))],
                Text($"gui: {size}, the corners round a marked thing walked over the card: at least {least} at {3 * Across * Down} places, the worst at {worst.At}: "));
        }
    }

    // The middle of a square, or of the line that throws away.
    private Vector2 MiddleOf(int spot) => EdgesOf(spot).GetCenter();

    // What hangs at the pointer is whole and beside the arrow and its dot wherever the pointer is, on what is read there too: it goes with the hand.
    private async Task WhatHangsIsInTheWindow()
    {
        const int Across = 32, Down = 18, MeasuredEvery = 97;
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow })
        {
            viewport.Size = ReadSize(size);
            await Picture();
            Vector2 window = viewport.Size;
            var sizes = new GuiSizes(window);
            var (lost, least) = (new List<string>(), (Contrast: double.PositiveInfinity, Words: string.Empty, Behind: GuiBehind.Moment));
            view.Show(GuiNow.Of(BagWith(12, 5, 260) with { Beside = FullSilo, ChosenSlot = 12 }, Learned.Nothing, false));
            foreach (var says in new[] { GuiWords.AtThePointer(new(0, null, 1, 0), Silo.Ore), GuiWords.AtThePointer(new(0, GearThings.TestTool, 1, 0), 10) })
            {
                foreach (var i in Enumerable.Range(0, Across * Down))
                {
                    var at = ((window - Vector2.One) * new Vector2((i % Across) / (Across - 1f), (i / Across) / (Down - 1f))).Round();
                    view.ShowHangs(says, at);
                    var (ground, words) = (view.Marks.OfType<VeilMark>().Single(m => m.Part == GuiPart.Pointed), view.Marks.OfType<WordsMark>().Single(m => m.Part == GuiPart.Pointed));
                    var arrow = new Rect2(at, sizes.Arrow + new Vector2(sizes.Dot, sizes.Dot / 2));
                    if (words.Words != says || !new Rect2(Vector2.Zero, window).Encloses(ground.Box) || !ground.Box.Encloses(words.Box) || ground.Box.Intersects(arrow) || !(ground.OnTop && words.OnTop))
                    {
                        lost.Add(Text($"\"{says}\" at {at}"));
                    }

                    if (i % MeasuredEvery == 0)
                    {
                        var (contrast, said, behind) = await LeastContrast(viewport.Size, 0, [words], Text($"hangs {says} {i}"));
                        least = contrast < least.Contrast ? (contrast, said, behind) : least;
                    }
                }
            }

            view.ShowHangs(null, Vector2.Zero);
            var gone = !view.Marks.Concat(view.Going).Any(m => m.Part == GuiPart.Pointed);
            view.Show([]);
            Ask(
                [(lost.Count == 0, $"whole, in the window, on its ground and beside the arrow: {string.Join(", ", lost.Take(4))}"), (least.Contrast >= limits.ContrastAtLeast, Text($"contrast at least {limits.ContrastAtLeast}")), (gone, "gone at once")],
                Text($"gui: {size}, what hangs at the pointer: contrast {least.Contrast:0.00} ({least.Behind}: {least.Words}): "));
        }
    }

    // Whatever is typed the slider and the buttons are where they were, so that nothing goes from under the hand; and a pointer on each of them is on that one, and on no square behind.
    private async Task TheWindowStandsStillWhileOneTypes()
    {
        foreach (var size in new[] { limits.Windows[0], limits.Windows[^1], SideBySide, FourInARow })
        {
            viewport.Size = ReadSize(size);
            await Picture();
            view.Show(GuiNow.Of(WithTheSilo with { ChosenSlot = Spots.BoxFirst }, Learned.Nothing, false));
            var (told, stood, missed) = (0, new HashSet<BagSplit>(), new List<int>());
            void Tell()
            {
                told++;
            }

            view.SquaresMove += Tell;
            foreach (var typed in new[] { "13", "1", "25", "888", "1000", "0", string.Empty })
            {
                view.Show(GuiNow.Of(WithTheSilo with { ChosenSlot = Spots.BoxFirst, Asks = new(Spots.BoxFirst, Silo.Ore, typed) }, Learned.Nothing, false));
                stood.Add(view.Places!.Splits!);
                missed.AddRange(new[] { Spots.Ok, Spots.Cancel, Spots.Slider }.Where(s => view.SlotAt(MiddleOf(s)) != s || !view.IsOnWindow(MiddleOf(s))));
                missed.AddRange(Enumerable.Range(0, Backpack.Slots).Where(s => view.SlotAt(MiddleOf(s)) is { } on && !Spots.IsButton(on)));
            }

            view.SquaresMove -= Tell;
            var box = stood.First().Box;

            // The longest that is said of what it is asked of: ore and a full pile, out of the bag and into it when it is the heaviest.
            var (gap, wide) = (new GuiSizes(viewport.Size).ThingGap, new List<string>());
            foreach (var (spot, count) in new[] { (Spots.BoxFirst, Silo.Ore), (Spots.BoxFirst - 2, 10), (13, 5), (14, 250) })
            {
                view.Show(GuiNow.Of(BagWith(12, 5, 260) with { Beside = FullSilo with { Stays = RestStays.None }, ChosenSlot = spot, Asks = new(spot, count, Text($"{count}")) }, Learned.Nothing, false));
                var over = view.Places!.Splits!.Box;
                var words = view.Marks.OfType<WordsMark>().Where(m => m.Name.StartsWith("asks fact", StringComparison.Ordinal)).ToArray();
                wide.AddRange(words.Length == 2 ? words.Where(m => m.Box.Position.X < over.Left + gap || m.Box.End.X > over.Left + over.Width - gap).Select(m => m.Words) : [Text($"{words.Length} facts of {spot}")]);
            }

            view.Show([]);
            Ask(
                [(stood.Count == 1 && told == 1, Text($"the same place for every number: {stood.Count} places, told {told} times")), (missed.Count == 0, $"all three reached and nothing behind them: {string.Join(", ", missed.Distinct())}"), (wide.Count == 0, $"what it is asked of is whole within it: {string.Join(", ", wide)}")],
                Text($"gui: {size}, the window that asks how many, {box.Width:0} x {box.High:0}: "));
        }
    }

    private async Task MeasureAll(Vector2I size, string name, int moment, GuiState state)
    {
        // A moment with Alt held is the same for everybody.
        viewport.Size = size;
        foreach (var told in Enum.GetValues<Told>().Where(t => t == Told.Alt || !GuiStates.All[moment].More))
        {
            await MeasureOne(size, name, moment, state, told);
        }
    }

    private async Task MeasureOne(Vector2I size, string name, int moment, GuiState state, Told told)
    {
        if (!half.TakesNext())
        {
            return;
        }

        var alt = told == Told.Alt || GuiStates.All[moment].More;
        var items = GuiNow.Of(state, told == Told.Known ? GuiNow.LearnedOf(state) : Learned.Nothing, alt);
        backdrop.Show(moment, GuiBehind.Moment);
        view.Show(items, backdrop.TargetAt, backdrop.MarkedAt);
        view.PointsAt = state.Asks is not null ? (name.EndsWith(AndOver, StringComparison.Ordinal) ? Spots.Ok : null)
            : state.ThrowsAway is not null ? (name.EndsWith(AndOver, StringComparison.Ordinal) ? Spots.Confirm : null)
            : state.HeldSlot is null ? (name.EndsWith(AndOver, StringComparison.Ordinal) ? Spots.TakeAll : null) : name.EndsWith(AndOver, StringComparison.Ordinal) ? Spots.Throw : state.Beside is null ? HeldOver : HeldBeside;

        // What hangs is on its way to an empty square of the other side.
        view.ShowHangs(GuiNow.AtThePointer(state), state.Hangs is { } hangs ? MiddleOf(Spots.IsInBag(hangs.Spot) ? HeldBeside : HeldOver) : default);

        view.LeaveOut([.. limits.CoveredLeavesOut.Select(PartOf)]);
        var covered = await Covered(moment);
        view.LeaveOut([.. Enum.GetValues<GuiPart>().Where(p => p != GuiPart.Abilities)]);
        double? resting = told == Told.Known && items.Any(i => i.Kind == GuiKind.Dots) ? await Covered(moment) : null;
        view.LeaveOut();

        var over = OverTheFigure(size, items.Any(i => i.OverOneWhoLies) ? Lying : Figures);

        // A lone stop or comma is no word: it is too small to be drawn in its full colour.
        var words = view.Marks.OfType<WordsMark>().Where(w => w.Words.Any(char.IsLetterOrDigit)).ToList();
        var least = await LeastContrast(size, moment, words, $"{told.ToString().ToLowerInvariant()}-{name}");
        Judge(size, $"{told.ToString().ToLowerInvariant(),-5} {name,-34}", (told, alt), items, (covered, resting, over), words, least);
    }

    // How much of the figure the card stands over, in the camera where it is most.
    private (double Percent, string Camera) OverTheFigure(Vector2I size, (string Name, bool IsRight, Rect2 At)[] figures)
    {
        var most = (Percent: 0.0, Camera: "none");
        foreach (var (name, isRight, at) in figures.Where(f => size.X > size.Y || !f.Name.StartsWith(Close, StringComparison.Ordinal)))
        {
            view.FigureIsRight = isRight;
            var figure = new Rect2((size.X / 2f) + (at.Position.X * size.Y), at.Position.Y * size.Y, at.Size * size.Y);
            var percent = 100.0 * view.Marks.Where(m => m.Part == GuiPart.Doing && m is WordsMark or KeyMark or LineMark).Sum(m => figure.Intersection(m.Box).Area) / figure.Area;
            most = percent > most.Percent ? (percent, name) : most;
        }

        view.FigureIsRight = false;
        return most;
    }

    // The words that stand out least from what is behind them, over all the grounds. The first picture is kept.
    private async Task<(double Contrast, string Words, GuiBehind Behind)> LeastContrast(Vector2I size, int moment, List<WordsMark> words, string name)
    {
        var least = (Contrast: double.PositiveInfinity, Words: string.Empty, Behind: GuiBehind.Moment);
        plain.Visible = false;
        foreach (var behind in limits.ContrastIsMeasuredOver.Select(GroundOf))
        {
            backdrop.Show(moment, behind);
            var whole = await Picture();
            if (behind == GuiBehind.Moment && outFolder is not null)
            {
                DirAccess.MakeDirRecursiveAbsolute(outFolder);
                whole.SavePng($"{outFolder}/{size.X}x{size.Y}-{name.Replace(' ', '-').Replace("'", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal)}.png");
            }

            view.WithoutWords = true;
            var without = await Picture();
            view.WithoutWords = false;
            foreach (var mark in words)
            {
                var contrast = Contrast(whole.GetData(), without.GetData(), size, mark.Box);
                if (contrast < least.Contrast)
                {
                    least = (contrast, mark.Words, behind);
                }
            }
        }

        return least;
    }

    private void Judge(
        Vector2I size,
        string name,
        (Told Told, bool Alt) seen,
        IReadOnlyList<GuiItem> items,
        (double Covered, double? Resting, (double Percent, string Camera) Over) share,
        List<WordsMark> words,
        (double Contrast, string Words, GuiBehind Behind) least)
    {
        var (told, alt) = seen;
        var (covered, resting, over) = share;
        var smallest = words.Select(w => w.Pixels).DefaultIfEmpty(0).Min();
        var things = GuiNow.Things(items);
        var most = items.Select(i => i.Words).DefaultIfEmpty(0).Max();
        var collides = Collides(size) ?? CollidesAtTheLeft(size);
        var unsaid = Unsaid(items);
        var struck = OnALine() ?? OnALineAtTheLeft();
        var coveredAtMost = alt ? limits.CoveredWithAltAtMostPercent
            : told == Told.Known ? limits.CoveredKnownAtMostPercent : limits.CoveredFirstTimesAtMostPercent;
        var line = Text(
            $"gui: {size.X}x{size.Y} {name} things {things}  words {most,2}  covered {covered,4:0.0} %{(items.Any(i => i.Kind == GuiKind.Bag) ? " beside the bag" : string.Empty)}{(resting is null ? string.Empty : $" (at rest {resting:0.00} %)")}{(over.Percent > 0 ? $"  over the player {over.Percent:0.0} % ({over.Camera})" : string.Empty)}  text {smallest} px  contrast {(words.Count == 0 ? "-" : $"{least.Contrast:0.00} ({least.Behind}: {least.Words})")}: ");
        var textAtLeast = (int)Math.Floor(limits.TextAtLeastPixels * new GuiSizes(size).Scale);
        Ask(
            [
                (alt || things <= limits.ThingsAtMost, $"at most {limits.ThingsAtMost} things"),
                (most <= (told == Told.Known && !alt ? limits.CardWordsKnownAtMost : limits.CardWordsFirstTimesAtMost), "too many words"),
                (covered <= coveredAtMost, Text($"at most {coveredAtMost} % covered")),
                (resting is null || resting <= limits.RestingMarksAtMostPercent, Text($"at most {limits.RestingMarksAtMostPercent} % at rest")),
                (words.Count == 0 || smallest >= textAtLeast, $"text at least {textAtLeast} px"),
                (collides is null, $"words on words, or outside the window: {collides}"),
                (unsaid is null, $"every word is drawn: \"{unsaid}\" is not"),
                (struck is null, $"no line of the bag through words: \"{struck}\" has one"),
                (over.Percent <= OverTheFigureAtMostPercent, Text($"the card over the player: {over.Percent:0.0} % of the figure, {over.Camera}")),
                (least.Contrast >= limits.ContrastAtLeast, Text($"contrast at least {limits.ContrastAtLeast}")),
            ],
            line);
    }

    // The first title or fact, of what is said at the top and at the left, or the bag's reasons where nothing else has their place,
    // that is not on the screen; null when all are. Two things whose marks have the same names lose the first of them.
    private string? Unsaid(IReadOnlyList<GuiItem> items)
    {
        var drawn = view.Marks.OfType<WordsMark>().Select(w => w.Words).ToList();
        if (items.FirstOrDefault(i => i.Kind == GuiKind.Bag)?.Why is { } why && !items.Any(i => i.Kind == GuiKind.Countdown || i.Slot == Spots.Throw)
            && !view.Marks.Any(m => m.Part == GuiPart.Bag && m.Name == "why 0"))
        {
            return why;
        }

        return items.Where(i => i.Kind is GuiKind.Notice or GuiKind.Word or GuiKind.Self)
            .SelectMany(i => i.Facts.Prepend(i.Title))
            .FirstOrDefault(said => !drawn.Exists(w => w.Contains(said, StringComparison.Ordinal)));
    }

    // The first words in the open bag, or of what counts beside it, that a line of the bag goes through; null when none are. The
    // squares are made of lines, so a name that is not whole inside its square is among them. The squares' lines are under the question's ground.
    private string? OnALine()
    {
        var lines = view.Marks.Where(m => m is LineMark && m.Part == GuiPart.Bag).ToList();
        return view.Marks.OfType<WordsMark>().FirstOrDefault(w => w.Part is GuiPart.Bag or GuiPart.Doing && lines.Exists(l => l.OnTop == w.OnTop && l.Box.Intersects(w.Box)))?.Words;
    }

    private string? OnALineAtTheLeft()
    {
        view.FigureIsRight = true;
        var struck = OnALine();
        view.FigureIsRight = false;
        return struck is null ? null : struck + ", over the left shoulder";
    }

    // The same with the camera over the left shoulder, where the card stands on the figure's other side.
    private string? CollidesAtTheLeft(Vector2I size)
    {
        view.FigureIsRight = true;
        var collides = Collides(size);
        view.FigureIsRight = false;
        return collides is null ? null : collides + ", over the left shoulder";
    }

    // The question's ground lies on no words but those that are its own: the squares' are left out under it.
    private string? Collides(Vector2I size) =>
        Collides([.. view.Marks.Where(m => m is WordsMark or KeyMark)], size)
        ?? view.Marks.OfType<VeilMark>().SelectMany(v => view.Marks.OfType<WordsMark>().Where(w => !w.OnTop && w.Box.Intersects(v.Box))).Select(w => $"\"{w.Words}\" under the question").FirstOrDefault();

    // The first words that are outside the window, or on others or on a key other than their own; null when none are.
    private static string? Collides(List<GuiMark> marks, Vector2 size)
    {
        static string Of(GuiMark mark) => mark is WordsMark words ? words.Words : mark.Name;
        foreach (var mark in marks)
        {
            if (!new Rect2(Vector2.Zero, size).Encloses(mark.Box))
            {
                return $"\"{Of(mark)}\" at {mark.Box}";
            }

            if (marks.Find(o => o != mark && o.Box.Intersects(mark.Box) && !IsOnItsKey(mark, o) && !IsOnItsKey(o, mark)) is { } other)
            {
                return $"\"{Of(mark)}\" on \"{Of(other)}\"";
            }
        }

        return null;
    }

    private static bool IsOnItsKey(GuiMark letter, GuiMark key) => letter.Part == key.Part && letter.Name == key.Name + " letter";

    private static GuiBehind GroundOf(string name) =>
        Grounds.TryGetValue(name, out var ground) ? ground : throw new InvalidDataException($"no ground is called \"{name}\"");

    private static GuiPart PartOf(string name) =>
        name == TheBag ? GuiPart.Bag : throw new InvalidDataException($"\"{name}\" cannot be left out");

    private static int MomentOf(string name)
    {
        var at = GuiStates.All.ToList().FindIndex(s => s.Name == name);
        return at >= 0 ? at : throw new InvalidDataException($"no moment is called \"{name}\"");
    }

    private void Ask((bool Holds, string Number)[] numbers, string line)
    {
        var breaks = numbers.Where(n => !n.Holds).Select(n => n.Number).ToList();
        broken += breaks.Count == 0 ? 0 : 1;
        GD.Print(line + (breaks.Count == 0 ? "ok" : "BREAKS " + string.Join(", ", breaks)));
    }

    // The share of the picture, in per cent, where the world is hidden, over the ground where it is most.
    private async Task<double> Covered(int moment)
    {
        view.WithoutShadow = true;
        plain.Visible = true;
        plain.Color = GuiStyle.Plain(light: false);
        var black = (await Picture()).GetData();
        plain.Color = GuiStyle.Plain(light: true);
        var white = (await Picture()).GetData();
        plain.Visible = false;

        var most = 0;
        var from = (float)limits.CoveredCountsFromPercent / 100;
        foreach (var behind in limits.CoveredIsMeasuredOver.Select(GroundOf))
        {
            backdrop.Show(moment, behind);
            view.WithoutInk = true;
            view.WithoutShadow = true;
            var bare = (await Picture()).GetData();
            view.WithoutShadow = false;
            var dark = (await Picture()).GetData();
            view.WithoutInk = false;
            var hidden = 0;
            for (var i = 0; i < black.Length; i += 3)
            {
                var shows = (Sum(white, i) - Sum(black, i)) / (3f * 255f);
                hidden += 1 - shows >= from || Sum(dark, i) <= Sum(bare, i) * (1 - from) ? 1 : 0;
            }

            most = Math.Max(most, hidden);
        }

        return 100.0 * most / (black.Length / 3);
    }

    private static int Sum(byte[] picture, int at) => picture[at] + picture[at + 1] + picture[at + 2];

    private Task<Image> Picture() => Picture(viewport);

    private async Task<Image> Picture(SubViewport viewport)
    {
        viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var picture = viewport.GetTexture().GetImage();
        picture.Convert(Image.Format.Rgb8);
        return picture;
    }

    // The words' own light is what the most inked twentieth of their pixels have; thin strokes never reach their colour.
    // Their ground is the pixels under the letters and close to them.
    private static double Contrast(byte[] whole, byte[] without, Vector2I size, Rect2 box)
    {
        var from = new Vector2I(Math.Max(0, (int)box.Position.X), Math.Max(0, (int)box.Position.Y));
        var to = new Vector2I(Math.Min(size.X, (int)MathF.Ceiling(box.End.X)), Math.Min(size.Y, (int)MathF.Ceiling(box.End.Y)));
        var (wide, high) = (to.X - from.X, to.Y - from.Y);
        if (wide <= 0 || high <= 0)
        {
            return 0;
        }

        var (light, behind) = (new double[wide * high], new double[wide * high]);
        for (var i = 0; i < light.Length; i++)
        {
            var at = (((from.Y + (i / wide)) * size.X) + from.X + (i % wide)) * 3;
            (light[i], behind[i]) = (Light(whole, at), Light(without, at));
        }

        double Ink(int i) => Math.Abs(light[i] - behind[i]);
        var inked = Enumerable.Range(0, light.Length).OrderByDescending(Ink).Take(Math.Max(1, light.Length / 20)).ToList();
        var words = inked.Average(i => light[i]);
        var letters = Enumerable.Range(0, light.Length).Where(i => Ink(i) >= Ink(inked[0]) / 4).ToList();
        var least = double.PositiveInfinity;
        foreach (var letter in letters)
        {
            for (var y = Math.Max(0, (letter / wide) - CloseToLetters); y <= Math.Min(high - 1, (letter / wide) + CloseToLetters); y++)
            {
                for (var x = Math.Max(0, (letter % wide) - CloseToLetters); x <= Math.Min(wide - 1, (letter % wide) + CloseToLetters); x++)
                {
                    least = Math.Min(least, Ratio(words, behind[(y * wide) + x]));
                }
            }
        }

        return least;
    }

    private static double Ratio(double a, double b) => (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

    // Relative luminance as in WCAG 2.
    private static double Light(byte[] picture, int at) =>
        (0.2126 * Linear(picture[at])) + (0.7152 * Linear(picture[at + 1])) + (0.0722 * Linear(picture[at + 2]));

    private static double Linear(byte value)
    {
        var share = value / 255.0;
        return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
    }

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static GuiLimits ReadLimits()
    {
        var repository = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), ".."));
        string[] places =
            [Path.Combine(repository, "thresholds", "gui.json"), Path.Combine(repository, "tests", "Gametest.Rules.Tests", "Gui", "gui-limits.json")];
        var found = places.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("no thresholds/gui.json: the measuring runs from the repository");
        GD.Print($"gui: the numbers are {Path.GetRelativePath(repository, found)}");
        return GuiLimits.Read(File.ReadAllText(found));
    }

    private static Vector2I ReadSize(string text)
    {
        var parts = text.Split('x');
        return parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height)
            && width > 0 && height > 0
            ? new Vector2I(width, height)
            : throw new ArgumentException($"{SizePrefix}{text} is not a size like 1920x1080");
    }
}

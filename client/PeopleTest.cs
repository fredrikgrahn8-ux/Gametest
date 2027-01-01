using System.Diagnostics;
using System.Globalization;
using System.Text;
using Gametest.Rules;
using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Measures on the computer it runs on whether twelve people near by can have more triangles than today: in the match's own land, look and light, in the outpost's yard, the same twelve in all rows, with so many triangles each as the row
/// says (<see cref="PeopleTestForms"/>). What is judged is the time from one picture to the next with vsync off, and the judgement is <see cref="PeopleVerdict"/>'s. There is no server. The start menu opens it, and so does <c>--people-test</c>;
/// Esc goes back, and the game is as it was.
/// <para>
/// <c>--people-test=check</c> is for a machine: it shows each row for a moment, asks whether the people are as they are to be, prints what is not and ends with 1, or with 0. <c>--people-test=rows</c> measures as the page does and ends, also in a
/// window that is not in front, and with <c>--people-test-out=folder</c> it keeps a picture of each row and of the answer. Neither needs somebody at the screen, and what they measure is for nobody to judge.
/// </para>
/// </summary>
internal sealed partial class PeopleTest : Node
{
    private const string Option = "--people-test";
    private const string OutOption = "--people-test-out=";
    private const string Kept = "user://people-test.txt";

    private const int Many = 12;
    private const double SettleSeconds = 4;
    private const double CountSeconds = 12;

    // A card's driver makes its own programs of the shaders the first time that a thing is drawn, beside the pictures. So long it is waited for that none has come, and so long at the most, for each of the looks that the rows have.
    private const double CalmSeconds = 2;
    private const double MostMakingSeconds = 90;
    private const double MostArmingSeconds = 90;

    // Nobody may be so far off that the second level of detail is what is seen of him.
    private const float MostMetres = 5.2f;
    private const int MostAwry = 10;

    private const string Afternoon = "15:30";
    private const string Evening = "17:50";

    private static readonly Vector2I Size = new(1920, 1080);

    // By the players' numbers: odd ones are men, even ones women. Six in the hunter's clothes, three in the light suit and three in the medium one, both of men and women.
    private static readonly string[] Clothes = ["hunter", "hunter", "light", "light", "hunter", "hunter", "light", "medium", "hunter", "hunter", "medium", "medium"];

    private static readonly Row[] Rows =
    [
        new(PeopleVerdict.Alone, new(12_250), IsAlone: true),
        new(PeopleVerdict.Today, new(12_250)),
        new(PeopleVerdict.Fifteen, new(15_000)),
        new(PeopleVerdict.Eighteen, new(18_000)),
        new(PeopleVerdict.NewWay, new(18_000, IsNewWay: true)),
        new(PeopleVerdict.Coarse, new(12_250, IsCoarse: true)),
        new(PeopleVerdict.Dusk, new(18_000, IsNewWay: true), Hour: Evening),
        new(PeopleVerdict.TodayAgain, new(12_250)),
    ];

    private readonly PeopleTestPage page;
    private readonly List<(PeopleRow Row, double Lit, double Shaded)> measured = [];
    private readonly bool isCheck;
    private readonly bool isForMachine;
    private readonly string? folder;
    private LandAlbum? album;
    private PeopleTestForms? forms;
    private Sample? sample;
    private WindowBefore? before;
    private IReadOnlyList<string> clothesBefore = [];
    private string hour = "";
    private bool isOver;
    private double settledFor;

    public PeopleTest()
    {
        var args = OS.GetCmdlineUserArgs();
        isCheck = args.Contains(Option + "=check");
        isForMachine = isCheck || args.Contains(Option + "=rows");
        folder = args.LastOrDefault(a => a.StartsWith(OutOption, StringComparison.Ordinal))?[OutOption.Length..];
        page = new PeopleTestPage(Leave);
    }

    /// <summary>Whether the command line asks for it.</summary>
    public static bool Asked(IReadOnlyList<string> args) => args.Any(a => a == Option || a.StartsWith(Option + "=", StringComparison.Ordinal));

    public override void _Ready()
    {
        Name = nameof(PeopleTest);
        AddChild(page);
        clothesBefore = PersonDress.Said;
        before = WindowBefore.Of(GetWindow());
        _ = Run();
    }

    public override void _ExitTree() => GiveBack();

    public override void _Process(double delta) => sample?.Picture(GetViewport().GetViewportRid());

    /// <summary>Esc goes back at any time. No other key is for the land, where F4 would change the look in the middle of a row.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey key)
        {
            return;
        }

        if (key is { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
        else if (!page.IsAnswered)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private void Leave()
    {
        if (!isOver)
        {
            isOver = true;
            StartMenu.ReturnFromPeople(this);
        }
    }

    private async Task Run()
    {
        var tree = GetTree();
        var code = 1;
        try
        {
            code = isCheck ? await Check() : await Measure();
        }
        catch (Exception) when (isOver || !IsInstanceValid(this) || !IsInsideTree())
        {
            // Somebody went back to the menu meanwhile.
            return;
        }
        catch (StoppedException e)
        {
            Answer($"{(measured.Count == 0 ? "NOT STARTED" : "STOPPED")}\n{e.Message}");
        }
        catch (Exception e)
        {
            GD.PrintErr($"people-test: {e}");
            Answer($"THE TEST BROKE\nIt is the test's fault and not your computer's. Press Copy and paste it into the chat.\nWhat the computer said: {e.GetType().Name}: {e.Message}");
        }

        await Keep("answer");
        if (isForMachine)
        {
            EngineExit.Quit(tree, code, "people-test");
        }
    }

    private async Task<int> Measure()
    {
        // Before the window is changed, so that whoever has something else in front of it is told and not surprised.
        MustBeInFront(null);
        await Prepare();
        if (forms!.Faults.Count > 0)
        {
            forms.Faults.ForEach(f => GD.PrintErr($"people-test: {f}"));
            Answer(PeopleVerdict.NotMade(forms.Faults).Words);
            return 1;
        }

        await WarmUp();
        await Settle();
        for (var i = 0; i < Rows.Length; i++)
        {
            var row = Rows[i];
            var left = (int)Math.Ceiling((Rows.Length - i) * (SettleSeconds + CountSeconds));
            page.Line = $"Measuring {i + 1} of {Rows.Length}, about {left / 60}:{left % 60:00} left. Leave this window in front and touch nothing. Esc stops.";
            await Put(row);
            await Wait(SettleSeconds, row.What);
            MustBeInFront(row.What);
            sample = new Sample(GetViewport().GetViewportRid());
            await Wait(CountSeconds, row.What);
            var taken = sample;
            sample = null;
            taken.End();
            measured.Add((taken.Of(row.What), taken.Lit, taken.Shaded));
            await Keep($"row-{i}");
        }

        string words;
        var code = 0;
        try
        {
            words = PeopleVerdict.Of([.. measured.Select(m => m.Row)]).Words;
        }
        catch (ArgumentException e)
        {
            GD.PrintErr($"people-test: {e.Message}");
            words = "NO ANSWER\nThe test could not read its own numbers, so it cannot answer. It is the test's fault and not your computer's. Press Copy and paste it into the chat.";
            code = 1;
        }

        Answer(words);
        return code;
    }

    /// <summary>The window, the land and the twelve, with all the forms that the rows need.</summary>
    private async Task Prepare()
    {
        page.Line = "Loading the outpost and twelve people. It takes a minute or more the first time, and the picture may stand still. Leave this window in front and do not click. Esc stops.";
        await TakeWindow();
        PersonDress.Wear(Clothes);
        album = new LandAlbum(LandLook.Middle);
        AddChild(album);
        await PutHour(Afternoon);
        foreach (var person in album.People.Select(p => p.Person).Where(p => p?.Worn?.Slots.ContainsValue(Suit.Hunter) == true))
        {
            // Without the cap: the face and all of the hair are seen.
            person!.Worn!.Wear(person.Worn.Slots.Where(s => s.Key != GearSlot.Helmet).ToDictionary());
        }

        await NextFrame();
        forms = new PeopleTestForms();
        await forms.Make([.. album.People.Select(p => p.Person ?? throw new InvalidOperationException($"player {p.Number} is no person"))], [.. Rows.Select(r => r.Kind).Distinct()], NextFrame);
        foreach (var told in forms.Told())
        {
            GD.Print($"people-test: {told}");
        }
    }

    /// <summary>The land at this hour and the twelve in it, each with a weapon in the hands.</summary>
    private async Task PutHour(string face)
    {
        if (hour == face)
        {
            return;
        }

        hour = face;
        await album!.Show(["people", LandLooks.Word(LandLook.Middle), face, "clear", "-1850,331", "0", "unnamed", "quiet"]);
        album.StandClose();
        var clock = Stopwatch.StartNew();
        while (!album.People.All(p => p.Person is { IsArmed: true, FramesShown: > 30 }))
        {
            if (clock.Elapsed.TotalSeconds > MostArmingSeconds)
            {
                throw new TimeoutException("the twelve people never got their weapons");
            }

            await NextFrame();
        }

        if (album.Look != LandLook.Middle)
        {
            throw new InvalidOperationException("the land could not be drawn");
        }
    }

    private async Task Put(Row row)
    {
        await PutHour(row.Hour);
        forms!.Show(row.Kind);
        for (var i = 1; i < Many; i++)
        {
            album!.People[i].Visible = !row.IsAlone;
        }
    }

    /// <summary>Every row is drawn once before any is measured, until the card's driver has nothing more to make ready.</summary>
    private async Task WarmUp()
    {
        // The evening first: then the afternoon is what the land has come to rest in when the measuring begins.
        foreach (var row in Rows.DistinctBy(r => (r.Kind, r.Hour, r.IsAlone)).OrderBy(r => r.Hour == Afternoon))
        {
            await Put(row);
            var (made, calm, clock) = (-1.0, Stopwatch.StartNew(), Stopwatch.StartNew());
            while (calm.Elapsed.TotalSeconds < CalmSeconds && clock.Elapsed.TotalSeconds < MostMakingSeconds)
            {
                await NextFrame();
                MustBeInFront(null);
                if (ShadersAsked() is var madeNow && madeNow != made)
                {
                    made = madeNow;
                    calm.Restart();
                }
            }
        }

        WorkMemory.GiveBack();
    }

    /// <summary>
    /// The twelve as they are today, seen and not measured, until the computer is done with what loading left for it (<see cref="PeopleSettling"/>): without it the first rows would be slower than the last.
    /// </summary>
    private async Task Settle()
    {
        await Put(Rows[1]);
        var (settling, clock, asked) = (new PeopleSettling(), Stopwatch.StartNew(), -1.0);
        for (var isDone = false; !isDone;)
        {
            await NextFrame();
            MustBeInFront(null);
            if (clock.Elapsed.TotalSeconds is var at && at - asked >= 0.5)
            {
                asked = at;
                isDone = settling.IsDone(at, ShadersAsked(), System.Environment.CpuUsage.TotalTime.TotalSeconds);
                page.Line = $"Nothing is measured yet: the computer gets ready with what it has loaded. {at:0} seconds of {PeopleSettling.LeastSeconds:0}, or some more. Leave this window in front and touch nothing. Esc stops.";
            }
        }

        settledFor = clock.Elapsed.TotalSeconds;
    }

    private static double ShadersAsked() => new[]
    {
        RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface,
        RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization,
    }.Sum(i => (double)RenderingServer.GetRenderingInfo(i));

    /// <summary>The whole screen, or as large a window without an edge where the screen is not of that size; and no waiting for the screen.</summary>
    private async Task TakeWindow()
    {
        var window = GetWindow();
        if (DisplayServer.ScreenGetSize(window.CurrentScreen) == Size)
        {
            window.Mode = Window.ModeEnum.ExclusiveFullscreen;
        }
        else
        {
            window.Mode = Window.ModeEnum.Windowed;
            window.Borderless = true;
            window.Size = Size;
            window.Position = DisplayServer.ScreenGetPosition(window.CurrentScreen);
        }

        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        // The window's own system changes it in its own time, and may take the front from it meanwhile.
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < 3 && (clock.Elapsed.TotalSeconds < 1 || !IsInFront || SizeNow != Size);)
        {
            await NextFrame();
        }

        MustBeInFront(null);
        // A window that is larger than the screen is given too, but then the button for copying can lie outside it.
        if (SizeNow != Size || (DisplayServer.ScreenGetSize(window.CurrentScreen) is var room && (room.X < Size.X || room.Y < Size.Y)))
        {
            var (has, screen) = (SizeNow, DisplayServer.ScreenGetSize(window.CurrentScreen));
            throw new StoppedException($"The test needs a picture of {Size.X} by {Size.Y} points, and this window got {has.X} by {has.Y}. Your screen is set to {screen.X} by {screen.Y}. Set it to {Size.X} by {Size.Y} in Windows' display settings, or move the game to a screen that is at least so large, and then {PeopleVerdict.PressAgain}.");
        }

        if (DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled)
        {
            throw new StoppedException($"The pictures wait for the screen here (vsync), and that could not be turned off. So nothing can be measured. Look for \"vertical sync\" in the graphics card's own settings and choose \"let the program decide\". Then {PeopleVerdict.PressAgain}.");
        }
    }

    // Of the picture that is drawn.
    private Vector2I SizeNow => (Vector2I)GetViewport().GetTexture().GetSize();

    private bool IsInFront => isForMachine || (DisplayServer.WindowIsFocused() && DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Minimized);

    private void MustBeInFront(string? row)
    {
        if (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Minimized)
        {
            throw new StoppedException(Words("was minimised"));
        }

        if (!IsInFront)
        {
            throw new StoppedException(Words("was not in front"));
        }

        if (row is not null && SizeNow != Size)
        {
            throw new StoppedException(Words($"was no longer {Size.X} by {Size.Y} points"));
        }

        string Words(string what) =>
            $"The game's window {what}{(row is null ? "" : $", during \"{row}\"")}. Then the computer draws less, and the times would say nothing. So there is no answer.\nTo try once more, {PeopleVerdict.PressAgain}. Then touch neither the mouse nor the keyboard until the answer stands here. A program that opens a window of its own meanwhile must be closed first.";
    }

    private async Task Wait(double seconds, string row)
    {
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < seconds;)
        {
            await NextFrame();
            MustBeInFront(row);
        }
    }

    // Whoever goes back to the menu meanwhile takes this away, and nothing is waited for any more.
    private async Task NextFrame()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ObjectDisposedException.ThrowIf(!IsInstanceValid(this) || isOver || !IsInsideTree(), this);
    }

    private async Task Keep(string name)
    {
        if (folder is null)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
        using var picture = GetViewport().GetTexture().GetImage();
        picture.SavePng(Path.Combine(folder, name + ".png"));
    }

    private void Answer(string words)
    {
        sample = null;
        var table = Table();
        var whole = $"{words}\n\n{table}";
        using (var file = Godot.FileAccess.Open(Kept, Godot.FileAccess.ModeFlags.Write))
        {
            file?.StoreString(whole + "\n");
        }

        GD.Print($"people-test: {whole}");
        // Nothing of it is needed any more, and the computer may rest while one reads.
        GiveBack(keepsWindow: true);
        page.Answer(words, table, $"{words}\n\n```\n{table}\n```\n");
    }

    /// <summary>What was measured as far as it came, and what on: the engine's own words for card, vsync, size and look.</summary>
    private string Table()
    {
        var text = new StringBuilder();
        string Said(FormattableString words) => words.ToString(CultureInfo.InvariantCulture);
        var wide = PeopleVerdict.Rows.Max(r => r.Length);
        text.AppendLine("".PadRight(wide) + "   average  19 of 20      card  processor   triangles seen  in shadow");
        foreach (var (row, lit, shaded) in measured)
        {
            text.AppendLine(Said($"{row.What.PadRight(wide)} {PeopleVerdict.Ms(row.AverageMs),9} {PeopleVerdict.Ms(row.NineteenOfTwentyMs),9} {PeopleVerdict.Ms(row.CardMs),9} {PeopleVerdict.Ms(row.ProcessorMs),10} {lit,16:0} {shaded,10:0}"));
        }

        if (measured.Count == 0)
        {
            text.AppendLine("(nothing was measured)");
        }

        if (measured.Count > 3)
        {
            // How many times each person's new triangles are drawn, for the picture and for the shadows: a whole number each, if all twelve have them.
            var (first, second) = (Many * 2_750.0, Many * 3_000.0);
            text.AppendLine(Said($"Added triangles drawn: to 15 000, seen {(measured[2].Lit - measured[1].Lit) / first:0.00} times and in shadow {(measured[2].Shaded - measured[1].Shaded) / first:0.00}; to 18 000, {(measured[3].Lit - measured[2].Lit) / second:0.00} and {(measured[3].Shaded - measured[2].Shaded) / second:0.00}"));
        }

        var window = GetWindow();
        text.Append(Said($"{RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetCurrentRenderingMethod()} ({RenderingServer.GetCurrentRenderingDriverName()}); vsync {DisplayServer.WindowGetVsyncMode()}; {SizeNow.X}x{SizeNow.Y} drawn at {window.Scaling3DScale:0.00}; look {(album is null ? "none" : LandLooks.Word(album.Look))}; {settledFor:0} s to get ready; build {BuildInfo.Read(typeof(PeopleTest).Assembly).Display}"));
        return text.ToString();
    }

    /// <summary>The game is as it was before: the land's settings of the engine, what people of a match wear, the window and vsync.</summary>
    private void GiveBack(bool keepsWindow = false)
    {
        forms?.Dispose();
        forms = null;
        if (album is not null)
        {
            // Not in the next frame: a menu or a match that comes now must not have its settings changed under it.
            album.Free();
            album = null;
            PersonDress.Wear(clothesBefore);
        }

        if (before is { } was)
        {
            was.GiveBack(GetWindow(), keepsWindow);
            before = keepsWindow ? was : null;
        }
    }

    /// <summary>Shows each row for a moment and says what is not as it is to be.</summary>
    private async Task<int> Check()
    {
        var faults = new List<string>();
        var (window, view) = (GetWindow(), GetViewport().GetViewportRid());
        var first = State();
        await Prepare();
        faults.AddRange(forms!.Faults);
        var drawn = new Dictionary<string, (double Lit, double Shaded)>();
        foreach (var row in Rows)
        {
            await Put(row);
            for (var frame = 0; frame < 20; frame++)
            {
                await NextFrame();
            }

            drawn[row.What] = (Sample.Drawn(view, RenderingServer.ViewportRenderInfoType.Visible), Sample.Drawn(view, RenderingServer.ViewportRenderInfoType.Shadow));
            faults.AddRange(Wrong(row).Select(w => $"{row.What}: {w}"));
            using var picture = GetViewport().GetTexture().GetImage();
            if (picture.GetSize() != Size)
            {
                faults.Add($"{row.What}: the picture is {picture.GetSize()}");
            }

            GD.Print(string.Create(CultureInfo.InvariantCulture, $"people-test: {row.What}: {drawn[row.What].Lit:0} triangles seen and {drawn[row.What].Shaded:0} in shadow"));
        }

        foreach (var (less, more, each) in new[] { (PeopleVerdict.Today, PeopleVerdict.Fifteen, 2_750), (PeopleVerdict.Fifteen, PeopleVerdict.Eighteen, 3_000) })
        {
            var (seen, shaded) = ((drawn[more].Lit - drawn[less].Lit) / (Many * each), (drawn[more].Shaded - drawn[less].Shaded) / (Many * each));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"people-test: from \"{less}\" to \"{more}\" each triangle more is seen {seen:0.000} times and drawn in shadow {shaded:0.000} times"));
            if (Math.Abs(seen - 1) > 0.02 || Math.Round(shaded) < 1 || Math.Abs(shaded - Math.Round(shaded)) > 0.02 * Math.Round(shaded))
            {
                faults.Add($"\"{more}\" is not drawn with {each} triangles more for each of the twelve, seen once and in shadow a whole number of times");
            }
        }

        // And all is given back.
        GiveBack();
        for (var frame = 0; frame < 30; frame++)
        {
            await NextFrame();
        }

        if (State() is var last && last != first)
        {
            faults.Add($"the game is not as it was: {first} before, and {last} after");
        }

        faults.ForEach(f => GD.Print($"people-test: WRONG: {f}"));
        GD.Print(faults.Count == 0 ? "people-test: ok" : $"people-test: {faults.Count} things are not as they are to be");
        return faults.Count == 0 ? 0 : 1;

        string State() => string.Join(", ", window.Mode, window.Size, window.Borderless, DisplayServer.WindowGetVsyncMode(), Engine.MaxFps, window.Msaa3D, window.ScreenSpaceAA, window.Scaling3DScale, $"clothes [{string.Join(' ', PersonDress.Said)}]");
    }

    private IEnumerable<string> Wrong(Row row)
    {
        var people = album!.People;
        var eyes = album.Camera.GlobalPosition;
        var seen = people.Where(p => p.IsVisibleInTree() && p.Person is { Visible: true, IsUnseen: false }).ToArray();
        if (people.Count != Many || seen.Length != (row.IsAlone ? 1 : Many))
        {
            yield return $"{seen.Length} people are shown, of {people.Count}";
        }

        foreach (var one in seen)
        {
            var (who, person) = ($"player {one.Number}", one.Person!);
            var middle = person.ToGlobal(new Vector3(0, (float)PersonLevels.MiddleHeight, 0));
            if (eyes.DistanceTo(middle) is var away && away >= MostMetres)
            {
                yield return string.Create(CultureInfo.InvariantCulture, $"{who} is {away:0.00} m off");
            }

            foreach (var (what, at) in new[] { ("head", person.Eyes), ("chest", person.Chest), ("feet", one.GlobalPosition) })
            {
                if (album.Camera.IsPositionBehind(at) || !new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size).HasPoint(album.Camera.UnprojectPosition(at)))
                {
                    yield return $"{who}'s {what} is not in the picture";
                }
            }

            if (!person.IsArmed || person.MuzzleNow is null)
            {
                yield return $"{who} has no weapon";
            }

            if (person.Worn is not { } worn || !worn.Slots.Values.All(s => s.Word == Clothes[one.Number - 1]) || !worn.Slots.ContainsKey(GearSlot.ChestPlate) || !worn.Slots.ContainsKey(GearSlot.LegGuards))
            {
                yield return $"{who} does not wear {Clothes[one.Number - 1]}";
            }
        }

        foreach (var (who, triangles, isAllMade) in forms!.Count())
        {
            if (row.IsAlone && who != people[0].Person)
            {
                continue;
            }

            var number = who.GetParent<Player>().Number;
            if (Math.Abs(triangles - row.Kind.Triangles) > MostAwry)
            {
                yield return $"player {number} has {triangles} triangles";
            }

            if (!isAllMade)
            {
                yield return $"player {number} is drawn with forms that did not go through the making";
            }
        }
    }

    private sealed record Row(string What, PeopleTestKind Kind, bool IsAlone = false, string Hour = Afternoon);

    /// <summary>Why nothing could be measured, in words for whoever pressed the button.</summary>
    private sealed class StoppedException(string words) : Exception(words);

    /// <summary>The window, vsync and the most pictures a second, as they were before the page changed them.</summary>
    private sealed record WindowBefore(Window.ModeEnum Mode, Vector2I Size, Vector2I Position, bool IsBorderless, DisplayServer.VSyncMode Vsync, int MostFrames)
    {
        public static WindowBefore Of(Window window) => new(window.Mode, window.Size, window.Position, window.Borderless, DisplayServer.WindowGetVsyncMode(), Engine.MaxFps);

        public void GiveBack(Window window, bool keepsWindow)
        {
            DisplayServer.WindowSetVsyncMode(Vsync);
            Engine.MaxFps = MostFrames;
            if (keepsWindow || (window.Mode, window.Size, window.Borderless) == (Mode, Size, IsBorderless))
            {
                return;
            }

            window.Mode = Mode;
            window.Borderless = IsBorderless;
            if (Mode == Window.ModeEnum.Windowed)
            {
                (window.Size, window.Position) = (Size, Position);
            }
        }
    }

    /// <summary>What is counted of one row: the time from each picture to the next, and what card, processor and triangles the engine says.</summary>
    private sealed class Sample
    {
        private readonly Rid view;
        private readonly List<double> times = [];
        private double card;
        private double processor;
        private double lit;
        private double shaded;
        private long last;

        public Sample(Rid view)
        {
            this.view = view;
            RenderingServer.ViewportSetMeasureRenderTime(view, true);
        }

        public double Lit => lit / Math.Max(times.Count, 1);

        public double Shaded => shaded / Math.Max(times.Count, 1);

        public static double Drawn(Rid view, RenderingServer.ViewportRenderInfoType type) => RenderingServer.ViewportGetRenderInfo(view, type, RenderingServer.ViewportRenderInfo.PrimitivesInFrame);

        public void Picture(Rid view)
        {
            var at = Stopwatch.GetTimestamp();
            if (last != 0)
            {
                times.Add(Stopwatch.GetElapsedTime(last, at).TotalMilliseconds);
                card += RenderingServer.ViewportGetMeasuredRenderTimeGpu(view);
                processor += RenderingServer.GetFrameSetupTimeCpu() + RenderingServer.ViewportGetMeasuredRenderTimeCpu(view);
                lit += Drawn(view, RenderingServer.ViewportRenderInfoType.Visible);
                shaded += Drawn(view, RenderingServer.ViewportRenderInfoType.Shadow);
            }

            last = at;
        }

        public void End() => RenderingServer.ViewportSetMeasureRenderTime(view, false);

        public PeopleRow Of(string what)
        {
            var count = Math.Max(times.Count, 1);
            var sorted = times.Order().ToArray();
            // Of twenty pictures nineteen took no longer than this one.
            var nineteen = sorted.Length == 0 ? 0 : sorted[Math.Max((int)Math.Ceiling(sorted.Length * 0.95) - 1, 0)];
            return new PeopleRow(what, times.Sum() / count, nineteen, card / count, processor / count, (long)Math.Round((lit + shaded) / count));
        }
    }
}

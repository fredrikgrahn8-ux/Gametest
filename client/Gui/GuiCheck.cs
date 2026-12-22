using System.Globalization;
using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Measures the interface in the drawn picture against the owner's numbers, started by <c>--gui-check</c>. Each of the
/// twelve moments is drawn as one who is new sees it, as one who knows it does, and with Alt held, in three window
/// sizes; and so are some crowded moments that the twelve leave out, with the longest words. One line is printed for
/// each, with <c>ok</c> or what breaks which number; it quits with 1 when anything does. <c>--gui-size=1920x1080</c> measures one size only and
/// <c>--gui-out=&lt;folder&gt;</c> keeps the pictures. The numbers are <c>thresholds/gui.json</c>, or the tests' copy until
/// that file is there; so it runs from the repository, and it needs a display.
/// </summary>
/// <remarks>
/// Covered is a pixel of which a quarter or more is hidden: by the words, keys and lines, found by drawing them alone on
/// black and on white, or by the darkening, found by drawing the world with it and without. It is asked over the
/// moment's still, sand, sky and dusk, and the most of them counts. The open bag has no limit, since the player opened
/// it: what is measured is what lies beside it. Contrast is that of the words as drawn against the lightest pixel behind
/// them, found by drawing the same picture without the words; it is asked over the same grounds, and over white, which
/// is as light as the sun's disc can be.
/// </remarks>
public partial class GuiCheck : Node
{
    private const string Option = "--gui-check";
    private const string SizePrefix = "--gui-size=";
    private const string OutPrefix = "--gui-out=";
    private const float CoveredFrom = 0.25f;

    private static readonly Vector2I[] Sizes = [new(1920, 1080), new(1280, 720), new(1152, 648)];

    // What can meet on the screen beside the twelve, and the longest words there are; each on the still of a moment.
    private static readonly (string Name, int Moment, GuiState State)[] Crowded =
    [
        ("everything at once", 7, GuiStates.All[7].State with { Notice = From(GuiSide.Right), Target = GuiStates.All[9].State.Target }),
        ("everything and the bag", 7, GuiStates.All[7].State with { Notice = From(GuiSide.Right), BagOpen = true }),
        ("at work, heard from behind", 7, GuiStates.All[6].State with { Notice = From(GuiSide.Behind) }),
        ("seen from ahead", 1, GuiStates.All[1].State with { Notice = new(NoticedBy.Player, 2, Channels.Light, GuiSide.Ahead) }),
        ("the longest facts, and the left", 5, new GuiState { Silo = new(0, WorkWay.Fast, Silo.Ore), Notice = From(GuiSide.Left) }),
        ("the longest countdown", 7, GuiStates.All[7].State with { InHand = [], Carried = [GuiStates.All[7].State.Carried[0] with { Place = GearPlace.None }] }),
        ("the bag, heard from its side", 10, GuiStates.All[10].State with { Notice = From(GuiSide.Left) }),
        ("a full bag, and the same", 10, new GuiState { BagOpen = true, Carried = [.. Enumerable.Range(1, 12).Select(i => GuiStates.All[10].State.Carried[2] with { Chosen = i == 9 })], Notice = From(GuiSide.Left) }),
    ];

    private readonly GuiView view = new() { Still = true };
    private readonly GuiBackdrop backdrop = new();
    private readonly ColorRect plain = new();
    private SubViewport viewport = null!;
    private GuiLimits limits = null!;
    private string? outFolder;
    private int broken;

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

        var args = OS.GetCmdlineUserArgs();
        limits = ReadLimits();
        outFolder = args.LastOrDefault(a => a.StartsWith(OutPrefix, StringComparison.Ordinal))?[OutPrefix.Length..];
        var asked = args.LastOrDefault(a => a.StartsWith(SizePrefix, StringComparison.Ordinal))?[SizePrefix.Length..];
        viewport = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(viewport);
        foreach (var control in new Control[] { backdrop, plain, view })
        {
            viewport.AddChild(control);
            control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }

        Ask(
            [(GuiStyle.ComeAndGoSeconds <= limits.ComeAndGoAtMostSeconds, Text($"at most {limits.ComeAndGoAtMostSeconds} s"))],
            Text($"gui: comes and goes in {GuiStyle.ComeAndGoSeconds} s: "));
        foreach (var size in asked is null ? Sizes : [ReadSize(asked)])
        {
            viewport.Size = size;
            for (var i = 0; i < GuiStates.All.Count; i++)
            {
                foreach (var told in Enum.GetValues<Told>())
                {
                    await MeasureOne(size, $"{i + 1:00} {GuiStates.All[i].Name}", i, GuiStates.All[i].State, told);
                }
            }

            for (var i = 0; i < Crowded.Length; i++)
            {
                foreach (var told in Enum.GetValues<Told>())
                {
                    await MeasureOne(size, $"{GuiStates.All.Count + i + 1:00} {Crowded[i].Name}", Crowded[i].Moment, Crowded[i].State, told);
                }
            }
        }
    }

    private async Task MeasureOne(Vector2I size, string name, int moment, GuiState state, Told told)
    {
        var items = GuiNow.Of(state, told == Told.Known ? GuiBench.Knows(state) : Learned.Nothing, told == Told.Alt || GuiStates.All[moment].More);
        var alt = told == Told.Alt || GuiStates.All[moment].More;
        backdrop.Show(moment, GuiBehind.Moment);
        view.TargetAt = backdrop.TargetAt;
        view.Show(items);

        view.LeaveOut(GuiPart.Bag);
        var covered = await Covered(moment);
        view.LeaveOut([.. Enum.GetValues<GuiPart>().Where(p => p != GuiPart.Abilities)]);
        double? resting = items.Any(i => i.Kind == GuiKind.Dots) ? await Covered(moment) : null;
        view.LeaveOut();

        var words = view.Marks.OfType<WordsMark>().ToList();
        var smallest = words.Select(w => w.Pixels).DefaultIfEmpty(0).Min();
        var least = (Contrast: double.PositiveInfinity, Words: string.Empty, Behind: GuiBehind.Moment);
        plain.Visible = false;
        foreach (var behind in Enum.GetValues<GuiBehind>())
        {
            backdrop.Show(moment, behind);
            var whole = await Picture();
            if (behind == GuiBehind.Moment && outFolder is not null)
            {
                DirAccess.MakeDirRecursiveAbsolute(outFolder);
                whole.SavePng($"{outFolder}/{size.X}-{told.ToString().ToLowerInvariant()}-{name.Replace(' ', '-').Replace("'", string.Empty, StringComparison.Ordinal).Replace(",", string.Empty, StringComparison.Ordinal)}.png");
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

        var things = GuiNow.Things(items);
        var most = items.Select(i => i.Words).DefaultIfEmpty(0).Max();
        var coveredAtMost = alt ? limits.CoveredWithAltAtMostPercent
            : told == Told.Known ? limits.CoveredKnownAtMostPercent : limits.CoveredFirstTimesAtMostPercent;
        var line = Text(
            $"gui: {size.X}x{size.Y} {told.ToString().ToLowerInvariant(),-5} {name,-34} things {things}  words {most,2}  covered {covered,4:0.0} %{(items.Any(i => i.Kind == GuiKind.Bag) ? " beside the bag" : string.Empty)}{(resting is null ? string.Empty : $" (at rest {resting:0.00} %)")}  text {smallest} px  contrast {(words.Count == 0 ? "-" : $"{least.Contrast:0.00} ({least.Behind}: {least.Words})")}: ");
        var textAtLeast = (int)Math.Floor(limits.TextAtLeastPixels * size.Y / GuiStyle.DesignHeight);
        Ask(
            [
                (alt || things <= limits.ThingsAtMost, $"at most {limits.ThingsAtMost} things"),
                (most <= (told == Told.Known && !alt ? limits.CardWordsKnownAtMost : limits.CardWordsFirstTimesAtMost), "too many words"),
                (covered <= coveredAtMost, Text($"at most {coveredAtMost} % covered")),
                (resting is null || resting <= limits.RestingMarksAtMostPercent, Text($"at most {limits.RestingMarksAtMostPercent} % at rest")),
                (words.Count == 0 || smallest >= textAtLeast, $"text at least {textAtLeast} px"),
                (!Collides(words, size), "words on words, or outside the window"),
                (least.Contrast >= limits.ContrastAtLeast, Text($"contrast at least {limits.ContrastAtLeast}")),
            ],
            line);
    }

    private static bool Collides(List<WordsMark> words, Vector2 size) =>
        words.Any(w => !new Rect2(Vector2.Zero, size).Encloses(w.Box) || words.Any(o => o != w && o.Box.Intersects(w.Box)));

    private void Ask((bool Holds, string Number)[] numbers, string line)
    {
        var breaks = numbers.Where(n => !n.Holds).Select(n => n.Number).ToList();
        broken += breaks.Count == 0 ? 0 : 1;
        GD.Print(line + (breaks.Count == 0 ? "ok" : "BREAKS " + string.Join(", ", breaks)));
    }

    // The share of the picture, in per cent, where a quarter or more of the world is hidden, over the ground where it is most.
    private async Task<double> Covered(int moment)
    {
        view.WithoutShade = true;
        plain.Visible = true;
        plain.Color = GuiStyle.Plain(light: false);
        var black = (await Picture()).GetData();
        plain.Color = GuiStyle.Plain(light: true);
        var white = (await Picture()).GetData();
        plain.Visible = false;

        var most = 0;
        foreach (var behind in Enum.GetValues<GuiBehind>().Where(b => b != GuiBehind.Sun))
        {
            backdrop.Show(moment, behind);
            view.WithoutInk = true;
            view.WithoutShade = true;
            var bare = (await Picture()).GetData();
            view.WithoutShade = false;
            var dark = (await Picture()).GetData();
            view.WithoutInk = false;
            var hidden = 0;
            for (var i = 0; i < black.Length; i += 3)
            {
                var shows = (Sum(white, i) - Sum(black, i)) / (3f * 255f);
                hidden += 1 - shows >= CoveredFrom || Sum(dark, i) <= Sum(bare, i) * (1 - CoveredFrom) ? 1 : 0;
            }

            most = Math.Max(most, hidden);
        }

        return 100.0 * most / (black.Length / 3);
    }

    private static int Sum(byte[] picture, int at) => picture[at] + picture[at + 1] + picture[at + 2];

    private async Task<Image> Picture()
    {
        viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var picture = viewport.GetTexture().GetImage();
        picture.Convert(Image.Format.Rgb8);
        return picture;
    }

    // The words' own light is what the most inked twentieth of their pixels have; thin strokes never reach their colour.
    private static double Contrast(byte[] whole, byte[] without, Vector2I size, Rect2 box)
    {
        var pixels = new List<(double Ink, double Light, double Behind)>();
        for (var y = Math.Max(0, (int)box.Position.Y); y < Math.Min(size.Y, box.End.Y); y++)
        {
            for (var x = Math.Max(0, (int)box.Position.X); x < Math.Min(size.X, box.End.X); x++)
            {
                var at = ((y * size.X) + x) * 3;
                var light = Light(whole, at);
                var behind = Light(without, at);
                pixels.Add((Math.Abs(light - behind), light, behind));
            }
        }

        if (pixels.Count == 0)
        {
            return 0;
        }

        var inked = pixels.OrderByDescending(p => p.Ink).Take(Math.Max(1, pixels.Count / 20)).ToList();
        var words = inked.Average(p => p.Light);
        return pixels.Min(p => Ratio(words, p.Behind));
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

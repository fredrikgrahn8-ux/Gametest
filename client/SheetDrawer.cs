using Gametest.Generators;
using Gametest.Logic;
using Godot;
using GenMesh = Gametest.Generators.Mesh;

namespace Gametest.Client;

/// <summary>
/// The sheet drawer, started by <c>--sheet=carbine --recipes=&lt;path&gt; --out=&lt;dir&gt; [--approved=&lt;dir&gt;]</c>. It reads the
/// recipe list, builds every carbine on this thread and checks its shape, lays them in a 5 × 4 grid seen from the
/// carbine's right side at 1 m = 380 px, and writes <c>carbine-silhouette.png</c>, <c>carbine-lit.png</c> and the
/// frozen measures as <c>carbine.tsv</c>, then cuts them into telephone pages under <c>phone/</c>, with the approved
/// sheets beside the new ones when <c>--approved</c> holds usable ones. It prints <c>sheet: &lt;file&gt;</c> for each and quits with 0, or prints
/// what went wrong and quits with 1. <c>--style=&lt;c1..c6&gt;</c> draws the sheets in a candidate's shape; with <c>--page-only</c>
/// it writes only <c>candidate-&lt;name&gt;.png</c>, one page of carbines 2, 6, 10 and 14; <c>--trial=&lt;file&gt;</c> (a TSV
/// <c>letter style</c>) appends each listed candidate's page to <c>phone/</c> under its letter. It needs a real display (xvfb will do), not <c>--headless</c>.
/// </summary>
public partial class SheetDrawer : Node
{
    private const string SheetPrefix = "--sheet=";
    private const string RecipesPrefix = "--recipes=";
    private const string OutPrefix = "--out=";
    private const string ApprovedPrefix = "--approved=";
    private const string StylePrefix = "--style=";
    private const string TrialPrefix = "--trial=";
    private const string PageOnlyFlag = "--page-only";
    private const float CameraDistanceMetres = 10f;
    private const int FramesBeforeCapture = 3;
    private const int ShutdownGraceSeconds = 5;

    // The lit sheet's light, brightened from the plan's first values (ambient 0.4, energy 1, steel metallic 0.8 and
    // roughness 0.4), which drew the steel near-black: steel now reads clearly lighter than the polymer.
    private const float AmbientGrey = 0.8f;
    private const float LightEnergy = 1.5f;
    private const float SteelMetallic = 0.2f;
    private const float SteelRoughness = 0.6f;

    // A candidate's page: carbines 2, 6, 10 and 14 of the list (0-based 1, 5, 9, 13): barrel-, receiver-, stock- and
    // magazine-long.
    private static readonly int[] CandidateCarbines = [1, 5, 9, 13];

    private static readonly HashSet<string> SteelParts = ["receiver", "barrel", "sight", "sight post"];

    private readonly List<(MeshInstance3D Instance, bool Steel)> instances = [];
    private SubViewport? viewport;
    private WorldEnvironment environment = null!;
    private DirectionalLight3D light = null!;

    /// <summary>Whether the command line asks for a sheet.</summary>
    public static bool Asked(IReadOnlyList<string> args) =>
        args.Any(a => a.StartsWith(SheetPrefix, StringComparison.Ordinal));

    /// <summary>Draws the sheet; anything thrown on the way ends the drawer with 1 and the message, never a hang.</summary>
    public override async void _Ready()
    {
        try
        {
            await Draw();
        }
        catch (Exception e)
        {
            Fail($"sheet: the drawer stopped: {e.GetType().Name}: {e.Message}");
        }
    }

    private async Task Draw()
    {
        var args = OS.GetCmdlineUserArgs();
        if (BadOption(args) is { } bad)
        {
            Fail(bad);
            return;
        }

        var kind = Value(args, SheetPrefix);
        var recipesPath = Value(args, RecipesPrefix);
        var outDir = Value(args, OutPrefix);
        if (kind != "carbine")
        {
            Fail($"sheet: unknown sheet '{kind}' (only --sheet=carbine is drawn)");
            return;
        }

        if (recipesPath is null || outDir is null)
        {
            Fail("sheet: --recipes=<path> and --out=<dir> are both needed");
            return;
        }

        if (DisplayServer.GetName() == "headless")
        {
            Fail("sheet: --headless draws nothing; run with a display (xvfb-run will do)");
            return;
        }

        List<(string Name, CarbineRecipe Recipe)> recipes;
        try
        {
            recipes = ReadRecipes(recipesPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
        {
            Fail($"sheet: the recipe list {recipesPath} could not be read: {e.Message}");
            return;
        }

        if (recipes.Count == 0 || recipes.Count > SheetLayout.Columns * SheetLayout.Rows)
        {
            Fail($"sheet: the recipe list has {recipes.Count} recipes; a sheet holds 1 to {SheetLayout.Columns * SheetLayout.Rows}");
            return;
        }

        var styleName = Value(args, StylePrefix);
        var style = CarbineStyle.Plain;
        if (styleName is not null)
        {
            style = CarbineStyle.Named(styleName);
            if (style is null)
            {
                Fail($"sheet: unknown style '{styleName}' (the styles are {string.Join(", ", CarbineStyle.Candidates.Select(c => c.Name))})");
                return;
            }
        }

        var pageOnly = args.Contains(PageOnlyFlag);
        if (pageOnly && styleName is null)
        {
            Fail("sheet: --page-only needs --style=<name>");
            return;
        }

        List<(char Letter, CarbineStyle Style)> trial;
        try
        {
            trial = ReadTrial(Value(args, TrialPrefix));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
        {
            Fail($"sheet: the trial file could not be used: {e.Message}");
            return;
        }

        var needsPages = pageOnly || trial.Count > 0;
        if (needsPages && recipes.Count <= CandidateCarbines.Max())
        {
            Fail($"sheet: a candidate's page needs carbines {string.Join(", ", CandidateCarbines.Select(i => i + 1))}, but the recipe list has {recipes.Count}");
            return;
        }

        var outPath = Path.GetFullPath(outDir);
        Directory.CreateDirectory(outPath);

        if (pageOnly)
        {
            var sheets = await DrawSheets(recipes, style, null, null);
            if (sheets is null)
            {
                return;
            }

            if (!SaveCandidatePage(Path.Combine(outPath, $"candidate-{style.Name}.png"), sheets.Value.Lit, sheets.Value.Silhouette))
            {
                return;
            }

            Finish(0);
            return;
        }

        var main = await DrawSheets(recipes, style, Path.Combine(outPath, "carbine-silhouette.png"), Path.Combine(outPath, "carbine-lit.png"));
        if (main is null)
        {
            return;
        }

        var measures = Path.Combine(outPath, "carbine.tsv");
        File.WriteAllText(measures, SheetLayout.MeasuresFile(recipes));
        GD.Print($"sheet: {measures}");

        var approved = ReadApproved(Value(args, ApprovedPrefix));
        var names = recipes.Select(r => r.Name).ToList();
        if (!DrawPhonePages(outPath, names, main.Value.Lit, main.Value.Silhouette, approved))
        {
            return;
        }

        if (trial.Count > 0 && !await DrawTrialPages(outPath, recipes, trial))
        {
            return;
        }

        Finish(0);
    }

    /// <summary>Builds and draws the recipes in a style; the sheets are saved when paths are given. Null after a failure.</summary>
    private async Task<(Image Lit, Image Silhouette)?> DrawSheets(
        List<(string Name, CarbineRecipe Recipe)> recipes, CarbineStyle style, string? silhouettePath, string? litPath)
    {
        var forms = new List<IReadOnlyList<Part>>();
        foreach (var (name, recipe) in recipes)
        {
            var parts = CarbineForm.Build(recipe, style);
            if (CarbineChecks.FirstFailure(parts) is { } failed)
            {
                Fail($"sheet: recipe '{name}' fails the shape check in style {style.Name}: {failed}");
                return null;
            }

            forms.Add(parts);
        }

        if (viewport is not null)
        {
            viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            viewport.QueueFree();
            instances.Clear();
        }

        BuildScene(forms);

        ShowSilhouette();
        var silhouetteImage = await Capture(silhouettePath);
        if (silhouetteImage is null)
        {
            return null;
        }

        ShowLit();
        var litImage = await Capture(litPath);
        if (litImage is null)
        {
            return null;
        }

        return (litImage, silhouetteImage);
    }

    /// <summary>The trial file's lines (<c>letter</c> and <c>style</c>, tab-separated, with a header), or none without a file.</summary>
    private static List<(char Letter, CarbineStyle Style)> ReadTrial(string? path)
    {
        var list = new List<(char, CarbineStyle)>();
        if (path is null)
        {
            return list;
        }

        var lines = File.ReadAllLines(path).Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count == 0 || lines[0].TrimEnd('\r') != "letter\tstyle")
        {
            throw new FormatException($"{path}: the first line must be 'letter<TAB>style'");
        }

        var taken = new HashSet<char>();
        foreach (var line in lines.Skip(1))
        {
            var cells = line.TrimEnd('\r').Split('\t');
            if (cells.Length != 2 || cells[0].Length != 1 || !char.IsAsciiLetterUpper(cells[0][0]))
            {
                throw new FormatException($"{path}: '{line}' is not one capital letter, a tab and a style");
            }

            var style = CarbineStyle.Named(cells[1].Trim())
                ?? throw new FormatException($"{path}: unknown style '{cells[1]}' on the line for {cells[0]}");
            if (!taken.Add(cells[0][0]))
            {
                throw new FormatException($"{path}: the letter {cells[0]} is listed twice");
            }

            list.Add((cells[0][0], style));
        }

        return list;
    }

    /// <summary>Draws each listed candidate's sheets, cuts its page into <c>phone/</c> under its letter and lists it in pages.tsv.</summary>
    private async Task<bool> DrawTrialPages(
        string outPath, List<(string Name, CarbineRecipe Recipe)> recipes, List<(char Letter, CarbineStyle Style)> trial)
    {
        var phoneDir = Path.Combine(outPath, "phone");
        var taken = Directory.GetFiles(phoneDir, "*.png").Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet();
        var lines = new System.Text.StringBuilder();
        foreach (var (letter, style) in trial)
        {
            if (taken.Contains(letter.ToString()))
            {
                Fail($"sheet: the trial letter {letter} is already a page of the sheets");
                return false;
            }

            var sheets = await DrawSheets(recipes, style, null, null);
            if (sheets is null)
            {
                return false;
            }

            var path = Path.Combine(phoneDir, $"{letter}.png");
            if (!SaveCandidatePage(path, sheets.Value.Lit, sheets.Value.Silhouette))
            {
                return false;
            }

            foreach (var carbine in CandidateCarbines)
            {
                lines.Append(letter).Append('\t').Append(carbine + 1).Append('\t').Append(style.Name).Append(": ").Append(recipes[carbine].Name).Append('\n');
            }
        }

        var tsv = Path.Combine(phoneDir, "pages.tsv");
        try
        {
            File.AppendAllText(tsv, lines.ToString());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Fail($"phone: {tsv} could not be written: {e.Message}");
            return false;
        }

        return true;
    }

    /// <summary>One 800 × 1200 page of carbines 2, 6, 10 and 14 cut from the sheets exactly as a phone page is.</summary>
    private bool SaveCandidatePage(string path, Image lit, Image silhouette)
    {
        var layout = PhoneLayout.Pages(4, false)[0];
        var image = ComposePage(layout.Placements, lit, silhouette, null, slot => CandidateCarbines[slot]);
        var error = image.SavePng(path);
        if (error != Error.Ok)
        {
            Fail($"sheet: {path} could not be saved: {error}");
            return false;
        }

        GD.Print($"sheet: {path}");
        return true;
    }

    /// <summary>Lays the placements on a white page; <paramref name="carbineAt"/> maps a placement's carbine to the sheet cell it is cut from.</summary>
    private static Image ComposePage(
        IReadOnlyList<PhonePlacement> placements, Image lit, Image silhouette, (Image Lit, Image Silhouette)? approved,
        Func<int, int> carbineAt)
    {
        var image = Image.CreateEmpty(PhoneLayout.Width, PhoneLayout.Height, false, Image.Format.Rgb8);
        image.Fill(Colors.White);
        foreach (var p in placements)
        {
            var source = (p.Source, p.Silhouette) switch
            {
                (PhoneSource.New, false) => lit,
                (PhoneSource.New, true) => silhouette,
                (PhoneSource.Approved, false) => approved!.Value.Lit,
                _ => approved!.Value.Silhouette,
            };
            var cell = carbineAt(p.Carbine);
            image.BlitRect(
                source,
                new Rect2I(
                    cell % SheetLayout.Columns * SheetLayout.CellWidth,
                    cell / SheetLayout.Columns * SheetLayout.CellHeight,
                    SheetLayout.CellWidth,
                    SheetLayout.CellHeight),
                new Vector2I(p.PageX, p.PageY));
        }

        return image;
    }

    /// <summary>The approved lit and silhouette sheets, or null (with a line saying why) when there are none to use.</summary>
    private static (Image Lit, Image Silhouette)? ReadApproved(string? dir)
    {
        if (dir is null)
        {
            GD.Print("phone: no approved sheets (none given)");
            return null;
        }

        var images = new List<Image>();
        foreach (var file in new[] { "carbine-lit.png", "carbine-silhouette.png" })
        {
            var path = Path.Combine(Path.GetFullPath(dir), file);
            if (!File.Exists(path))
            {
                GD.Print($"phone: no approved sheets ({path} does not exist)");
                return null;
            }

            var image = Image.LoadFromFile(path);
            if (image is null || image.IsEmpty())
            {
                GD.Print($"phone: no approved sheets ({path} could not be read as an image)");
                return null;
            }

            if (image.GetWidth() != SheetLayout.Width || image.GetHeight() != SheetLayout.Height)
            {
                GD.Print($"phone: no approved sheets ({path} is {image.GetWidth()} × {image.GetHeight()}, not {SheetLayout.Width} × {SheetLayout.Height})");
                return null;
            }

            image.Convert(Image.Format.Rgb8);
            images.Add(image);
        }

        return (images[0], images[1]);
    }

    /// <summary>Cuts the sheets into the telephone pages in <c>phone/</c> and lists them in <c>pages.tsv</c>.</summary>
    private bool DrawPhonePages(
        string outPath, List<string> names, Image lit, Image silhouette, (Image Lit, Image Silhouette)? approved)
    {
        var phoneDir = Path.Combine(outPath, "phone");
        try
        {
            if (Directory.Exists(phoneDir))
            {
                Directory.Delete(phoneDir, true);
            }

            Directory.CreateDirectory(phoneDir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Fail($"phone: {phoneDir} could not be cleared: {e.Message}");
            return false;
        }

        var pages = PhoneLayout.Pages(names.Count, approved is not null);
        foreach (var page in pages)
        {
            var image = ComposePage(page.Placements, lit, silhouette, approved, carbine => carbine);

            var path = Path.Combine(phoneDir, $"{page.Letter}.png");
            var error = image.SavePng(path);
            if (error != Error.Ok)
            {
                Fail($"phone: {path} could not be saved: {error}");
                return false;
            }

            GD.Print($"sheet: {path}");
        }

        var tsv = Path.Combine(phoneDir, "pages.tsv");
        try
        {
            File.WriteAllText(tsv, PhoneLayout.PagesFile(pages, names));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Fail($"phone: {tsv} could not be written: {e.Message}");
            return false;
        }

        GD.Print($"sheet: {tsv}");
        return true;
    }

    /// <summary>The first option that is given empty or without its <c>=</c>, or <c>--page-only</c> with a value; else null.</summary>
    private static string? BadOption(IReadOnlyList<string> args)
    {
        foreach (var arg in args)
        {
            if (arg.StartsWith(PageOnlyFlag, StringComparison.Ordinal) && arg != PageOnlyFlag)
            {
                return $"sheet: {PageOnlyFlag} is a flag and takes no value (got '{arg}')";
            }

            foreach (var prefix in new[] { SheetPrefix, RecipesPrefix, OutPrefix, ApprovedPrefix, StylePrefix, TrialPrefix })
            {
                var name = prefix.TrimEnd('=');
                if (arg == name)
                {
                    return $"sheet: {name} needs a value, as {prefix}<value>";
                }

                if (arg.StartsWith(prefix, StringComparison.Ordinal) && arg[prefix.Length..].Trim().Length == 0)
                {
                    return $"sheet: {name} is given empty; it needs a value";
                }
            }
        }

        return null;
    }

    private static string? Value(IEnumerable<string> args, string prefix)
    {
        var arg = args.LastOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal));
        var value = arg?[prefix.Length..].Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>The list's recipes in order; blank lines and the header line are skipped.</summary>
    private static List<(string Name, CarbineRecipe Recipe)> ReadRecipes(string path) =>
        File.ReadAllLines(path)
            .Where(line => line.Trim().Length > 0 && !CarbineRecipeLine.IsHeader(line))
            .Select(CarbineRecipeLine.Parse)
            .ToList();

    /// <summary>The sheet's own world: an orthographic camera looking along -z, and each form centred in its cell.</summary>
    private void BuildScene(List<IReadOnlyList<Part>> forms)
    {
        viewport = new SubViewport
        {
            Size = new Vector2I(SheetLayout.Width, SheetLayout.Height),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            TransparentBg = false,
        };
        AddChild(viewport);

        environment = new WorldEnvironment { Environment = new Godot.Environment() };
        viewport.AddChild(environment);

        light = new DirectionalLight3D { ShadowEnabled = false };
        viewport.AddChild(light);
        // At 45 degrees from above and in front: from +y and the camera's side (+z), towards the carbines.
        light.LookAtFromPosition(Vector3.Zero, new Vector3(0, -1, -1), Vector3.Up);

        var camera = new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            KeepAspect = Camera3D.KeepAspectEnum.Height,
            Size = SheetLayout.Height / SheetLayout.PixelsPerMetre,
            Near = 0.05f,
            Far = 2 * CameraDistanceMetres,
            Position = new Vector3(0, 0, CameraDistanceMetres),
            Current = true,
        };
        viewport.AddChild(camera);

        for (var i = 0; i < forms.Count; i++)
        {
            var (px, py) = SheetLayout.CellCentre(i);
            var cell = new Vector3(
                (px - SheetLayout.Width / 2f) / SheetLayout.PixelsPerMetre,
                (SheetLayout.Height / 2f - py) / SheetLayout.PixelsPerMetre,
                0);
            var (min, max) = Bounds(CarbineForm.Combined(forms[i]));
            var form = new Node3D { Position = cell - (min + max) / 2 };
            viewport.AddChild(form);
            foreach (var part in forms[i])
            {
                var instance = new MeshInstance3D
                {
                    Mesh = MeshAdapter.ToArrayMesh(part.Mesh),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                form.AddChild(instance);
                instances.Add((instance, SteelParts.Contains(part.Name)));
            }
        }
    }

    private static (Vector3 Min, Vector3 Max) Bounds(GenMesh mesh)
    {
        var min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        var max = -min;
        for (var i = 0; i < mesh.Positions.Length; i += 3)
        {
            var p = new Vector3(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
            min = min.Min(p);
            max = max.Max(p);
        }

        return (min, max);
    }

    /// <summary>Black and unshaded on white, with no light.</summary>
    private void ShowSilhouette()
    {
        environment.Environment.BackgroundMode = Godot.Environment.BGMode.Color;
        environment.Environment.BackgroundColor = Colors.White;
        environment.Environment.AmbientLightSource = Godot.Environment.AmbientSource.Disabled;
        light.Visible = false;
        var black = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = Colors.Black,
        };
        foreach (var (instance, _) in instances)
        {
            instance.MaterialOverride = black;
        }
    }

    /// <summary>One directional light and a grey ambient; steel and polymer on a flat light grey.</summary>
    private void ShowLit()
    {
        environment.Environment.BackgroundMode = Godot.Environment.BGMode.Color;
        environment.Environment.BackgroundColor = new Color("#d8d8d8");
        environment.Environment.AmbientLightSource = Godot.Environment.AmbientSource.Color;
        environment.Environment.AmbientLightColor = new Color(AmbientGrey, AmbientGrey, AmbientGrey);
        light.LightEnergy = LightEnergy;
        light.Visible = true;
        var steel = new StandardMaterial3D { AlbedoColor = new Color("#6b6e72"), Metallic = SteelMetallic, Roughness = SteelRoughness };
        var polymer = new StandardMaterial3D { AlbedoColor = new Color("#2b2d2f"), Metallic = 0f, Roughness = 0.8f };
        foreach (var (instance, isSteel) in instances)
        {
            instance.MaterialOverride = isSteel ? steel : polymer;
        }
    }

    /// <summary>Lets a few frames be drawn, then saves the sheet's viewport as a PNG.</summary>
    private async Task<Image?> Capture(string? path)
    {
        for (var i = 0; i < FramesBeforeCapture; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }

        var image = viewport!.GetTexture()?.GetImage();
        if (image is null || image.IsEmpty())
        {
            Fail("sheet: the viewport gave no image (is there a display?)");
            return null;
        }

        if (image.GetWidth() != SheetLayout.Width || image.GetHeight() != SheetLayout.Height)
        {
            Fail($"sheet: the image is {image.GetWidth()} × {image.GetHeight()}, not {SheetLayout.Width} × {SheetLayout.Height}");
            return null;
        }

        if (path is not null)
        {
            var error = image.SavePng(path);
            if (error != Error.Ok)
            {
                Fail($"sheet: {path} could not be saved: {error}");
                return null;
            }

            GD.Print($"sheet: {path}");
        }

        image.Convert(Image.Format.Rgb8);
        return image;
    }

    private void Fail(string message)
    {
        GD.PrintErr(message);
        Finish(1);
    }

    /// <summary>
    /// Quits with the code. Under Wayland on the GPU the engine's own shutdown was seen to stall after every file was
    /// written (once in about fifteen draws), so a watchdog ends the process with the same code after a few seconds.
    /// </summary>
    private void Finish(int code)
    {
        GetTree().Quit(code);
        if (OperatingSystem.IsLinux())
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(ShutdownGraceSeconds));
                GD.PrintErr($"sheet: the engine did not shut down within {ShutdownGraceSeconds} seconds; ending the process with {code}");
                ExitNow(code);
            });
        }
    }

    [System.Runtime.InteropServices.LibraryImport("libc", EntryPoint = "_exit")]
    private static partial void ExitNow(int code);
}

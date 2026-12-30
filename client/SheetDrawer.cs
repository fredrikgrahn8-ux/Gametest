using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The sheet drawer. With <c>--sheet=weapons --recipes=&lt;path&gt; --out=&lt;dir&gt; [--approved=&lt;dir&gt;]</c> it draws the weapons that are
/// played (<see cref="WeaponSheets"/>) from a <see cref="WeaponList"/>: <c>weapons-silhouette.png</c>, <c>weapons-lit.png</c>, their measures as
/// <c>weapons.tsv</c> and the telephone pages, and says which of the library's parts no weapon has. All the rest is the first form's:
/// started by <c>--sheet=carbine --recipes=&lt;path&gt; --out=&lt;dir&gt; [--approved=&lt;dir&gt;]</c> it reads the
/// recipe list, builds every carbine on this thread and checks its shape, lays them in a 5 × 4 grid seen from the
/// carbine's right side at 1 m = 380 px, and writes <c>carbine-silhouette.png</c>, <c>carbine-lit.png</c> and the
/// frozen measures as <c>carbine.tsv</c>, then cuts them into telephone pages under <c>phone/</c>, with the approved
/// sheets beside the new ones when <c>--approved</c> holds usable ones. It prints <c>sheet: &lt;file&gt;</c> for each and quits with 0, or prints
/// what went wrong and quits with 1. <c>--style=&lt;c1..c6&gt;</c> draws the sheets in a candidate's shape; with <c>--page-only</c>
/// it writes only <c>candidate-&lt;name&gt;.png</c>, one page of carbines 2, 6, 10 and 14; <c>--trial=&lt;file&gt;</c> (a TSV
/// with the header <c>style</c>) appends each listed candidate's page to <c>phone/</c>, lettered after the sheet's own pages;
/// <c>--materials=&lt;file&gt;</c> (a TSV with the header <c>set</c>) appends one closer page of the recipe barrel-long for each
/// listed material set, of which there must be one, after those; <c>--target=&lt;file&gt;</c> appends the detailed carbine's four
/// pages (<see cref="TargetPages"/>). It needs a real display (xvfb will do), not <c>--headless</c>.
/// </summary>
public partial class SheetDrawer : Node
{
    private const string Carbine = "carbine";
    private const string Weapons = "weapons";
    private const string SheetPrefix = "--sheet=";
    private const string RecipesPrefix = "--recipes=";
    private const string OutPrefix = "--out=";
    private const string ApprovedPrefix = "--approved=";
    private const string StylePrefix = "--style=";
    private const string TrialPrefix = "--trial=";
    private const string MaterialsPrefix = "--materials=";
    private const string PageOnlyFlag = "--page-only";
    private const float CameraDistanceMetres = 10f;
    private const string MaterialRecipe = "barrel-long";
    private const int FramesBeforeCapture = 3;

    // A candidate's page: carbines 2, 6, 10 and 14 of the list (0-based 1, 5, 9, 13): barrel-, receiver-, stock- and
    // magazine-long.
    private static readonly int[] CandidateCarbines = [1, 5, 9, 13];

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
        if (kind is not (Carbine or Weapons))
        {
            Fail($"sheet: unknown sheet '{kind}' (--sheet={Carbine} and --sheet={Weapons} are drawn)");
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

        if (kind == Weapons)
        {
            await DrawWeapons(args, recipesPath, Path.GetFullPath(outDir));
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
        var style = CarbineStyle.Chosen;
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

        List<CarbineStyle> trial;
        List<SurfaceSet> materials;
        int? targetCarbine;
        try
        {
            trial = ReadTrial(Value(args, TrialPrefix), "style", CarbineStyle.Named, CarbineStyle.Candidates.Select(c => c.Name));
            materials = ReadTrial(Value(args, MaterialsPrefix), "set", SurfaceSets.Named, SurfaceSets.All.Select(s => s.Name));
            if (Value(args, MaterialsPrefix) is { } materialsPath && materials.Count == 0)
            {
                throw new FormatException($"{materialsPath}: no set is listed after the header");
            }

            targetCarbine = TargetPages.Read(Value(args, TargetPages.Prefix), recipes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
        {
            Fail($"sheet: the trial file could not be used: {e.Message}");
            return;
        }

        var materialCarbine = recipes.FindIndex(r => r.Name == MaterialRecipe);
        if (materials.Count > 0 && materialCarbine < 0)
        {
            Fail($"sheet: a material set's page needs the recipe '{MaterialRecipe}', which the recipe list does not have");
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

        var approved = ReadApproved(Value(args, ApprovedPrefix), Carbine);
        var names = recipes.Select(r => r.Name).ToList();
        if (!DrawPhonePages(outPath, names, main.Value.Lit, main.Value.Silhouette, approved))
        {
            return;
        }

        if (trial.Count > 0 && !await DrawTrialPages(outPath, recipes, trial))
        {
            return;
        }

        if (materials.Count > 0 && !await DrawMaterialPages(outPath, recipes[materialCarbine].Recipe, materialCarbine + 1, materials))
        {
            return;
        }

        if (targetCarbine is { } index
            && await TargetPages.Draw(this, Path.Combine(outPath, "phone"), recipes[index].Recipe, index + 1) is { } failed)
        {
            Fail(failed);
            return;
        }

        if (!DrawGround(outPath))
        {
            return;
        }

        Finish(0);
    }

    /// <summary>
    /// The weapons' sheets, measures and telephone pages. The list is read, and all is drawn and measured, before the first file is written.
    /// </summary>
    private async Task DrawWeapons(string[] args, string listPath, string outPath)
    {
        if (args.Contains(PageOnlyFlag) || new[] { StylePrefix, TrialPrefix, MaterialsPrefix, TargetPages.Prefix }.Any(p => Value(args, p) is not null))
        {
            Fail($"sheet: --sheet={Weapons} takes no style and no trial");
            return;
        }

        IReadOnlyList<(string Name, CarbineLine Line)> weapons;
        try
        {
            weapons = WeaponList.Read(await File.ReadAllTextAsync(listPath));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
        {
            Fail($"sheet: the list {listPath} could not be used: {e.Message}");
            return;
        }

        if (WeaponList.Missing(weapons) is { Count: > 0 } missing)
        {
            GD.Print($"weapons: not on the list: {string.Join(", ", missing)}");
        }

        var measures = WeaponMeasures.File(weapons);
        var (lit, silhouette) = await WeaponSheets.Draw(this, weapons);
        Directory.CreateDirectory(outPath);
        foreach (var (image, name) in new[] { (silhouette, "silhouette"), (lit, "lit") })
        {
            var path = Path.Combine(outPath, $"{Weapons}-{name}.png");
            var error = image.SavePng(path);
            if (error != Error.Ok)
            {
                Fail($"sheet: {path} could not be saved: {error}");
                return;
            }

            GD.Print($"sheet: {path}");
        }

        var measuresPath = Path.Combine(outPath, $"{Weapons}.tsv");
        await File.WriteAllTextAsync(measuresPath, measures);
        GD.Print($"sheet: {measuresPath}");
        var approved = ReadApproved(Value(args, ApprovedPrefix), Weapons);
        if (DrawPhonePages(outPath, [.. weapons.Select(w => w.Name)], lit, silhouette, approved) && DrawGround(outPath))
        {
            Finish(0);
        }
    }

    /// <summary>Draws the small world's ground as <c>phone/ground.png</c> and adds its row to <c>pages.tsv</c>.</summary>
    private bool DrawGround(string outPath)
    {
        var phoneDir = Path.Combine(outPath, "phone");
        var path = Path.Combine(phoneDir, "ground.png");
        var error = GroundPicture.Draw(Ground.SmallWorld).SavePng(path);
        if (error != Error.Ok)
        {
            Fail($"phone: {path} could not be saved: {error}");
            return false;
        }

        GD.Print($"sheet: {path}");
        return AppendPages(phoneDir, "ground\t-\tsmall-world\n");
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

        BuildSheet(forms);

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

    /// <summary>
    /// What a trial file lists, in order (a TSV with the given header, one name a line), or nothing without a file. A
    /// name that is not among the known ones, or is there twice, is refused.
    /// </summary>
    private static List<T> ReadTrial<T>(string? path, string header, Func<string, T?> named, IEnumerable<string> names)
        where T : class
    {
        var list = new List<T>();
        if (path is null)
        {
            return list;
        }

        var lines = File.ReadAllLines(path).Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count == 0 || lines[0] != header)
        {
            throw new FormatException($"{path}: the first line must be '{header}', then one {header} a line");
        }

        foreach (var line in lines.Skip(1))
        {
            var item = named(line.Trim())
                ?? throw new FormatException($"{path}: unknown {header} '{line}' (the {header}s are {string.Join(", ", names)})");
            if (list.Contains(item))
            {
                throw new FormatException($"{path}: the {header} {line.Trim()} is listed twice");
            }

            list.Add(item);
        }

        return list;
    }

    /// <summary>Draws each listed candidate's sheets, cuts its page into <c>phone/</c> under its letter and lists it in pages.tsv.</summary>
    private async Task<bool> DrawTrialPages(
        string outPath, List<(string Name, CarbineRecipe Recipe)> recipes, List<CarbineStyle> trial)
    {
        var phoneDir = Path.Combine(outPath, "phone");
        var letters = PhoneLayout.TrialLetters(Directory.GetFiles(phoneDir, "*.png").Length, trial.Count);
        var lines = new System.Text.StringBuilder();
        for (var t = 0; t < trial.Count; t++)
        {
            var (letter, style) = (letters[t], trial[t]);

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

        return AppendPages(phoneDir, lines.ToString());
    }

    /// <summary>Draws each listed material set's page of the approved form into <c>phone/</c> under its letter and lists it in pages.tsv.</summary>
    private async Task<bool> DrawMaterialPages(string outPath, CarbineRecipe recipe, int number, List<SurfaceSet> materials)
    {
        var phoneDir = Path.Combine(outPath, "phone");
        var letters = PhoneLayout.TrialLetters(Directory.GetFiles(phoneDir, "*.png").Length, materials.Count);
        var lines = new System.Text.StringBuilder();
        for (var m = 0; m < materials.Count; m++)
        {
            var (letter, set) = (letters[m], materials[m]);
            var parts = CarbineForm.Build(recipe, CarbineStyle.Chosen, set.RimMetres);
            if (CarbineChecks.FirstFailure(parts) is { } failed)
            {
                Fail($"sheet: the material set {set.Name} fails the shape check: {failed}");
                return false;
            }

            var page = Image.CreateEmpty(PhoneLayout.Width, PhoneLayout.Height, false, Image.Format.Rgb8);
            foreach (var area in PhoneLayout.MaterialAreas)
            {
                if (await DrawMaterialArea(parts, set, area) is not { } image)
                {
                    return false;
                }

                page.BlitRect(image, new Rect2I(0, 0, area.Width, area.Height), new Vector2I(area.X, area.Y));
            }

            var path = Path.Combine(phoneDir, $"{letter}.png");
            var error = page.SavePng(path);
            if (error != Error.Ok)
            {
                Fail($"sheet: {path} could not be saved: {error}");
                return false;
            }

            GD.Print($"sheet: {path}");
            lines.Append(letter).Append('\t').Append(number).Append('\t').Append(set.Name).Append(": ").Append(MaterialRecipe).Append('\n');
        }

        return AppendPages(phoneDir, lines.ToString());
    }

    /// <summary>One area of a material page, drawn in a world of its own at the area's size and scale. Null after a failure.</summary>
    private async Task<Image?> DrawMaterialArea(IReadOnlyList<Part> parts, SurfaceSet set, MaterialArea area)
    {
        BuildScene(area.Width, area.Height, area.PixelsPerMetre);

        // The close view is centred on the receiver with what sits on it and under it; the stock, the barrel and the
        // magazine run out of the picture.
        var centred = area.View == MaterialView.Close
            ? parts.Where(p => p.Name is "receiver" or "grip" or "sight").ToList()
            : parts;
        CarbineScene.AddFormAt(viewport!, parts, -CarbineScene.Middle(centred), instances);
        if (area.View == MaterialView.Silhouette)
        {
            ShowSilhouette();
        }
        else
        {
            CarbineScene.ShowLit(environment, light, instances, set);
        }

        return await Capture(null);
    }

    /// <summary>Adds lines to the list of the telephone pages.</summary>
    private bool AppendPages(string phoneDir, string lines)
    {
        var tsv = Path.Combine(phoneDir, "pages.tsv");
        try
        {
            File.AppendAllText(tsv, lines);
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
    private static (Image Lit, Image Silhouette)? ReadApproved(string? dir, string kind)
    {
        if (dir is null)
        {
            GD.Print("phone: no approved sheets (none given)");
            return null;
        }

        var images = new List<Image>();
        foreach (var file in new[] { $"{kind}-lit.png", $"{kind}-silhouette.png" })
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

            foreach (var prefix in new[] { SheetPrefix, RecipesPrefix, OutPrefix, ApprovedPrefix, StylePrefix, TrialPrefix, MaterialsPrefix, TargetPages.Prefix })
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

    /// <summary>The sheet's world, with each form centred in its cell.</summary>
    private void BuildSheet(List<IReadOnlyList<Part>> forms)
    {
        BuildScene(SheetLayout.Width, SheetLayout.Height, SheetLayout.PixelsPerMetre);
        for (var i = 0; i < forms.Count; i++)
        {
            var (px, py) = SheetLayout.CellCentre(i);
            var cell = new Vector3(
                (px - SheetLayout.Width / 2f) / SheetLayout.PixelsPerMetre,
                (SheetLayout.Height / 2f - py) / SheetLayout.PixelsPerMetre,
                0);
            CarbineScene.AddForm(viewport!, forms[i], cell, instances);
        }
    }

    /// <summary>An empty world of its own, in place of the last one: the light, and an orthographic camera looking along -z.</summary>
    private void BuildScene(int width, int height, float pixelsPerMetre)
    {
        if (viewport is not null)
        {
            viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            viewport.QueueFree();
            instances.Clear();
        }

        viewport = new SubViewport
        {
            Size = new Vector2I(width, height),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            TransparentBg = false,
        };
        AddChild(viewport);

        environment = new WorldEnvironment { Environment = new Godot.Environment() };
        viewport.AddChild(environment);

        light = CarbineScene.AddLight(viewport);
        CarbineScene.AddCamera(viewport, height / pixelsPerMetre, CameraDistanceMetres);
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
    private void ShowLit() => CarbineScene.ShowLit(environment, light, instances);

    /// <summary>Lets a few frames be drawn, then gives the viewport's picture, saved as a PNG when a path is given.</summary>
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

        if (image.GetSize() != viewport.Size)
        {
            Fail($"sheet: the image is {image.GetWidth()} × {image.GetHeight()}, not {viewport.Size.X} × {viewport.Size.Y}");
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

    private void Finish(int code) => EngineExit.Quit(GetTree(), code, "sheet");
}

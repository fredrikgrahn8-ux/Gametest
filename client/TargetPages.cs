using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The telephone pages of the detailed carbine (<see cref="CarbineTarget"/>), a trial and not approved, drawn by the
/// sheet drawer when it is given <c>--target=&lt;file&gt;</c>: a TSV with the header <c>recipe</c> and one line, the name of a recipe
/// in the list. In daylight, as on the bench (<see cref="TargetScene"/>): first today's carbine over the target, from
/// the right and at the same scale; then the target obliquely from the front right, new over worn over hard used. Then the
/// library's examples, however many there are: from the right, all in one grey, which tells whether they are told apart by
/// their form alone, over the same in colour; and from behind in colour.
/// </summary>
internal static class TargetPages
{
    /// <summary>The option that asks for the pages.</summary>
    public const string Prefix = "--target=";

    // Which of the marks the second page shows, from above: new, worn and hard used.
    private static readonly int[] WornMarks = [0, 2, 3];

    // And which the examples are shown at.
    private const int Carried = 1;

    private const int SideMarginPixels = 20;
    private const float SideCameraMetres = 2f;
    private const float TurnedMargin = 1.06f;

    // From the right and a little from above; and as the one who carries it sees it, over the shoulder.
    private static readonly Basis FromTheSide = TargetScene.Turn(0.05f, 0);
    private static readonly Basis FromBehind = TargetScene.Turn(0.3f, 0.75f);

    /// <summary>Where in the recipe list the file's recipe is; null without a file. Anything else in the file is refused.</summary>
    /// <param name="file">The option's value, or null.</param>
    /// <param name="recipes">The recipe list.</param>
    /// <exception cref="FormatException">The file is not a header and one name, or the list lacks the name.</exception>
    public static int? Read(string? file, List<(string Name, CarbineRecipe Recipe)> recipes)
    {
        if (file is null)
        {
            return null;
        }

        var lines = File.ReadAllLines(file).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count != 2 || lines[0] != "recipe")
        {
            throw new FormatException($"{file} must hold the line 'recipe' and then the name of one recipe");
        }

        var index = recipes.FindIndex(r => r.Name == lines[1]);
        return index >= 0
            ? index
            : throw new FormatException($"the recipe list has no recipe '{lines[1]}', which {file} asks for");
    }

    /// <summary>
    /// Draws the pages into <c>phone/</c> under the next four letters and lists them in <c>pages.tsv</c>. Returns what went
    /// wrong, or null.
    /// </summary>
    /// <param name="host">A node in the tree, which the pictures' worlds are put under while they are drawn.</param>
    /// <param name="phoneDir">Where the sheet's own pages already are.</param>
    /// <param name="recipe">The recipe to draw.</param>
    /// <param name="number">Its number in the list, from 1.</param>
    public static async Task<string?> Draw(Node host, string phoneDir, CarbineRecipe recipe, int number)
    {
        try
        {
            using var scene = new TargetScene(pale: true);
            var form = WornForm.Of(recipe, CarbineMix.Of(CarbineLibrary.Examples[0]));
            var letters = PhoneLayout.TrialLetters(Directory.GetFiles(phoneDir, "*.png").Length, 4);
            await Save(await DrawSide(host, scene, CarbineForm.Build(recipe, CarbineStyle.Chosen), form), letters[0], "side");
            await Save(await DrawWorn(host, scene, form), letters[1], "new, worn, hard used");
            var family = CarbineLibrary.Examples.Select(e => (e.Name, WornForm.Of(recipe, CarbineMix.Of(e)))).ToList();
            await Save(await DrawFamily(host, scene, family, (FromTheSide, true), (FromTheSide, false)), letters[2], "examples, side");
            await Save(await DrawFamily(host, scene, family, (FromBehind, false)), letters[3], "examples, behind");
            return null;

            async Task Save(Image page, char letter, string name)
            {
                using (page)
                {
                    var path = Path.Combine(phoneDir, $"{letter}.png");
                    var error = page.SavePng(path);
                    if (error != Error.Ok)
                    {
                        throw new IOException($"{path} could not be saved: {error}");
                    }

                    GD.Print($"sheet: {path}");
                    await File.AppendAllTextAsync(Path.Combine(phoneDir, "pages.tsv"), $"{letter}\t{number}\ttarget: {name}\n");
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"target: {e.Message}";
        }
    }

    /// <summary>Today's carbine over the target, seen straight from the right, butt under butt and muzzle under muzzle.</summary>
    private static async Task<Image> DrawSide(
        Node host, TargetScene scene, IReadOnlyList<Part> todays, WornForm form)
    {
        var (upper, lower) = (Bounds(todays.Select(p => p.Mesh)), Bounds(form.Parts.Select(p => p.Mesh)));
        var both = upper.Merge(lower);
        var metresPerPixel = both.Size.X / (PhoneLayout.Width - 2 * SideMarginPixels);
        var viewport = NewViewport(host, scene.Daylight, PhoneLayout.Height);
        var camera = CarbineScene.AddCamera(viewport, PhoneLayout.Height * metresPerPixel, SideCameraMetres);
        TargetScene.AddSun(viewport).DirectionalShadowMaxDistance = camera.Position.Z + both.Size.Length();

        var quarter = PhoneLayout.Height / 4f * metresPerPixel;
        scene.AddToday(viewport, todays).Position = new Vector3(-both.GetCenter().X, quarter - upper.GetCenter().Y, 0);
        scene.AddTarget(viewport, form, Wear.None).Position = new Vector3(-both.GetCenter().X, -quarter - lower.GetCenter().Y, 0);
        return await Capture(viewport);
    }

    /// <summary>The target in the bench's start view, obliquely from the front right: new over worn over hard used.</summary>
    private static async Task<Image> DrawWorn(Node host, TargetScene scene, WornForm form)
    {
        var page = Image.CreateEmpty(PhoneLayout.Width, PhoneLayout.Height, false, Image.Format.Rgb8);
        var points = TargetScene.Corners(form.Parts.Select(p => p.Mesh));
        var height = PhoneLayout.Height / WornMarks.Length;
        var turn = TargetScene.Turn(TargetScene.StartPitch, TargetScene.StartYaw);
        var distance = TargetScene.FittingDistance(points, turn, Vector3.Zero, new Vector2(PhoneLayout.Width, height), TurnedMargin);
        var aside = TargetScene.Aside(points, turn, Vector3.Zero, distance);
        for (var i = 0; i < WornMarks.Length; i++)
        {
            var viewport = NewViewport(host, scene.Daylight, height);
            var camera = new Camera3D { Fov = TargetScene.FieldOfViewDegrees };
            viewport.AddChild(camera);
            var wear = new Wear(Wear.Marks[WornMarks[i]].Condition, 1);
            TargetScene.Pose(
                scene.AddTarget(viewport, form, wear), camera, TargetScene.AddSun(viewport), turn, Vector3.Zero,
                aside, distance, points.Max(p => p.Length()));
            using var view = await Capture(viewport);
            page.BlitRect(view, new Rect2I(0, 0, PhoneLayout.Width, height), new Vector2I(0, i * height));
        }

        return page;
    }

    /// <summary>
    /// All the examples once for each row that is asked for, row under row: turned like this, carried, and in their colours or
    /// all in one grey. All are drawn at one scale, in as many columns as lets them be largest.
    /// </summary>
    private static async Task<Image> DrawFamily(
        Node host, TargetScene scene, List<(string Name, WornForm Form)> family, params (Basis Turn, bool Grey)[] rows)
    {
        var page = Image.CreateEmpty(PhoneLayout.Width, PhoneLayout.Height, false, Image.Format.Rgb8);
        var points = family.Select(f => TargetScene.Corners(f.Form.Parts.Select(p => p.Mesh))).ToList();
        var area = new Vector2(PhoneLayout.Width, PhoneLayout.Height / rows.Length);
        using var grey = new StandardMaterial3D { AlbedoColor = new Color("#4f5255"), Roughness = 0.8f };
        foreach (var (row, (turn, isGrey)) in rows.Index())
        {
            var columns = TargetScene.Columns(family.Count, points, turn, area, TurnedMargin);
            var cell = TargetScene.Cell(family.Count, columns, area).Floor();
            var distance = points.Max(p => TargetScene.FittingDistance(p, turn, TargetScene.Bounds(p).GetCenter(), cell, TurnedMargin));
            foreach (var (place, (name, form)) in family.Index())
            {
                var viewport = NewViewport(host, scene.Daylight, (int)cell.Y, (int)cell.X);
                var camera = new Camera3D { Fov = TargetScene.FieldOfViewDegrees };
                viewport.AddChild(camera);
                var target = scene.AddTarget(viewport, form, new Wear(Wear.Marks[Carried].Condition, 1));
                foreach (var instance in target.GetChildren().OfType<GeometryInstance3D>().Where(_ => isGrey))
                {
                    instance.MaterialOverride = grey;
                }

                var middle = TargetScene.Bounds(points[place]).GetCenter();
                TargetScene.Pose(
                    target, camera, TargetScene.AddSun(viewport), turn, middle, TargetScene.Aside(points[place], turn, middle, distance),
                    distance, points[place].Max(p => p.DistanceTo(middle)));
                AddName(viewport, name);
                using var view = await Capture(viewport);
                if (place == 0)
                {
                    // Where there is no example the sheet goes on.
                    page.FillRect(new Rect2I(0, row * (int)area.Y, PhoneLayout.Width, (int)area.Y), view.GetPixel(view.GetWidth() - 1, 0));
                }

                var corner = new Vector2I(place % columns * (int)cell.X, row * (int)area.Y + place / columns * (int)cell.Y);
                page.BlitRect(view, new Rect2I(0, 0, (int)cell.X, (int)cell.Y), corner);
            }
        }

        return page;
    }

    /// <summary>The box round these forms.</summary>
    internal static Aabb Bounds(IEnumerable<Gametest.Generators.Mesh> forms) => TargetScene.Bounds(TargetScene.Corners(forms));

    /// <summary>A weapon's name, in the upper left corner of its view.</summary>
    internal static void AddName(SubViewport viewport, string name)
    {
        var word = new Label { Text = name, Position = new Vector2(8, 4) };
        word.AddThemeColorOverride("font_color", new Color("#1e2226"));
        viewport.AddChild(word);
    }

    /// <summary>An empty world of its own with these surroundings, which is drawn until it is captured.</summary>
    internal static SubViewport NewViewport(Node host, Godot.Environment surroundings, int height, int width = PhoneLayout.Width)
    {
        var viewport = new SubViewport
        {
            Size = new Vector2I(width, height),
            OwnWorld3D = true,
            Msaa3D = TargetScene.Smoothing,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        host.AddChild(viewport);
        viewport.AddChild(new WorldEnvironment { Environment = surroundings });
        return viewport;
    }

    /// <summary>The viewport's picture once its light has settled; the viewport is then freed.</summary>
    internal static async Task<Image> Capture(SubViewport viewport)
    {
        for (var i = 0; i < TargetScene.FramesToSettle; i++)
        {
            await viewport.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }

        var image = viewport.GetTexture().GetImage();
        viewport.Free();
        if (image is null || image.IsEmpty())
        {
            throw new IOException("the viewport gave no image (is there a display?)");
        }

        image.Convert(Image.Format.Rgb8);
        return image;
    }
}

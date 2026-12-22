using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Two telephone pages of the detailed carbine (<see cref="CarbineTarget"/>), a trial and not approved, drawn by the
/// sheet drawer when it is given <c>--target=&lt;file&gt;</c>: a TSV with the header <c>recipe</c> and one line, the name of a recipe
/// in the list. In daylight, as on the bench (<see cref="TargetScene"/>): first today's carbine over the target, from
/// the right and at the same scale; then the target obliquely from the front right over the same from behind left.
/// </summary>
internal static class TargetPages
{
    /// <summary>The option that asks for the pages.</summary>
    public const string Prefix = "--target=";

    private const int ViewHeight = PhoneLayout.Height / 2;
    private const int SideMarginPixels = 20;
    private const float SideCameraMetres = 2f;
    private const float TurnedMargin = 1.06f;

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
    /// Draws the pages into <c>phone/</c> under the next two letters and lists them in <c>pages.tsv</c>. Returns what went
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
            var parts = CarbineTarget.Build(recipe);
            var letters = PhoneLayout.TrialLetters(Directory.GetFiles(phoneDir, "*.png").Length, 2);
            await Save(await DrawSide(host, scene, recipe, CarbineForm.Build(recipe, CarbineStyle.Chosen), parts), letters[0], "side");
            await Save(await DrawTurned(host, scene, recipe, parts), letters[1], "turned");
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
        Node host, TargetScene scene, CarbineRecipe recipe, IReadOnlyList<Part> todays, IReadOnlyList<TargetPart> parts)
    {
        var (upper, lower) = (Bounds(todays.Select(p => p.Mesh)), Bounds(parts.Select(p => p.Mesh)));
        var both = upper.Merge(lower);
        var metresPerPixel = both.Size.X / (PhoneLayout.Width - 2 * SideMarginPixels);
        var viewport = NewViewport(host, scene, PhoneLayout.Height);
        var camera = CarbineScene.AddCamera(viewport, PhoneLayout.Height * metresPerPixel, SideCameraMetres);
        TargetScene.AddSun(viewport).DirectionalShadowMaxDistance = camera.Position.Z + both.Size.Length();

        var quarter = PhoneLayout.Height / 4f * metresPerPixel;
        scene.AddToday(viewport, todays).Position = new Vector3(-both.GetCenter().X, quarter - upper.GetCenter().Y, 0);
        scene.AddTarget(viewport, recipe, parts, Wear.None).Position = new Vector3(-both.GetCenter().X, -quarter - lower.GetCenter().Y, 0);
        return await Capture(viewport);
    }

    /// <summary>The target in the bench's start view, over the same turned half a turn more, so that its left side shows.</summary>
    private static async Task<Image> DrawTurned(Node host, TargetScene scene, CarbineRecipe recipe, IReadOnlyList<TargetPart> parts)
    {
        var page = Image.CreateEmpty(PhoneLayout.Width, PhoneLayout.Height, false, Image.Format.Rgb8);
        var points = TargetScene.Corners(parts.Select(p => p.Mesh));
        var size = new Vector2(PhoneLayout.Width, ViewHeight);
        for (var i = 0; i < 2; i++)
        {
            var viewport = NewViewport(host, scene, ViewHeight);
            var camera = new Camera3D { Fov = TargetScene.FieldOfViewDegrees };
            viewport.AddChild(camera);
            var turn = TargetScene.Turn(TargetScene.StartPitch, TargetScene.StartYaw + i * Mathf.Pi);
            var distance = TargetScene.FittingDistance(points, turn, Vector3.Zero, size, TurnedMargin);
            TargetScene.Pose(
                scene.AddTarget(viewport, recipe, parts, Wear.None), camera, TargetScene.AddSun(viewport), turn, Vector3.Zero,
                TargetScene.Aside(points, turn, Vector3.Zero, distance), distance, points.Max(p => p.Length()));
            using var view = await Capture(viewport);
            page.BlitRect(view, new Rect2I(0, 0, PhoneLayout.Width, ViewHeight), new Vector2I(0, i * ViewHeight));
        }

        return page;
    }

    private static Aabb Bounds(IEnumerable<Gametest.Generators.Mesh> forms) => TargetScene.Bounds(TargetScene.Corners(forms));

    private static SubViewport NewViewport(Node host, TargetScene scene, int height)
    {
        var viewport = new SubViewport
        {
            Size = new Vector2I(PhoneLayout.Width, height),
            OwnWorld3D = true,
            Msaa3D = TargetScene.Smoothing,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        host.AddChild(viewport);
        viewport.AddChild(new WorldEnvironment { Environment = scene.Daylight });
        return viewport;
    }

    /// <summary>The viewport's picture once its light has settled; the viewport is then freed.</summary>
    private static async Task<Image> Capture(SubViewport viewport)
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

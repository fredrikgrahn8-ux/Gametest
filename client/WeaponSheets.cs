using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The two sheets of the weapons that are played, for the sheet drawer's kind <c>weapons</c>: every weapon of the list in the
/// surfaces the game gives it, as used as one that is carried, and the same bodies black on white. Each is drawn straight from the right in a
/// view of its own, with its name over it, and laid in the grid of <see cref="SheetLayout"/>.
/// </summary>
internal static class WeaponSheets
{
    // How used a carried weapon is: the second of the marks.
    private const int Carried = 1;

    private const float CameraMetres = 2f;

    /// <summary>Draws both sheets. Nothing is saved here, so that what goes wrong on the way leaves no half drawing.</summary>
    /// <param name="host">A node in the tree, which the views are put under while they are drawn.</param>
    /// <param name="weapons">The list.</param>
    /// <exception cref="IOException">A view gave no picture.</exception>
    /// <exception cref="FormatException">A weapon is too large for its cell.</exception>
    public static async Task<(Image Lit, Image Silhouette)> Draw(Node host, IReadOnlyList<(string Name, CarbineLine Line)> weapons)
    {
        using var scene = new TargetScene(pale: true);
        using var paper = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Colors.White,
            AmbientLightSource = Godot.Environment.AmbientSource.Disabled,
        };
        using var black = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Colors.Black };
        var (lit, silhouette) = (NewSheet(), NewSheet());
        foreach (var (place, (name, line)) in weapons.Index())
        {
            var form = WornForm.Of(line.Recipe, line.Mix);
            if (!SheetLayout.Holds(WeaponMeasures.Of(line.Mix, line.Recipe, form.Parts).Box))
            {
                throw new FormatException($"the weapon '{name}' is too large for its cell and would be cut");
            }

            await Add(lit, place, name, form, scene.Daylight, null);
            await Add(silhouette, place, name, form, paper, black);
        }

        return (lit, silhouette);

        async Task Add(Image sheet, int place, string name, WornForm form, Godot.Environment surroundings, Material? all)
        {
            var viewport = TargetPages.NewViewport(host, surroundings, SheetLayout.CellHeight, SheetLayout.CellWidth);
            var camera = CarbineScene.AddCamera(viewport, SheetLayout.CellHeight / SheetLayout.WeaponPixelsPerMetre, CameraMetres);
            var box = TargetPages.Bounds(form.Parts.Select(p => p.Mesh));
            var weapon = scene.AddTarget(viewport, form, new Wear(Wear.Marks[Carried].Condition, 1));
            weapon.Position = -box.GetCenter();
            if (all is null)
            {
                TargetScene.AddSun(viewport).DirectionalShadowMaxDistance = camera.Position.Z + box.Size.Length();
            }

            foreach (var instance in weapon.GetChildren().OfType<GeometryInstance3D>().Where(_ => all is not null))
            {
                instance.MaterialOverride = all;
            }

            TargetPages.AddName(viewport, name);
            using var view = await TargetPages.Capture(viewport);
            if (place == 0)
            {
                // Where there is no weapon the sheet goes on.
                sheet.Fill(view.GetPixel(view.GetWidth() - 1, 0));
            }

            var (x, y) = SheetLayout.CellCentre(place);
            var corner = new Vector2I((int)x - (SheetLayout.CellWidth / 2), (int)y - (SheetLayout.CellHeight / 2));
            sheet.BlitRect(view, new Rect2I(Vector2I.Zero, view.GetSize()), corner);
        }
    }

    private static Image NewSheet() => Image.CreateEmpty(SheetLayout.Width, SheetLayout.Height, false, Image.Format.Rgb8);
}

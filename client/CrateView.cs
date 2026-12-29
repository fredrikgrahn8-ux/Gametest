using Gametest.Client.Gui;
using Gametest.Logic.Things;
using Gametest.Rules;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The crates the server sends as plain light-brown boxes of their measured size standing on the drawn ground, each
/// with a billboard label "crate, 5.8 kg" 0.4 m over its top, drawn within 30 m. The client rebuilds each recipe and
/// works the measures out with the same generator as the server. It keeps the crates of the last
/// <see cref="ThingsNear"/> only, in a pool made in code and reused between messages.
/// </summary>
public partial class CrateView : Node3D
{
    private const float LabelLiftMetres = 0.4f;
    private const float LabelRangeMetres = 30f;
    private const float MmPerMetre = 1000f;

    private static readonly Color PlywoodColour = new(0.78f, 0.62f, 0.40f);

    private readonly List<(MeshInstance3D Box, CrateRecipe Recipe, int Id)> shown = [];
    private uint lastTurn;

    private readonly List<(MeshInstance3D Box, BoxMesh Mesh, Label3D Label, NameLook Look)> pool = [];

    /// <summary>The crates of the last message shown, for the client to choose from when it picks one up.</summary>
    public ThingSeen[] Seen { get; private set; } = [];

    /// <summary>The boxes that are shown, each with what it is and its own number: whoever draws them in other forms does it in their places, and hides them by their layers.</summary>
    internal IEnumerable<(MeshInstance3D Box, CrateRecipe Recipe, int Id)> Shown => shown;

    /// <summary>
    /// A box round each thing that is drawn so near a place that it can be pointed at. One whose own form is not there yet is not drawn, nor its name; one that has it is turned as that is.
    /// </summary>
    /// <param name="near">The place.</param>
    internal IEnumerable<PointedBox> BoxesNear(Vector3 near)
    {
        foreach (var (box, recipe, id) in shown)
        {
            var isDressed = box.Layers == 0;
            if (box.Visible && box.Position.DistanceTo(near) <= Pointing.FarthestMetres + 1 && !(isDressed && box.GetNode<Label3D>("Label").Layers == 0))
            {
                var foot = box.Position - (recipe.HeightMm / (2 * MmPerMetre) * Vector3.Up);
                yield return GuiPointed.Thing(id, recipe, new(foot.X, foot.Y, foot.Z), isDressed ? -Mathf.RadToDeg(LandThings.Turn(id)) : 0);
            }
        }
    }

    /// <summary>Shows exactly these crates: reuses the boxes it has, makes more when needed and hides the rest.</summary>
    /// <param name="things">The newest message, an empty one clearing every crate; one older than the last shown is ignored.</param>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    public void ShowThings(ThingsNear things, Func<int, int, Vector3> onGround)
    {
        if (things.Turn < lastTurn)
        {
            // Crates move now, and an unreliable message can arrive late: an older picture is not shown.
            return;
        }

        lastTurn = things.Turn;
        var seen = things.Things ?? [];
        Seen = seen;
        shown.Clear();
        while (pool.Count < seen.Length)
        {
            pool.Add(MakeBox());
        }

        for (var i = 0; i < pool.Count; i++)
        {
            var (box, mesh, label, _) = pool[i];
            if (i >= seen.Length)
            {
                box.Visible = false;
                continue;
            }

            var at = onGround(seen[i].XCm, seen[i].ZCm);
            CrateRecipe recipe;
            try
            {
                recipe = seen[i].Recipe.ToRecipe();
            }
            catch (ArgumentOutOfRangeException)
            {
                box.Visible = false;
                continue;
            }

            if (!float.IsFinite(at.Y))
            {
                box.Visible = false;
                continue;
            }

            var measures = CrateMeasures.Of(recipe);
            var size = new Vector3(measures.WidthMm / MmPerMetre, measures.HeightMm / MmPerMetre, measures.DepthMm / MmPerMetre);
            mesh.Size = size;
            box.Position = at + (Vector3.Up * (size.Y / 2));
            label.Text = CrateLook.Label(seen[i].Id, recipe);
            label.Position = new Vector3(0, (size.Y / 2) + LabelLiftMetres, 0);
            box.Visible = true;
            shown.Add((box, recipe, seen[i].Id));
        }
    }

    /// <summary>The names as the quiet screen has them, or as they were made.</summary>
    /// <param name="quiet">Whether the quiet screen is up.</param>
    /// <param name="shows">Whether a thing is worth a name, by its place in centimetres.</param>
    /// <param name="seenBy">The camera.</param>
    internal void ShowNames(bool quiet, Func<ThingSeen, bool> shows, Camera3D seenBy)
    {
        for (var i = 0; i < Math.Min(pool.Count, Seen.Length); i++)
        {
            pool[i].Look.Be(quiet, seenBy);
            pool[i].Label.Visible = shows(Seen[i]);
        }
    }

    private (MeshInstance3D, BoxMesh, Label3D, NameLook) MakeBox()
    {
        var mesh = new BoxMesh();
        var box = new MeshInstance3D
        {
            Name = $"Crate{pool.Count}",
            Mesh = mesh,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = PlywoodColour },
            Visible = false,
        };
        var label = new Label3D
        {
            Name = "Label",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FixedSize = true,
            PixelSize = 0.0008f,
            FontSize = 32,
            OutlineSize = 8,
            Modulate = Colors.White,
            NoDepthTest = true,
            VisibilityRangeEnd = LabelRangeMetres,
        };
        box.AddChild(label);
        AddChild(box);
        return (box, mesh, label, new NameLook(label));
    }
}

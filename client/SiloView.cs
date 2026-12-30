using Gametest.Client.Gui;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The silo as a plain grey box standing on the drawn ground at its place, labelled "silo". What stops a body is <see cref="Silo.Solid"/>, the same box.
/// The ground and the ridge hide it as they hide anything.
/// </summary>
public partial class SiloView : Node3D
{
    private const float LabelAboveTopMetres = 0.5f;

    private static readonly Vector3 Size = new(Silo.WidthCm / 100f, Silo.HeightCm / 100f, Silo.DepthCm / 100f);

    private MeshInstance3D box = null!;
    private Label3D label = null!;
    private NameLook look = null!;

    /// <summary>Builds the box and its label; hidden until <see cref="Place"/> places it.</summary>
    public override void _Ready()
    {
        box = new MeshInstance3D
        {
            Name = "Silo",
            Mesh = new BoxMesh { Size = Size },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.45f, 0.45f) },
            Visible = false,
        };
        label = new Label3D
        {
            Name = "Label",
            Text = "silo",
            Position = Vector3.Up * ((Size.Y / 2) + LabelAboveTopMetres),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FixedSize = true,
            PixelSize = 0.0008f,
            FontSize = 32,
            OutlineSize = 8,
            Modulate = Colors.White,
            NoDepthTest = true,
        };
        box.AddChild(label);
        look = new NameLook(label);
        AddChild(box);
    }

    /// <summary>The box: whoever draws the silo in another form does it in its place, and hides it by its layers.</summary>
    internal MeshInstance3D Box => box;

    /// <summary>Whether it is drawn in the highland's form, which stands on legs that one sees between.</summary>
    internal bool HasLegs => box.Layers == 0;

    /// <summary>The boxes round it for the pointer; none while it is not drawn.</summary>
    internal IReadOnlyList<PointedBox> Pointed => box.Visible && box.Position - (Size.Y / 2 * Vector3.Up) is var foot
        ? GuiPointed.Silo(new(foot.X, foot.Y, foot.Z), HasLegs)
        : [];

    /// <summary>The name as the quiet screen has it, or as it was made.</summary>
    /// <param name="quiet">Whether the quiet screen is up.</param>
    /// <param name="shows">Whether it is worth a name from where the player is.</param>
    /// <param name="seenBy">The camera.</param>
    internal void ShowName(bool quiet, bool shows, Camera3D seenBy)
    {
        look.Be(quiet, seenBy);
        label.Visible = shows;
    }

    /// <summary>Stands the box on the ground at its centre, hidden where the ground is not finite.</summary>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    public void Place(Func<int, int, Vector3> onGround)
    {
        var at = onGround(Silo.XCm, Silo.ZCm);
        box.Visible = float.IsFinite(at.Y);
        box.Position = at + (Vector3.Up * (Size.Y / 2));
    }
}

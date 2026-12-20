using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The work sites of the world as plain grey boxes of 4 m by 3 m by 4 m standing on the drawn ground at their place.
/// The ground and the ridge hide them as they hide anything.
/// </summary>
public partial class WorkSiteView : Node3D
{
    private static readonly Vector3 Size = new(4f, 3f, 4f);

    private readonly List<(WorkSite Site, MeshInstance3D Box)> boxes = [];

    /// <summary>Builds a box for each work site in the world; hidden until <see cref="Place"/> places it.</summary>
    public override void _Ready()
    {
        foreach (var site in WorkSite.InWorld)
        {
            var box = new MeshInstance3D
            {
                Name = $"WorkSite{site.Id}",
                Mesh = new BoxMesh { Size = Size },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.5f, 0.5f) },
                Visible = false,
            };
            AddChild(box);
            boxes.Add((site, box));
        }
    }

    /// <summary>Stands each box on the ground at its site.</summary>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    public void Place(Func<int, int, Vector3> onGround)
    {
        foreach (var (site, box) in boxes)
        {
            var at = onGround(site.XCm, site.ZCm);
            box.Visible = float.IsFinite(at.Y);
            box.Position = at + (Vector3.Up * (Size.Y / 2));
        }
    }
}

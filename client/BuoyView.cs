using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The buoys of the world as posts: a grey cylinder 2 m tall and 0.2 m wide standing on the drawn ground, with a
/// sphere of 0.3 m on top, dark grey while the buoy does not notice the player and orange, unshaded, while it does.
/// A post is drawn only within <see cref="DrawRangeMetres"/> of the camera, as the bodies of other players are.
/// </summary>
public partial class BuoyView : Node3D
{
    /// <summary>Posts farther than this from the camera are not drawn, in metres.</summary>
    public const float DrawRangeMetres = SensorText.ShownWithinCm / 100f;

    private const float PostHeightMetres = 2f;
    private const float PostWidthMetres = 0.2f;
    private const float TopDiameterMetres = 0.3f;

    private static readonly Color PostColour = new(0.5f, 0.5f, 0.5f);
    private static readonly Color DarkColour = new(0.2f, 0.2f, 0.2f);
    private static readonly Color LitColour = Color.FromHtml("#ff8a00");

    private static readonly StandardMaterial3D LitMaterial = new()
    {
        AlbedoColor = LitColour,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };

    private static readonly StandardMaterial3D DarkMaterial = new() { AlbedoColor = DarkColour };

    private readonly Dictionary<byte, Post> posts = [];
    private Dictionary<byte, byte> channels = [];

    /// <summary>Builds a post for each sensor in the world; hidden until <see cref="Refresh"/> places it.</summary>
    public override void _Ready()
    {
        foreach (var sensor in Buoy.InWorld)
        {
            var root = new Node3D { Name = $"Buoy{sensor.Id}", Visible = false };
            root.AddChild(new MeshInstance3D
            {
                Name = "Post",
                Mesh = new CylinderMesh { TopRadius = PostWidthMetres / 2, BottomRadius = PostWidthMetres / 2, Height = PostHeightMetres },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = PostColour },
                Position = new Vector3(0, PostHeightMetres / 2, 0),
            });
            var top = new MeshInstance3D
            {
                Name = "Top",
                Mesh = new SphereMesh { Radius = TopDiameterMetres / 2, Height = TopDiameterMetres },
                Position = new Vector3(0, PostHeightMetres + (TopDiameterMetres / 2), 0),
            };
            root.AddChild(top);
            AddChild(root);
            posts[sensor.Id] = new Post(sensor, root, top);
        }
    }

    /// <summary>The posts: whoever draws them in another form does it in their places, and hides the post, but not the top, by its layers.</summary>
    internal IEnumerable<(Node3D Root, MeshInstance3D Post, bool IsLit)> Posts =>
        posts.Values.Select(p => (p.Root, p.Root.GetNode<MeshInstance3D>("Post"), ReferenceEquals(p.Top.MaterialOverride, LitMaterial)));

    /// <summary>Takes the newest own notices; a buoy missing from them does not notice.</summary>
    public void Show(You you)
    {
        var next = new Dictionary<byte, byte>();
        foreach (var notice in you.Sensors ?? [])
        {
            next[notice.SensorId] = notice.Channels;
        }

        channels = next;
    }

    /// <summary>
    /// Places each post on the ground at its sensor (<paramref name="onGround"/> gives the drawn point from
    /// centimetres), hides the ones beyond range of <paramref name="camera"/>, and colours each top.
    /// </summary>
    public void Refresh(Vector3 camera, Func<int, int, Vector3> onGround)
    {
        foreach (var (id, post) in posts)
        {
            var at = onGround(post.Sensor.XCm, post.Sensor.ZCm);
            var near = float.IsFinite(at.Y) && at.DistanceTo(camera) <= DrawRangeMetres;
            post.Root.Visible = near;
            if (!near)
            {
                continue;
            }

            post.Root.Position = at;
            var lit = channels.TryGetValue(id, out var c) && c != 0;
            var wanted = lit ? LitMaterial : DarkMaterial;
            if (!ReferenceEquals(post.Top.MaterialOverride, wanted))
            {
                post.Top.MaterialOverride = wanted;
            }
        }
    }

    private sealed record Post(Sensor Sensor, Node3D Root, MeshInstance3D Top);
}

using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The buoys of the world as posts: a grey cylinder 2 m tall and 0.2 m wide standing on the drawn ground, with a
/// sphere of 0.3 m on top, dark grey while the buoy does not notice the player and orange, unshaded, while it does.
/// A buoy of the line across the valley has a low light of its own besides, seen from afar in the dark, that turns orange
/// when it notices the player and for a while when it calls out that it notices another.
/// A post is drawn only within <see cref="DrawRangeMetres"/> of the camera, as the bodies of other players are.
/// </summary>
public partial class BuoyView : Node3D
{
    /// <summary>Posts farther than this from the camera are not drawn, in metres.</summary>
    public const float DrawRangeMetres = SensorText.ShownWithinCm / 100f;

    private const float PostHeightMetres = 2f;
    private const float PostWidthMetres = 0.2f;
    private const float TopDiameterMetres = 0.3f;
    private const float FarLightSize = 0.006f;
    private const ulong CallShownMs = 5_000;

    private static readonly Color PostColour = new(0.5f, 0.5f, 0.5f);
    private static readonly Color DarkColour = new(0.2f, 0.2f, 0.2f);
    private static readonly Color LitColour = Color.FromHtml("#ff8a00");

    private static readonly StandardMaterial3D LitMaterial = new()
    {
        AlbedoColor = LitColour,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };

    // The line's low light: dim, but unshaded, so that the night does not take it.
    private static readonly StandardMaterial3D LowMaterial = new()
    {
        AlbedoColor = Color.FromHtml("#8a7448"),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };

    private static readonly StandardMaterial3D DarkMaterial = new() { AlbedoColor = DarkColour };

    private static readonly StandardMaterial3D FarLowMaterial = Far(Color.FromHtml("#8a7448"));

    private static readonly StandardMaterial3D FarLitMaterial = Far(LitColour);

    private readonly Dictionary<byte, Post> posts = [];
    private readonly Dictionary<byte, ulong> calledAtMs = [];
    private Dictionary<byte, byte> channels = [];

    /// <summary>The buoys of the world the player is in.</summary>
    public IReadOnlyList<Sensor> Sensors { get; private set; } = Buoy.InWorld;

    /// <summary>
    /// Builds a post for each buoy of the world, with the line across the valley when the world has it; hidden until
    /// <see cref="Refresh"/> places it.
    /// </summary>
    /// <param name="withLine">Whether the line stands, from the welcome.</param>
    public void Raise(bool withLine)
    {
        Sensors = withLine ? BuoyLine.WithWorld : Buoy.InWorld;
        foreach (var post in posts.Values)
        {
            post.Root.QueueFree();
        }

        posts.Clear();
        calledAtMs.Clear();
        foreach (var sensor in Sensors)
        {
            var ofLine = BuoyLine.NumberOf(sensor.Id) > 0;
            var root = new Node3D { Name = $"Buoy{sensor.Id}", Visible = false };
            var mast = new MeshInstance3D
            {
                Name = "Post",
                Mesh = new CylinderMesh { TopRadius = PostWidthMetres / 2, BottomRadius = PostWidthMetres / 2, Height = PostHeightMetres },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = PostColour },
                Position = new Vector3(0, PostHeightMetres / 2, 0),
            };
            root.AddChild(mast);
            var top = new MeshInstance3D
            {
                Name = "Top",
                Mesh = new SphereMesh { Radius = TopDiameterMetres / 2, Height = TopDiameterMetres },
                Position = new Vector3(0, PostHeightMetres + (TopDiameterMetres / 2), 0),
            };
            root.AddChild(top);
            var light = ofLine ? FarLight() : null;
            if (light is not null)
            {
                root.AddChild(light);
            }

            AddChild(root);
            posts[sensor.Id] = new Post(sensor, root, mast, top, light);
        }
    }

    /// <summary>The posts: whoever draws them in another form does it in their places, and hides the post, but not the top, by its layers.</summary>
    internal IEnumerable<(Node3D Root, MeshInstance3D Post, bool IsLit)> Posts =>
        posts.Values.Select(p => (p.Root, p.Mast, ReferenceEquals(p.Top.MaterialOverride, LitMaterial)));

    /// <summary>A box round each post that is drawn, from its foot to the top of its sphere.</summary>
    internal IEnumerable<PointedBox> Pointed =>
        posts.Values.Where(p => p.Root.Visible).Select(p => new PointedBox(
            new(PointedKind.Buoy, p.Sensor.Id), new(p.Root.Position.X, p.Root.Position.Y, p.Root.Position.Z), TopDiameterMetres, PostHeightMetres + TopDiameterMetres, TopDiameterMetres));

    // A point of a few pixels at any distance, in the top's middle: near by the top hides it.
    private static MeshInstance3D FarLight() => new()
    {
        Name = "Light",
        Mesh = new QuadMesh { Size = new Vector2(FarLightSize, FarLightSize) },
        Position = new Vector3(0, PostHeightMetres + (TopDiameterMetres / 2), 0),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static StandardMaterial3D Far(Color colour) => new()
    {
        AlbedoColor = colour,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
        FixedSize = true,
    };

    /// <summary>A buoy calls out that it notices another player: it is lit for a while.</summary>
    /// <param name="sensorId">The buoy.</param>
    public void Call(byte sensorId) => calledAtMs[sensorId] = Time.GetTicksMsec();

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
            var lit = (channels.TryGetValue(id, out var c) && c != 0)
                || (calledAtMs.TryGetValue(id, out var called) && Time.GetTicksMsec() - called < CallShownMs);
            var unlit = post.Light is null ? DarkMaterial : LowMaterial;
            var wanted = lit ? LitMaterial : unlit;
            if (!ReferenceEquals(post.Top.MaterialOverride, wanted))
            {
                post.Top.MaterialOverride = wanted;
                if (post.Light is { } light)
                {
                    light.MaterialOverride = lit ? FarLitMaterial : FarLowMaterial;
                }
            }
        }
    }

    private sealed record Post(Sensor Sensor, Node3D Root, MeshInstance3D Mast, MeshInstance3D Top, MeshInstance3D? Light);
}

using Godot;

namespace Gametest.Client;

/// <summary>
/// The dark under those who stand and walk: a body keeps some of the sky's light from the ground by its feet, and where neither sun nor giant casts a shadow, as under a closed sky, a roof or a lamp, they would seem to float
/// without it. It darkens what is drawn there and does nothing else: a decal would also have had to say how rough the ground is, and on wet concrete a lamp's narrow reflection became a bright disc. Only who is drawn has one.
/// </summary>
internal sealed class LandFeet : IDisposable
{
    // The box that it is seen in: as broad as the shader's own, and so far above and below the feet.
    private static readonly Vector3 Reach = new(2, 0.7f, 2);

    private readonly Node3D node = new() { Name = "Feet" };
    private readonly List<MeshInstance3D> spots = [];
    private readonly BoxMesh box = new() { Size = Reach };

    // The shader's names, for those who stand so near that their dark meets one's own among others; and where nobody is.
    private static readonly StringName[] Beside = ["beside", "beside_too", "beside_last"];
    private static readonly StringName Share = "share";
    private static readonly StringName Haze = "haze";
    private static readonly Vector3 Nowhere = Vector3.One * 1e5f;

    // Before the mist, which lies over it.
    private readonly ShaderMaterial dark = new() { Shader = WornSurfaces.ShaderAt("res://materials/land_feet.gdshader"), RenderPriority = -1 };

    /// <summary>None yet, under the match.</summary>
    public LandFeet(Node parent) => parent.AddChild(node);

    /// <summary>Lies under all who are drawn.</summary>
    /// <param name="people">The people who are drawn, and those who are hidden.</param>
    /// <param name="ground">Which way the ground looks at a place, along x and z as it is drawn.</param>
    /// <param name="share">How much of the dark is seen, 0 to 1.</param>
    /// <param name="haze">How much of what is seen the weather takes in each metre.</param>
    public void Follow(IReadOnlyList<Node3D> people, Func<float, float, Vector3> ground, float share, float haze)
    {
        node.Visible = true;
        dark.SetShaderParameter(Share, share);
        dark.SetShaderParameter(Haze, haze);
        while (spots.Count < people.Count)
        {
            var one = new MeshInstance3D { Mesh = box, MaterialOverride = dark, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            spots.Add(one);
            node.AddChild(one);
        }

        for (var i = 0; i < spots.Count; i++)
        {
            spots[i].Visible = i < people.Count && people[i].IsVisibleInTree();
            if (spots[i].Visible)
            {
                Lie(spots[i], people[i], people, ground);
            }
        }
    }

    private static void Lie(MeshInstance3D spot, Node3D one, IReadOnlyList<Node3D> people, Func<float, float, Vector3> ground)
    {
        var at = one.GlobalPosition;
        // A turn from straight up to the ground's own way.
        spot.GlobalTransform = new Transform3D(new Basis(new Quaternion(Vector3.Up, ground(at.X, at.Z))), at);
        var near = people.Where(p => p != one && p.IsVisibleInTree() && p.GlobalPosition.DistanceSquaredTo(at) < Reach.X * Reach.X).Select(p => p.GlobalPosition).OrderBy(p => p.DistanceSquaredTo(at)).Take(Beside.Length).ToArray();
        for (var i = 0; i < Beside.Length; i++)
        {
            spot.SetInstanceShaderParameter(Beside[i], i < near.Length ? near[i] : Nowhere);
        }
    }

    /// <summary>Takes them away, for the old look.</summary>
    public void Hide() => node.Visible = false;

    public void Dispose()
    {
        node.Free();
        box.Dispose();
        dark.Dispose();
    }
}

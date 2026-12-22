using Godot;

namespace Gametest.Client;

/// <summary>
/// Where the figure with the carbine stands: the game's small-world ground, as the match draws it, and the match's own light
/// (<see cref="MatchLight"/>), at an hour that is chosen.
/// </summary>
internal sealed class HandsPlace : IDisposable
{
    /// <summary>
    /// Which way the figure faces, by the match's heading: so that by day the sun shines on the front of it and on the carbine's right side,
    /// where the camera begins, with the valley's side behind.
    /// </summary>
    public const double StartHeading = 230;

    // On the valley's floor, in the world's centimetres. The great ridge itself lies two kilometres off and rises so
    // slowly that nothing is seen of it from here but the horizon.
    private const int StartXCm = -120_000;
    private const int StartZCm = -65_000;

    // The match shares its shadow map evenly over 500 m, so that a figure's shadow is a blot that begins half a step from
    // its feet, and it seems to float. The reach is the same here, but the first of four parts covers only as far as the figure and what
    // is just behind it, wherever the camera is: so its shadow is as sharp near by as the map can draw it. The next covers what a long
    // shadow falls on, and the third the ground round about.
    private const float BehindFigureMetres = 1.6f;
    private const float NextPartMetres = 14f;
    private const float ThirdPartMetres = 60f;

    // The soft edge of a shadow is made of a few points, which close up are seen as a net of dots. Less soft it is too narrow for that.
    private const float NearShadowBlur = 0.6f;

    // Beyond the world's edge the match lets Terrain3D draw a flat ground without end. That costs a fifth of a frame on
    // integrated graphics, since it is asked for at every point of the picture; four flat pieces look the same.
    private const float WorldEdgeMetres = 1024 * GroundView.MatchSpacingCm / 100f;
    private const float FarMetres = 9_000f;
    private static readonly Color Earth = new(0.4f, 0.32f, 0.22f);

    // The heights are the same every time: they are worked out once, off the main thread, and kept until the game ends.
    private static Task<byte[]>? heights;

    private readonly MatchLight light;
    private readonly GroundView ground;

    /// <summary>The place in a 3D view of its own; there is no ground before <see cref="Prepare"/> is done.</summary>
    public HandsPlace(Node parent)
    {
        light = new MatchLight(parent);
        light.Sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits;
        light.Sun.DirectionalShadowSplit2 = NextPartMetres / light.Sun.DirectionalShadowMaxDistance;
        light.Sun.DirectionalShadowSplit3 = ThirdPartMetres / light.Sun.DirectionalShadowMaxDistance;
        light.Sun.ShadowBlur = NearShadowBlur;
        ground = new GroundView { Name = "Ground" };
        parent.AddChild(ground);
    }

    /// <summary>The ground, for the feet.</summary>
    public GroundView Ground => ground;

    /// <summary>The drawn point where the figure starts, its height as the ground is drawn.</summary>
    public Vector3 Start => OnGround(ground.Drawn(StartXCm / 100f, 0, StartZCm / 100f));

    /// <summary>The drawn point on the ground over or under this one.</summary>
    public Vector3 OnGround(Vector3 at) => at with { Y = ground.DrawnSurface(at.X, at.Z).Height };

    /// <summary>The ground, worked out as the match works it out and then given to Terrain3D; false when <paramref name="wanted"/> no longer holds.</summary>
    public async Task<bool> Prepare(Node3D figure, Func<bool> wanted)
    {
        if (!GroundView.Loads)
        {
            throw new InvalidOperationException("Terrain3D did not load, so there is no ground");
        }

        if (heights is null or { IsFaulted: true })
        {
            heights = Task.Run(() => GroundView.HeightBytes(GroundView.MatchSpacingCm));
        }

        var bytes = await heights;
        if (!wanted())
        {
            return false;
        }

        ground.Import(bytes, GroundView.MatchSpacingCm, figure, vertexGrid: false);
        Lighten();
        return true;
    }

    /// <summary>
    /// Takes away what costs time and is not seen: the same ground in a little more than half the time. The match draws it
    /// all; it is not touched from here.
    /// </summary>
    private void Lighten()
    {
        var terrain = ground.GetNode("Terrain");
        // The finest ground reaches half as far, still 55 m, and the ground is that much coarser beyond.
        terrain.Set("mesh_size", 24);
        var material = terrain.Get("material").AsGodotObject();
        // The earth's texture has neither bumps nor hollows of its own.
        material.Set("output_normal_map", false);
        material.Set("output_ambient_occlusion", false);
        material.Set("world_background", 0);

        const float middle = (WorldEdgeMetres + FarMetres) / 2;
        const float deep = FarMetres - WorldEdgeMetres;
        foreach (var (at, size) in new (Vector3, Vector2)[]
                 {
                     (new(0, 0, middle), new(2 * FarMetres, deep)), (new(0, 0, -middle), new(2 * FarMetres, deep)),
                     (new(middle, 0, 0), new(deep, 2 * WorldEdgeMetres)), (new(-middle, 0, 0), new(deep, 2 * WorldEdgeMetres)),
                 })
        {
            ground.AddChild(new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = size },
                Position = at,
                MaterialOverride = new StandardMaterial3D { AlbedoColor = Earth, Roughness = 0.5f },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    /// <summary>Lets the finest shadows reach as far as the figure, that the camera is so far from.</summary>
    public void DrawFinest(float metres)
    {
        var part = Math.Min(metres + BehindFigureMetres, NextPartMetres - 1) / light.Sun.DirectionalShadowMaxDistance;
        if (!Mathf.IsEqualApprox(part, light.Sun.DirectionalShadowSplit1))
        {
            light.Sun.DirectionalShadowSplit1 = part;
        }
    }

    /// <summary>The light of a time of day, as the match sets it in clear weather.</summary>
    public void ShowTime(uint dayMs) => light.ShowTime(dayMs);

    public void Dispose() => light.Dispose();
}

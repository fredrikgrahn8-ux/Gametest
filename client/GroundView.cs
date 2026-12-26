using System.Globalization;
using System.Runtime.InteropServices;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The small world's ground drawn by Terrain3D, made by reflection through ClassDB: the heights baked into a 32-bit
/// float image in metres (off the main thread, by <see cref="HeightBytes"/>), imported at the spacing as Terrain3D's
/// vertex spacing, with a plain earth texture and Terrain3D's collision built around a collision target. Terrain3D puts
/// the image on its own vertex grid, so the drawn ground may lie <see cref="DrawShift"/> west and south of the
/// ground's own coordinates; a scene draws everything shifted by it, through <see cref="Drawn"/> and
/// <see cref="WorldCm"/>. Used by "walk the ground" and by the test match.
/// </summary>
public partial class GroundView : Node3D, IDrawnGround
{
    /// <summary>The spacing the test match draws at: 2.3 m, the owner's choice in #53.</summary>
    public const int MatchSpacingCm = 230;

    private const int RegionSize = 1024;
    private const int WorldOriginCm = -200_000;
    private const int EarthTextureSize = 256;
    private static readonly Color EarthColour = new(0.4f, 0.32f, 0.22f);

    // Three points on the western slope of the ridge, z = 0, where an offset of the image would show in the heights.
    private static readonly int[] CheckXCm = [110_000, 105_000, 90_000];

    // Terrain3D's Terrain3DCollision.CollisionMode.DYNAMIC_GAME: collision is built around the collision target.
    private const int CollisionDynamicGame = 1;

    // Asked for several times in every picture: a name made anew each time is work for the garbage collector.
    private static readonly StringName GetHeight = "get_height";
    private static readonly StringName SetShaderParam = "set_shader_param";

    private Node3D? terrain;
    private GodotObject? drawn;
    private uint? terrainLayers;
    private bool castsShade = true;

    /// <summary>Whether the Terrain3D extension loaded, so the ground can be drawn.</summary>
    public static bool Loads => ClassDB.ClassExists("Terrain3D");

    /// <summary>Whether a Terrain3D is in place.</summary>
    public bool HasGround => terrain is not null;

    /// <summary>The spacing of the ground in place, in centimetres.</summary>
    public int SpacingCm { get; private set; }

    /// <summary>
    /// How far west and south of the samples' own coordinates the drawn ground lies, in metres. The samples start at
    /// −2000 m, which is not on Terrain3D's grid at 1.5 m or 2.3 m (1 m short of −2001): 0 at 1 m, 1 m at 1.5 and 2.3.
    /// </summary>
    public float DrawShift { get; private set; }

    /// <summary>The heights at <paramref name="cm"/> in metres, as the bytes of a 32-bit float image, row-major.</summary>
    public static byte[] HeightBytes(int cm)
    {
        var heights = GroundSamples.HeightsCm(Ground.SmallWorld, cm);
        var bytes = new byte[heights.Length * sizeof(float)];
        var metres = MemoryMarshal.Cast<byte, float>(bytes.AsSpan());
        for (var k = 0; k < heights.Length; k++)
        {
            metres[k] = heights[k] / 100f;
        }

        return bytes;
    }

    /// <summary>Takes the Terrain3D out of the tree and lets a frame pass, so it is gone before a new one comes.</summary>
    public async Task Drop()
    {
        if (terrain is null)
        {
            return;
        }

        RemoveChild(terrain);
        terrain.QueueFree();
        (terrain, terrainLayers, drawn) = (null, null, null);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>
    /// A new Terrain3D (by reflection, through ClassDB) at <paramref name="cm"/>, holding the baked
    /// <paramref name="bytes"/>, with its collision built around <paramref name="collisionTarget"/> and its vertex grid
    /// shown or not. The view must be in the tree. With a <paramref name="dress"/> it is drawn with that from the first (<see cref="Dress"/>).
    /// </summary>
    public void Import(byte[] bytes, int cm, Node3D collisionTarget, bool vertexGrid, Shader? dress = null)
    {
        var size = GroundSamples.SizeFor(cm);
        using var image = Image.CreateFromData(size, size, false, Image.Format.Rf, bytes);
        terrain = ClassDB.Instantiate("Terrain3D").AsGodotObject() as Node3D
                  ?? throw new InvalidOperationException("Terrain3D is not a Node3D");
        castsShade = true;
        terrain.Name = "Terrain";
        terrain.Set("vertex_spacing", cm / 100f);
        // Freeing the editor's textures needs the assets saved to a file; the scene keeps none, so it is off.
        terrain.Set("free_editor_textures", false);
        GiveEarth(terrain);
        if (dress is not null)
        {
            // Before it is in the tree: there it makes its own shader ready at once, if it has not another.
            terrain.Set("material", ClassDB.Instantiate("Terrain3DMaterial"));
            Dress(dress);
        }

        AddChild(terrain);
        if (terrain.FindChild("MouseViewport", recursive: true, owned: false) is SubViewport picking)
        {
            // It draws the ground once more to tell an editor what is under the mouse. Nobody asks it here, and the whole picture would wait for it at the first start.
            picking.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        }

        terrain.Call("change_region_size", RegionSize);
        terrain.Set("collision_target", collisionTarget);
        terrain.Set("collision_mode", CollisionDynamicGame);
        ShowVertexGrid(vertexGrid);
        var data = terrain.Get("data").AsGodotObject();
        (SpacingCm, drawn) = (cm, data);

        // The vertex at or west of the samples' first point; the image is placed a quarter of a step past it, so
        // Terrain3D's rounding to its grid lands on that vertex whether it rounds down or to the nearest.
        var vertexCm = (int)Math.Floor(WorldOriginCm / (double)cm) * cm;
        DrawShift = (WorldOriginCm - vertexCm) / 100f;
        var place = (vertexCm + (cm / 4f)) / 100f;
        using var images = new Godot.Collections.Array { image, default, default };
        data.Call("import_images", images, new Vector3(place, 0, place), 0f, 1f);
    }

    /// <summary>
    /// Compares the height Terrain3D draws with the ground's own near three points on the ridge's western slope:
    /// <c>drawn vs ground at &lt;cm&gt; cm: &lt;d&gt; m; between samples &lt;e&gt; m</c>, d the largest difference at the
    /// nearest sample points, where they must agree if the image sits where the heights were sampled, and e at the
    /// points themselves, between samples, where the drawn ground is Terrain3D's interpolation and the ground's finer
    /// unevenness is lost. Null when no ground is drawn.
    /// </summary>
    public string? CompareDrawn()
    {
        if (terrain is null)
        {
            return null;
        }

        var atSamples = 0f;
        var between = 0f;
        var zCm = OnSamples(0, SpacingCm);
        foreach (var xCm in CheckXCm)
        {
            var sampleXCm = OnSamples(xCm, SpacingCm);
            atSamples = Math.Max(atSamples, Math.Abs(DrawnHeight(sampleXCm, zCm) - (Ground.SmallWorld.HeightCm(sampleXCm, zCm) / 100f)));
            between = Math.Max(between, Math.Abs(DrawnHeight(xCm, 0) - (Ground.SmallWorld.HeightCm(xCm, 0) / 100f)));
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"drawn vs ground at {SpacingCm} cm: {atSamples:0.000} m; between samples {between:0.000} m");
    }

    /// <summary>The drawn ground's height at the world point (<paramref name="xCm"/>, <paramref name="zCm"/>), in metres; NaN without a ground.</summary>
    public float DrawnHeight(int xCm, int zCm) => DrawnSurface((xCm / 100f) - DrawShift, (zCm / 100f) - DrawShift).Height;

    /// <summary>
    /// The drawn ground at a drawn point (metres): its height, NaN without a ground, and its up (unit) vector.
    /// <para>
    /// Terrain3D's <c>get_height</c> gives the height of the grid vertex at or west and north of the point, not the
    /// surface between vertices (Godot 4.7.1, Terrain3D 1.1.0: measured, 19 December 2026), so on a slope it is up to a
    /// whole step's rise off. The surface is therefore interpolated here, bilinearly, between the four vertices around
    /// the point, each read a quarter of a step inside its own cell. Terrain3D draws each cell as two triangles, so the
    /// drawn surface may differ from this by a quarter of the cell's twist (<c>h00 + h11 - h10 - h01</c>) at most.
    /// </para>
    /// </summary>
    public (float Height, Vector3 Up) DrawnSurface(float xMetres, float zMetres)
    {
        if (terrain is null || drawn is not { } data || SpacingCm <= 0)
        {
            return (float.NaN, Vector3.Up);
        }

        var step = SpacingCm / 100f;
        var cellX = MathF.Floor(xMetres / step);
        var cellZ = MathF.Floor(zMetres / step);
        var fx = Math.Clamp((xMetres / step) - cellX, 0f, 1f);
        var fz = Math.Clamp((zMetres / step) - cellZ, 0f, 1f);
        float Vertex(float i, float k) => data.Call(GetHeight, new Vector3((i + 0.25f) * step, 0, (k + 0.25f) * step)).AsSingle();
        var h00 = Vertex(cellX, cellZ);
        var h10 = Vertex(cellX + 1, cellZ);
        var h01 = Vertex(cellX, cellZ + 1);
        var h11 = Vertex(cellX + 1, cellZ + 1);
        var height = (h00 * (1 - fx) * (1 - fz)) + (h10 * fx * (1 - fz)) + (h01 * (1 - fx) * fz) + (h11 * fx * fz);
        if (!float.IsFinite(height))
        {
            return (float.NaN, Vector3.Up);
        }

        var riseX = (((h10 - h00) * (1 - fz)) + ((h11 - h01) * fz)) / step;
        var riseZ = (((h01 - h00) * (1 - fx)) + ((h11 - h10) * fx)) / step;
        return (height, new Vector3(-riseX, 1, -riseZ).Normalized());
    }

    /// <summary>The drawn point of a world point in metres, <paramref name="y"/> unchanged.</summary>
    public Vector3 Drawn(float xMetres, float y, float zMetres) => new(xMetres - DrawShift, y, zMetres - DrawShift);

    /// <summary>How far from the world's middle a reported coordinate may be, in centimetres: 10 m inside the world.</summary>
    public const int InsideCm = 199_000;

    /// <summary>The world coordinate in whole centimetres of a drawn coordinate, kept 10 m inside the world.</summary>
    public int WorldCm(float drawnMetres) => KeptInside((int)MathF.Round((drawnMetres + DrawShift) * 100));

    /// <summary>A world coordinate in whole centimetres kept within <see cref="InsideCm"/> of the middle.</summary>
    public static int KeptInside(int cm) => Math.Clamp(cm, -InsideCm, InsideCm);

    /// <summary>
    /// Draws the ground with a shader of ours in place of Terrain3D's own, or gives it that back with null. Nothing but the picture is changed: the heights and what one stands on are the same.
    /// </summary>
    /// <returns>What tells the shader a value; null when there is no ground.</returns>
    internal Action<StringName, Variant>? Dress(Shader? shader)
    {
        if (terrain?.Get("material").AsGodotObject() is not { } material)
        {
            return null;
        }

        // In a look of ours it is on the land's own layer, for the light that the land itself throws back.
        // Terrain3D only gives the layer to what it builds from then on, and what is drawn now it built before: it does get that light by day, two to four hundredths of what it has. The look was approved with it.
        var own = terrainLayers ??= terrain.Call("get_render_layers").AsUInt32();
        terrain.Call("set_render_layers", shader is null ? own : (own & ~LandLight.ThingsLayer) | LandLight.LandLayer);
        material.Set("shader_override", shader!);
        material.Set("shader_override_enabled", shader is not null);
        // It takes the name as any other value, and that too is made once for each.
        var names = new Dictionary<StringName, Variant>();
        return (name, value) =>
        {
            if (!names.TryGetValue(name, out var kept))
            {
                names[name] = kept = name;
            }

            material.Call(SetShaderParam, kept, value);
        };
    }

    /// <summary>Whether the ground itself is drawn into the sun's shadow map; as Terrain3D has it from the beginning, it is.</summary>
    internal void Cast(bool on)
    {
        if (castsShade != on)
        {
            castsShade = on;
            terrain?.Set("cast_shadows", (int)(on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off));
        }
    }

    /// <summary>Terrain3D's vertex grid overlay (its material's <c>show_vertex_grid</c>), on or off.</summary>
    public void ShowVertexGrid(bool on)
    {
        if (terrain?.Get("material").AsGodotObject() is { } material)
        {
            material.Set("show_vertex_grid", on);
        }
    }

    /// <summary>The sample point nearest <paramref name="worldCm"/> at <paramref name="cm"/>, along one axis.</summary>
    private static int OnSamples(int worldCm, int cm) =>
        WorldOriginCm + ((int)Math.Round((worldCm - WorldOriginCm) / (double)cm) * cm);

    /// <summary>
    /// Terrain3D's assets with one plain earth texture in place of its checker, so the light alone shapes the ground
    /// and its facets. The texture is made here: earth brown, a faint grain, no file.
    /// </summary>
    private static void GiveEarth(GodotObject target)
    {
        using var grain = new Godot.FastNoiseLite { Frequency = 0.05f };
        using var picture = Image.CreateEmpty(EarthTextureSize, EarthTextureSize, false, Image.Format.Rgba8);
        for (var y = 0; y < EarthTextureSize; y++)
        {
            for (var x = 0; x < EarthTextureSize; x++)
            {
                var shade = 1f + (0.06f * grain.GetNoise2D(x, y));
                picture.SetPixel(x, y, new Color(EarthColour.R * shade, EarthColour.G * shade, EarthColour.B * shade, 0.5f));
            }
        }

        picture.GenerateMipmaps();
        using var albedo = ImageTexture.CreateFromImage(picture);
        using var earth = ClassDB.Instantiate("Terrain3DTextureAsset").AsGodotObject();
        earth.Set("name", "earth");
        earth.Set("albedo_texture", albedo);
        earth.Set("roughness", 0.5f);
        using var assets = ClassDB.Instantiate("Terrain3DAssets").AsGodotObject();
        assets.Call("set_texture_asset", 0, earth);
        target.Set("assets", assets);
    }
}

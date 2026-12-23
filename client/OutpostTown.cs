using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The outpost, drawn: its pieces in their levels of detail, its lamps, its smoke and its flags. It knows nothing of where it stands nor of whose weather and hour it is: its node is put at the town's middle and not turned,
/// and it is told by <see cref="Tell"/>.
/// </summary>
internal sealed class OutpostTown : IDisposable
{
    private const string PlainShader = "res://materials/outpost.gdshader";
    private const string FineShader = "res://materials/outpost_fine.gdshader";
    private const string ColoursPath = "res://outpost/surfaces_colour_height.webp";
    private const string FormsPath = "res://outpost/surfaces_normal_rough_ao.webp";

    // From here on a piece is drawn in the next level of detail, in metres from its middle. The two meet at one distance: with the engine's margins neither is drawn between them until one has come near or gone far.
    private static readonly float[] From = [0, 40, 150];
    private static readonly float[] FromSoon = [0, 22, 85];

    // The lamps are lit from when the sun is so low, 0 by day and 1 at the horizon, until it is there; and the light that goes out does so when it is so far into the night.
    private const float LitFrom = 0.62f;
    private const float LitAll = 0.9f;
    private const float LateUntil = 0.75f;

    private readonly List<ArrayMesh> meshes = [];
    private readonly List<(MeshInstance3D Instance, int Level)> drawn = [];
    private readonly List<MeshInstance3D> shades = [];
    private readonly Shader plain = WornSurfaces.ShaderAt(PlainShader);
    private readonly Shader fine = WornSurfaces.ShaderAt(FineShader);
    private readonly ShaderMaterial surface;
    private readonly ImageTexture3D around;
    private readonly ImageTexture chance;
    private readonly OutpostLights lights;
    private readonly OutpostAir air;
    private readonly OutpostThings things;
    private readonly bool hasRain;

    /// <summary>The outpost under a node.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="work">What has been worked out.</param>
    /// <param name="field">The fields of chance.</param>
    /// <param name="hasRain">Whether it draws the rain itself, as on the bench; in the match the drops are the land's.</param>
    public OutpostTown(Node parent, OutpostWork work, HighlandField field, bool hasRain = true)
    {
        this.hasRain = hasRain;
        using (var image = Image.CreateFromData(HighlandNoise.Size, HighlandNoise.Size, false, Image.Format.Rgba8, field.Bytes))
        {
            image.GenerateMipmaps();
            chance = ImageTexture.CreateFromImage(image);
        }

        around = AroundOf(work.Sky);
        surface = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(PlainShader) };
        surface.SetShaderParameter("colours", PlaceGround.Loaded(ColoursPath));
        surface.SetShaderParameter("forms", PlaceGround.Loaded(FormsPath));
        surface.SetShaderParameter("chance", chance);
        GiveAround(surface);
        for (var level = 0; level < work.Levels.Count; level++)
        {
            foreach (var piece in work.Levels[level].Pieces)
            {
                Add(piece, level);
            }
        }

        lights = new OutpostLights(Node, work.Levels[0].Lamps);
        air = new OutpostAir(Node, work.Levels[0].Smokes, chance, GiveAround);
        things = new OutpostThings(Node, work.Levels[0].Put, work.Crates, surface);
        parent.AddChild(Node);
        Set(PlaceAir.All[1]);
        Tell(0, 0, 0, 0, 1);
    }

    /// <summary>The node that all of it is under.</summary>
    public Node3D Node { get; } = new() { Name = "Outpost" };

    /// <summary>Puts the town's middle at a point; all of it stands there, and the forms have been worked out for the ground there.</summary>
    public void Stand(Vector3 at) => Node.Position = at;

    /// <summary>How much of the light is worked out: see <see cref="PlaceAir"/>.</summary>
    public void Set(PlaceAir setting)
    {
        lights.Set(setting);
        // Both have the same values, and what has been given for one is kept for the other.
        surface.Shader = setting.Contacts ? fine : plain;
        foreach (var (instance, level) in drawn)
        {
            var from = setting.Contacts ? From : FromSoon;
            instance.VisibilityRangeBegin = level > 0 ? from[level] : 0;
            instance.VisibilityRangeEnd = level + 1 < from.Length ? from[level + 1] : 0;
        }

        foreach (var shade in shades)
        {
            shade.VisibilityRangeEnd = (setting.Contacts ? From : FromSoon)[1];
        }
    }

    /// <summary>The hour and the weather, whosever they are.</summary>
    /// <param name="low">How low the sun is: 0 by day, 1 when it touches the horizon.</param>
    /// <param name="night">How far into the night it is, 0 to 1.</param>
    /// <param name="wet">How wet all that is out of doors is, 0 to 1.</param>
    /// <param name="raining">How hard it rains, 0 to 1.</param>
    /// <param name="wind">How strong the wind is, where 1 is a clear day's.</param>
    /// <param name="dim">How much darker than a clear day it is, 0 to 1: then too the lamps are lit.</param>
    public void Tell(float low, float night, float wet, float raining, float wind, float dim = 0)
    {
        var lit = Math.Max(Mathf.SmoothStep(LitFrom, LitAll, low), 0.75f * dim);
        surface.SetShaderParameter("lit", lit);
        surface.SetShaderParameter("lit_late", lit * (1 - Mathf.SmoothStep(LateUntil, LateUntil + 0.02f, night)));
        surface.SetShaderParameter("wet", wet);
        surface.SetShaderParameter("raining", raining);
        surface.SetShaderParameter("wind", wind);
        lights.Show(lit, Math.Max(raining, 0.6f * dim));
        var tone = new Color(0.66f, 0.68f, 0.7f).Lerp(new Color(0.42f, 0.36f, 0.35f), low).Lerp(new Color(0.05f, 0.06f, 0.085f), night);
        air.Tell(wind, hasRain ? raining : 0, tone.Darkened(0.35f * dim));
    }

    public void Dispose()
    {
        lights.Dispose();
        air.Dispose();
        things.Dispose();
        Node.Free();
        meshes.ForEach(m => m.Dispose());
        surface.Dispose();
        around.Dispose();
        chance.Dispose();
    }

    /// <summary>A form for a shader that moves its points itself: a way as normal, a corner as UV, a size as UV2.</summary>
    internal static ArrayMesh FormOf(List<Vector3> points, List<Vector3> ways, List<Vector2> corners, List<Vector2> sizes, List<Color> colours, List<int> indices)
    {
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Normal] = ways.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = corners.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.TexUV2] = sizes.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Color] = colours.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    private static ImageTexture3D AroundOf(OutpostSky sky)
    {
        const int layer = 2 * OutpostSky.Wide * OutpostSky.High;
        var layers = new Godot.Collections.Array<Image>();
        for (var z = 0; z < OutpostSky.Deep; z++)
        {
            layers.Add(Image.CreateFromData(OutpostSky.Wide, OutpostSky.High, false, Image.Format.Rg8, sky.Bytes.AsSpan(z * layer, layer).ToArray()));
        }

        var texture = new ImageTexture3D();
        var error = texture.Create(Image.Format.Rg8, OutpostSky.Wide, OutpostSky.High, OutpostSky.Deep, false, layers);
        foreach (var image in layers)
        {
            image.Dispose();
        }

        return error == Error.Ok ? texture : throw new InvalidOperationException($"the outpost's grid could not be made: {error}");
    }

    /// <summary>Gives a shader the grid of what is open to the sky, from the town's middle.</summary>
    internal void GiveAround(ShaderMaterial material)
    {
        material.SetShaderParameter("around", around);
        material.SetShaderParameter("around_from", new Vector3(OutpostSky.From.X, OutpostSky.From.Y, OutpostSky.From.Z));
        material.SetShaderParameter("around_size", new Vector3(OutpostSky.Size.X, OutpostSky.Size.Y, OutpostSky.Size.Z));
    }

    private void Add(OutpostPiece piece, int level)
    {
        var mesh = ToArrayMesh(piece.Mesh);
        meshes.Add(mesh);
        // The finest throws no shadow of its own: the next one's is thrown for it, and looks the same. Slabs throw none that is seen.
        var isYard = piece.Key == "yard";
        var instance = new MeshInstance3D
        {
            Name = $"{piece.Key}{level}", Mesh = mesh, MaterialOverride = surface,
            CastShadow = isYard || level == 0 ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        };
        Node.AddChild(instance);
        drawn.Add((instance, level));
        if (level == 1 && !isYard)
        {
            var shade = new MeshInstance3D
            {
                Name = $"{piece.Key}-shade", Mesh = mesh, MaterialOverride = surface, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
            };
            Node.AddChild(shade);
            shades.Add(shade);
        }
    }

    /// <summary>A piece for the engine: U's way as its tangent, the surface's own metres as UV, the weather as UV2 and the traits as colour.</summary>
    private static ArrayMesh ToArrayMesh(OutpostMesh piece)
    {
        var count = piece.Mesh.Positions.Length / 3;
        var (points, normals, tangents, laid, weather) = (new Vector3[count], new Vector3[count], new float[4 * count], new Vector2[count], new Vector2[count]);
        var traits = new Color[count];
        for (var i = 0; i < count; i++)
        {
            points[i] = At(piece.Mesh.Positions, i);
            normals[i] = At(piece.Mesh.Normals, i);
            (tangents[4 * i], tangents[(4 * i) + 1], tangents[(4 * i) + 2], tangents[(4 * i) + 3]) = (piece.Along[3 * i], piece.Along[(3 * i) + 1], piece.Along[(3 * i) + 2], 1);
            laid[i] = new Vector2(piece.Laid[2 * i], piece.Laid[(2 * i) + 1]);
            weather[i] = new Vector2(piece.Weather[2 * i], piece.Weather[(2 * i) + 1]);
            traits[i] = Color.Color8(piece.Traits[4 * i], piece.Traits[(4 * i) + 1], piece.Traits[(4 * i) + 2], piece.Traits[(4 * i) + 3]);
        }

        // The library winds a triangle counter-clockwise from outside, and the engine clockwise.
        var indices = (int[])piece.Mesh.Indices.Clone();
        for (var i = 0; i < indices.Length; i += 3)
        {
            (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        }

        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = points;
        arrays[(int)Godot.Mesh.ArrayType.Normal] = normals;
        arrays[(int)Godot.Mesh.ArrayType.Tangent] = tangents;
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = laid;
        arrays[(int)Godot.Mesh.ArrayType.TexUV2] = weather;
        arrays[(int)Godot.Mesh.ArrayType.Color] = traits;
        arrays[(int)Godot.Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
        return mesh;

        static Vector3 At(float[] numbers, int i) => new(numbers[3 * i], numbers[(3 * i) + 1], numbers[(3 * i) + 2]);
    }
}

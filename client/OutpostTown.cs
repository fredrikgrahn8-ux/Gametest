using Gametest.Generators;
using Gametest.Logic.Outposts;
using Godot;
using Mesh = Godot.Mesh;

namespace Gametest.Client;

/// <summary>
/// The outpost, drawn: its pieces in their levels of detail, its lamps, its smoke and its flags. It knows nothing of where it stands nor of whose weather and hour it is: its node is put at the town's middle and not turned,
/// and it is told by <see cref="Tell"/>.
/// </summary>
internal sealed class OutpostTown : IDisposable
{
    private const string PlainShader = "res://materials/outpost.gdshader";
    private const string FineShader = "res://materials/outpost_fine.gdshader";
    private const string YardShader = "res://materials/outpost_yard.gdshader";
    private const string SharedShader = "res://materials/outpost.gdshaderinc";
    private const string ColoursPath = "res://outpost/surfaces_colour_height.webp";
    private const string FormsPath = "res://outpost/surfaces_normal_rough_ao.webp";

    // From here on a piece is drawn in the next level of detail, in metres from its middle. The two meet at one distance: with the engine's margins neither is drawn between them until one has come near or gone far.
    private static readonly float[] From = [0, 40, 150];
    private static readonly float[] FromSoon = [0, 22, 85];

    // The lamps are lit from when the sun is so low, 0 by day and 1 at the horizon, until it is there; and the light that goes out does so when it is so far into the night.
    private const float LitFrom = 0.62f;
    private const float LitAll = 0.9f;
    private const float LateUntil = 0.75f;

    // Kept, for they are told in every picture: a text given instead would make a name each time.
    private static readonly StringName Lit = "lit";
    private static readonly StringName LitLate = "lit_late";
    private static readonly StringName Wet = "wet";
    private static readonly StringName Raining = "raining";
    private static readonly StringName Wind = "wind";

    private readonly List<ArrayMesh> meshes = [];
    private readonly List<(MeshInstance3D Instance, int Level)> drawn = [];
    private readonly List<MeshInstance3D> shades = [];
    private readonly ShaderMaterial surface = new();
    private readonly ShaderMaterial farther = new();
    // The rim of what was poured on the ground, near by. It has holes in it, and a surface with holes costs the card several times as much: the yard with this on all of it made a picture take three times as long.
    private readonly ShaderMaterial poured = new();
    private readonly Queue<Action> steps = new();
    private readonly Queue<string> coming;
    private readonly List<Resource> read = [];
    private readonly bool hasRain;
    private Shader? plain;
    private Shader? fine;
    private Shader? crumbling;
    private ImageTexture3D? around;
    private ImageTexture? chance;
    private OutpostLights? lights;
    private OutpostAir? air;

    /// <summary>
    /// The outpost under a node. It costs next to nothing to begin; all that takes time are steps (<see cref="AddNext"/>), and until the last of them is taken nothing may be asked of it but to stand somewhere, and to go.
    /// </summary>
    /// <param name="parent">The view.</param>
    /// <param name="work">What has been worked out.</param>
    /// <param name="field">The fields of chance.</param>
    /// <param name="isGradual">Whether its steps are taken by the caller, so that no frame has all of them; else all is there at once.</param>
    /// <param name="hasRain">Whether it draws the rain itself, as on the bench; in the match the drops are the land's.</param>
    public OutpostTown(Node parent, OutpostWork work, HighlandField field, bool isGradual = false, bool hasRain = true)
    {
        this.hasRain = hasRain;
        // The files are read beside the frames, one after the other, and are there when the forms are. What two shaders share comes before them: the engine loses count of an asking that is made in the middle of another.
        coming = new([SharedShader, PlainShader, FineShader, YardShader, ColoursPath, FormsPath, OutpostLights.GlowShader, .. OutpostAir.Shaders(hasRain)]);
        ResourceLoader.LoadThreadedRequest(coming.Peek());
        foreach (var piece in work.Ready)
        {
            Add(piece);
        }

        steps.Enqueue(() => chance = ChanceOf(field));
        AddAround(work.Sky);
        steps.Enqueue(Await);
        steps.Enqueue(() => plain = WornSurfaces.ShaderAt(PlainShader));
        steps.Enqueue(() => fine = WornSurfaces.ShaderAt(FineShader));
        steps.Enqueue(() => crumbling = WornSurfaces.ShaderAt(YardShader));
        steps.Enqueue(Dress);
        steps.Enqueue(() => lights = new OutpostLights(Node, work.Levels[0].Lamps));
        steps.Enqueue(() => air = new OutpostAir(Node, work.Levels[0].Smokes, chance!, hasRain ? GiveAround : null));
        steps.Enqueue(() =>
        {
            Set(PlaceAir.All[1]);
            Tell(0, 0, 0, 0, 1);
        });
        parent.AddChild(Node);
        while (!isGradual && AddNext())
        {
        }
    }

    /// <summary>The node that all of it is under.</summary>
    public Node3D Node { get; } = new() { Name = "Outpost" };

    /// <summary>Where one stands who keeps the weigh house's counter, from the town's middle: on the floor behind it, beside the display that the customer reads and not behind it. She looks south, out over the counter.</summary>
    /// <param name="ground">The ground's height at a point, from the town's middle, as the town was worked out for it.</param>
    public static Vector3 SellerAt(Func<double, double, double> ground)
    {
        // From the plot's south-west corner: the counter's middle is 8.5 m along it, and the floor 7 cm over the ground at the door.
        const float along = 8.05f;
        const float inside = 1.25f;
        var plot = OutpostPlan.Plot("weigh");
        return new Vector3((plot.On.WestCm / 100f) + along, (float)ground(plot.AtXCm / 100.0, plot.AtZCm / 100.0) + 0.07f, (plot.On.SouthCm / 100f) + inside);
    }

    /// <summary>Puts the town's middle at a point; all of it stands there, and the forms have been worked out for the ground there.</summary>
    public void Stand(Vector3 at) => Node.Position = at;

    /// <summary>Takes one more step of what is left, none of them long; false when all is there.</summary>
    public bool AddNext()
    {
        ReadOn();
        if (steps.TryDequeue(out var next))
        {
            next();
        }

        return steps.Count > 0;
    }

    /// <summary>How bright the middle of a lamp is that is seen from far off (<see cref="OutpostLights.Bright"/>).</summary>
    public void Bright(float much, float amongOthers) => lights!.Bright(much, amongOthers);

    /// <summary>How much of the light is worked out: see <see cref="PlaceAir"/>.</summary>
    public void Set(PlaceAir setting)
    {
        lights!.Set(setting);
        // The grain of every cause is only for what is near: from the next level of detail on nobody sees it, and it costs as much there.
        surface.Shader = setting.Contacts ? fine : plain;
        poured.Shader = setting.Contacts ? crumbling : plain;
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
        Give(Lit, lit);
        Give(LitLate, lit * (1 - Mathf.SmoothStep(LateUntil, LateUntil + 0.02f, night)));
        Give(Wet, wet);
        Give(Raining, raining);
        Give(Wind, wind);
        lights!.Show(lit, Math.Max(raining, 0.6f * dim));
        var tone = new Color(0.66f, 0.68f, 0.7f).Lerp(new Color(0.42f, 0.36f, 0.35f), low).Lerp(new Color(0.05f, 0.06f, 0.085f), night);
        air!.Tell(wind, hasRain ? raining : 0, tone.Darkened(0.35f * dim));
    }

    public void Dispose()
    {
        // It may be only half built: what was never begun is not there to be given up.
        steps.Clear();
        if (coming.TryPeek(out var file))
        {
            // Taken out, so that the engine lets go of the asking, and no more: it may be a shader that is held for the next match (WornSurfaces.Held).
            _ = ResourceLoader.LoadThreadedGet(file);
        }

        read.Clear();
        lights?.Dispose();
        air?.Dispose();
        Node.Free();
        meshes.ForEach(m => m.Dispose());
        surface.Dispose();
        farther.Dispose();
        poured.Dispose();
        around?.Dispose();
        chance?.Dispose();
    }

    // What is near and what is far off are of the same stuff.
    private void Give(StringName name, Variant value)
    {
        surface.SetShaderParameter(name, value);
        farther.SetShaderParameter(name, value);
        poured.SetShaderParameter(name, value);
    }

    /// <summary>The materials get what they draw with.</summary>
    private void Dress()
    {
        (surface.Shader, farther.Shader, poured.Shader) = (plain, plain, plain);
        Give("colours", PlaceGround.Loaded(ColoursPath));
        Give("forms", PlaceGround.Loaded(FormsPath));
        Give("chance", chance!);
        GiveAround(surface);
        GiveAround(farther);
        GiveAround(poured);
    }

    /// <summary>Takes the file that has been read, if one has, and asks for the next. It is held on to, so that whoever asks for it by its name has it at once; what went wrong with it is told there.</summary>
    private void ReadOn()
    {
        if (!coming.TryPeek(out var file) || ResourceLoader.LoadThreadedGetStatus(file) == ResourceLoader.ThreadLoadStatus.InProgress)
        {
            return;
        }

        coming.Dequeue();
        if (ResourceLoader.LoadThreadedGet(file) is { } found)
        {
            read.Add(found);
        }

        if (coming.TryPeek(out var next))
        {
            ResourceLoader.LoadThreadedRequest(next);
        }
    }

    /// <summary>The step that waits until all files have been read, for so short a while at a time that the frame does not feel it. All that comes after it needs them.</summary>
    private void Await()
    {
        if (coming.Count == 0)
        {
            return;
        }

        OS.DelayMsec(1);
        Action[] others = [.. steps];
        steps.Clear();
        steps.Enqueue(Await);
        foreach (var other in others)
        {
            steps.Enqueue(other);
        }
    }

    private static ImageTexture ChanceOf(HighlandField field)
    {
        using var image = Image.CreateFromData(HighlandNoise.Size, HighlandNoise.Size, false, Image.Format.Rgba8, field.Bytes);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>The steps that make the grid of what is open to the sky: its layers some at a time, and then all of it.</summary>
    private void AddAround(OutpostSky sky)
    {
        const int layer = 2 * OutpostSky.Wide * OutpostSky.High;
        const int atOnce = 24;
        var layers = new Godot.Collections.Array<Image>();
        for (var from = 0; from < OutpostSky.Deep; from += atOnce)
        {
            var first = from;
            steps.Enqueue(() =>
            {
                for (var z = first; z < Math.Min(first + atOnce, OutpostSky.Deep); z++)
                {
                    layers.Add(Image.CreateFromData(OutpostSky.Wide, OutpostSky.High, false, Image.Format.Rg8, sky.Bytes.AsSpan(z * layer, layer)));
                }
            });
        }

        steps.Enqueue(() =>
        {
            around = new ImageTexture3D();
            var error = around.Create(Image.Format.Rg8, OutpostSky.Wide, OutpostSky.High, OutpostSky.Deep, false, layers);
            foreach (var image in layers)
            {
                image.Dispose();
            }

            layers.Clear();
            if (error != Error.Ok)
            {
                throw new InvalidOperationException($"the outpost's grid could not be made: {error}");
            }
        });
    }

    /// <summary>Gives a shader the grid of what is open to the sky, from the town's middle.</summary>
    internal void GiveAround(ShaderMaterial material)
    {
        material.SetShaderParameter("around", around!);
        material.SetShaderParameter("around_from", new Vector3(OutpostSky.From.X, OutpostSky.From.Y, OutpostSky.From.Z));
        material.SetShaderParameter("around_size", new Vector3(OutpostSky.Size.X, OutpostSky.Size.Y, OutpostSky.Size.Z));
    }

    /// <summary>The steps that make a piece: its parts one after the other, all in one form, so that it changes its level of detail as one; and then what is seen of it.</summary>
    private void Add(OutpostReady piece)
    {
        var mesh = new ArrayMesh();
        meshes.Add(mesh);
        foreach (var part in piece.Parts)
        {
            steps.Enqueue(() => AddPart(mesh, part, part.IsRim ? poured : piece.Level > 0 ? farther : surface));
        }

        steps.Enqueue(() => AddInstance(piece.Key, piece.Level, mesh));
    }

    private static void AddPart(ArrayMesh mesh, OutpostPart part, ShaderMaterial material)
    {
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = part.Points;
        arrays[(int)Mesh.ArrayType.Normal] = part.Normals;
        arrays[(int)Mesh.ArrayType.Tangent] = part.Tangents;
        arrays[(int)Mesh.ArrayType.TexUV] = part.Laid;
        arrays[(int)Mesh.ArrayType.TexUV2] = part.Weather;
        arrays[(int)Mesh.ArrayType.Color] = part.Traits;
        arrays[(int)Mesh.ArrayType.Index] = part.Indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, material);
    }

    private void AddInstance(string key, int level, ArrayMesh mesh)
    {
        // The finest throws no shadow of its own: the next one's is thrown for it, and looks the same. Slabs throw none that is seen.
        var isYard = key == "yard";
        var instance = new MeshInstance3D
        {
            Name = $"{key}{level}", Mesh = mesh,

            // The slabs are ground, and get no more of the sky's light than the land beside them.
            Layers = isYard ? LandLight.LandLayer : LandLight.ThingsLayer,
            CastShadow = isYard || level == 0 ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
        };
        Node.AddChild(instance);
        drawn.Add((instance, level));
        if (level == 1 && !isYard)
        {
            var shade = new MeshInstance3D
            {
                Name = $"{key}-shade", Mesh = mesh, MaterialOverride = farther, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
            };
            Node.AddChild(shade);
            shades.Add(shade);
        }
    }
}

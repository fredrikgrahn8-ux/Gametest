using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The scanned rock of the highland place (<c>client/rocks/</c>, see <c>SOURCES.md</c> there): the red cliff, a block of it on the plain, stones in bulk, and the gravel at one's
/// feet, of which each cell draws only as many as can be told apart from where the camera is. Each form has its smaller levels of detail from when Godot imported it, and the
/// engine picks among them.
/// </summary>
internal sealed class PlaceRocks : IDisposable
{
    private const string Folder = "res://rocks/";

    // The shader's own: from where gravel is taken away, and where the last of it is gone.
    private const float NearMetres = 3;

    // Those at one's feet have more sides.
    private const float NearFormMetres = 2.5f;
    private const float GoneMetres = 14;
    private const float Thins = 1.2f;

    // Small stones are no more than a pixel or two from here on.
    private const float SmallStonesMetres = 48;

    private static readonly string[] Files = ["cliff", "stones"];

    /// <summary>The light falls by the pictures and not by the triangles, so that a form may be simpler than others are at the same distance.</summary>
    internal const float Detail = 0.3f;

    // The cliff is one form and so long that the engine always takes some of it to be close by: which of its three it is, is decided here, by how far off the nearest of it is.
    private static readonly float[] CliffFrom = [0, 15, 80];

    private readonly Node3D node = new() { Name = "Rocks" };
    private readonly List<(MultiMeshInstance3D Instance, MultiMesh Stones, Vector3 At, int Count, Godot.Mesh Near, Godot.Mesh Far)> gravel = [];
    private readonly List<MultiMesh> stones = [];
    private readonly Dictionary<string, Godot.Mesh> forms;
    private readonly Godot.Mesh[] edgeForms;
    private readonly ShaderMaterial cliff;
    private readonly ShaderMaterial loose;
    private readonly ShaderMaterial pebbles;
    private MeshInstance3D edge = null!;

    /// <summary>Everything of the place that is read from files, one after the other and a frame for each: all at once would stop the picture, and leave the engine with room for all of it at once for as long as it runs.</summary>
    /// <returns>What was read, to be held for as long as somebody asks for it again.</returns>
    public static async Task<IReadOnlyList<Resource>> Read(SceneTree tree, CancellationToken given)
    {
        string[] paths = [PlaceGround.ColoursPath, PlaceGround.FormsPath, .. Files.SelectMany(f => new[] { $"{Folder}{f}_colour.webp", $"{Folder}{f}_form.webp", $"{Folder}{f}.glb" })];
        var read = new List<Resource>();
        foreach (var path in paths)
        {
            ResourceLoader.LoadThreadedRequest(path);
            while (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }

            read.Add(ResourceLoader.LoadThreadedGet(path) ?? throw new InvalidOperationException($"{path} could not be loaded"));
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            given.ThrowIfCancellationRequested();
        }

        return read;
    }

    /// <summary>All of it in a 3D view.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="work">Where the stones lie.</param>
    /// <param name="maps">What the shaders read; it is the caller's.</param>
    public PlaceRocks(Node parent, PlaceWork work, PlaceMaps maps)
    {
        forms = Files.SelectMany(FormsIn).ToDictionary(f => f.Name, f => f.Form);
        edgeForms = [.. CliffFrom.Select((_, i) => forms[$"cliff{i}"])];
        Room = new HighlandRoom(Bare(edgeForms[0]), Bare(forms["block"]), work.Form);
        cliff = NewRock("cliff", "cliff", maps);
        cliff.SetShaderParameter("fine_colours", PlaceGround.Loaded(PlaceGround.ColoursPath));
        cliff.SetShaderParameter("fine_forms", PlaceGround.Loaded(PlaceGround.FormsPath));
        loose = NewRock("rock", "stones", maps);
        pebbles = NewRock("gravel", "stones", maps);
        pebbles.SetShaderParameter("near_metres", NearMetres);
        pebbles.SetShaderParameter("gone_metres", GoneMetres);
        AddCliff(work.Form);
        foreach (var group in work.Rocks.Groups)
        {
            var (instance, bulk) = InBulk(FormOf(group.Shape, group.Level), group.Numbers, loose, group.Class.ToString());
            instance.CastShadow = group.Class == HighlandRockClass.Big ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            instance.VisibilityRangeEnd = group.Class == HighlandRockClass.Big ? 0 : SmallStonesMetres;
            stones.Add(bulk);
        }

        foreach (var cell in work.Pebbles)
        {
            var (instance, bulk) = InBulk(FormOf(cell.Shape, HighlandStone.Coarsest), cell.Numbers, pebbles, "Pebbles");
            instance.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            gravel.Add((instance, bulk, new Vector3((float)cell.X, (float)cell.Y, (float)cell.Z), cell.Count, FormOf(cell.Shape, HighlandStone.Coarse), FormOf(cell.Shape, HighlandStone.Coarsest)));
        }

        parent.AddChild(node);
    }

    /// <summary>Where there is room for the camera before the rock.</summary>
    public HighlandRoom Room { get; }

    /// <summary>Shows it, or takes it all away.</summary>
    public void Show(bool on) => node.Visible = on;

    /// <summary>The sun is so low, 0 to 1.</summary>
    public void ShowLow(float low)
    {
        foreach (var material in new[] { cliff, loose, pebbles })
        {
            material.SetShaderParameter("low", low);
        }
    }

    /// <summary>Draws the cliff in as much detail, and of each cell of gravel as much, as is worth it from here.</summary>
    public void LookFrom(Vector3 camera)
    {
        var from = HighlandGround.FromCliff(camera.X, camera.Z);
        var level = Array.FindLastIndex(CliffFrom, f => from >= f);
        if (edge.Mesh != edgeForms[level])
        {
            edge.Mesh = edgeForms[level];
        }

        const float half = (float)HighlandGravel.CellMetres / 2;
        foreach (var (instance, bulk, at, count, near, distant) in gravel)
        {
            var off = (camera - at).Abs() - new Vector3(half, 1, half);
            var away = new Vector3(Math.Max(off.X, 0), Math.Max(off.Y, 0), Math.Max(off.Z, 0)).Length();
            // As in the shader, for the nearest of them: one more is there, too small to be seen, when it is about to grow.
            var left = 1.25f * MathF.Pow(NearMetres / Math.Max(away, NearMetres), Thins);
            var drawn = away > GoneMetres ? 0 : Math.Min(count, (int)(count * left) + 1);
            instance.Visible = drawn > 0;
            var form = away < NearFormMetres ? near : distant;
            if (bulk.Mesh != form)
            {
                bulk.Mesh = form;
            }

            if (bulk.VisibleInstanceCount != drawn)
            {
                bulk.VisibleInstanceCount = drawn;
            }
        }
    }

    public void Dispose()
    {
        node.Free();
        stones.ForEach(s => s.Dispose());
        gravel.ForEach(g => g.Stones.Dispose());
        cliff.Dispose();
        loose.Dispose();
        pebbles.Dispose();
    }

    private static ShaderMaterial NewRock(string shader, string name, PlaceMaps maps)
    {
        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt($"res://materials/highland_{shader}.gdshader") };
        maps.GiveTo(material);
        material.SetShaderParameter("colours", Loaded<Texture2D>($"{name}_colour.webp"));
        material.SetShaderParameter("forms", Loaded<Texture2D>($"{name}_form.webp"));
        return material;
    }

    internal static T Loaded<T>(string file)
        where T : class => GD.Load<T>(Folder + file) ?? throw new InvalidOperationException($"the scanned rock {file} could not be loaded");

    /// <summary>The forms in one file, by their names.</summary>
    internal static IEnumerable<(string Name, Godot.Mesh Form)> FormsIn(string file)
    {
        var scene = Loaded<PackedScene>(file + ".glb").Instantiate();
        try
        {
            return [.. scene.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().Select(m => (m.Name.ToString(), m.Mesh))];
        }
        finally
        {
            scene.Free();
        }
    }

    /// <summary>A form's points and triangles for the library, which reckons with nothing else.</summary>
    private static Generators.Mesh Bare(Godot.Mesh form)
    {
        using var arrays = form.SurfaceGetArrays(0);
        return new Generators.Mesh([.. arrays[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array().SelectMany(p => new[] { p.X, p.Y, p.Z })], [], arrays[(int)Godot.Mesh.ArrayType.Index].AsInt32Array());
    }

    /// <summary>A stone's form: its shape is a letter, from a, and its level a number.</summary>
    private Godot.Mesh FormOf(int shape, int level) => forms[$"{(char)('a' + shape)}{level}"];

    private (MultiMeshInstance3D Instance, MultiMesh Stones) InBulk(Godot.Mesh form, float[] numbers, ShaderMaterial material, string name)
    {
        var bulk = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = form, InstanceCount = numbers.Length / HighlandRockGroup.NumbersEach,
        };
        bulk.Buffer = numbers;
        var instance = new MultiMeshInstance3D { Name = $"{name}{node.GetChildCount()}", Multimesh = bulk, MaterialOverride = material, LodBias = Detail };
        node.AddChild(instance);
        return (instance, bulk);
    }

    private void AddCliff(HighlandMesh ground)
    {
        // Its own x runs along the edge and its z out of the face, towards the silo.
        var half = 0.5f * MathF.Sqrt(2);
        var turned = new Basis(new Vector3(-half, 0, half), Vector3.Up, new Vector3(-half, 0, -half));
        edge = new MeshInstance3D
        {
            Name = "Cliff", Mesh = edgeForms[1], MaterialOverride = cliff,
            Transform = new Transform3D(turned, new Vector3((float)HighlandGround.EdgeMiddle.X, (float)HighlandGround.EdgeBase, (float)HighlandGround.EdgeMiddle.Z)),
        };
        node.AddChild(edge);
        var (block, middle) = HighlandWay.BlockStands;
        node.AddChild(new MeshInstance3D
        {
            Name = "Block", LodBias = Detail, Mesh = forms["block"], MaterialOverride = cliff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Transform = new Transform3D(
                new Basis(new Vector3(block.M11, block.M12, block.M13), new Vector3(block.M21, block.M22, block.M23), new Vector3(block.M31, block.M32, block.M33)),
                new Vector3(middle.X, middle.Y + ground.Drawn(middle.X, middle.Z).Height, middle.Z)),
        });
    }
}

using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The small things that stand about at the outpost: ready-made ones, all of a kind in one call (<c>client/outpost/things.glb</c>, see <c>SOURCES.md</c> there), and crates of the game's own, each as used as chance has it.
/// </summary>
internal sealed class OutpostThings : IDisposable
{
    private const string Folder = "res://outpost/";
    private const string Shader = "res://materials/outpost_thing.gdshader";

    // Up to here a thing is drawn finely, and from here it is no more than a few pixels.
    private const float NearMetres = 16;
    private const float GoneMetres = 75;
    private const float CrateShadowMetres = 40;

    private readonly ShaderMaterial surface;
    private readonly List<MultiMesh> bulks = [];
    private readonly List<ThingSurfaces> crates = [];
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();

    /// <summary>The things under the outpost's node.</summary>
    /// <param name="parent">The node.</param>
    /// <param name="put">Where they stand.</param>
    /// <param name="crateForms">The crates' forms, by their names.</param>
    /// <param name="give">Gives a material the grid of what is open to the sky.</param>
    public OutpostThings(Node3D parent, IReadOnlyList<OutpostThing> put, IReadOnlyDictionary<string, ThingForm> crateForms, Action<ShaderMaterial> give)
    {
        surface = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(Shader) };
        surface.SetShaderParameter("colours", Loaded<Texture2D>("things_colour.webp"));
        surface.SetShaderParameter("forms", Loaded<Texture2D>("things_form.webp"));
        give(surface);
        var forms = FormsIn("things.glb");
        foreach (var kind in put.Where(p => !crateForms.ContainsKey(p.Form)).GroupBy(p => p.Form))
        {
            Transform3D[] places = [.. kind.Select(p => Placed(p.At))];
            // Each lies in one part of the yard or another, and a bulk is taken as a whole: so each part has its own.
            foreach (var part in places.GroupBy(p => ((int)MathF.Floor(p.Origin.X / 12), (int)MathF.Floor(p.Origin.Z / 12))))
            {
                AddBulk(parent, forms[kind.Key + "0"], [.. part], 0, NearMetres, true);
                AddBulk(parent, forms[kind.Key + "1"], [.. part], NearMetres, GoneMetres, false);
            }
        }

        AddCrates(parent, put, crateForms);
    }

    /// <summary>What the outpost is told, for the things that are not of its own surface.</summary>
    public void Tell(string name, Variant value) => surface.SetShaderParameter(name, value);

    public void Dispose()
    {
        bulks.ForEach(b => b.Dispose());
        crates.ForEach(c => c.Dispose());
        surface.Dispose();
        chance.Dispose();
    }

    /// <summary>A frame of the library's, whose rows are its ways, for the engine.</summary>
    internal static Transform3D Placed(System.Numerics.Matrix4x4 at) => new(
        new Basis(new Vector3(at.M11, at.M12, at.M13), new Vector3(at.M21, at.M22, at.M23), new Vector3(at.M31, at.M32, at.M33)), new Vector3(at.M41, at.M42, at.M43));

    private static T Loaded<T>(string file)
        where T : class => GD.Load<T>(Folder + file) ?? throw new InvalidOperationException($"the outpost's {file} could not be loaded");

    private static Dictionary<string, Godot.Mesh> FormsIn(string file)
    {
        var scene = Loaded<PackedScene>(file).Instantiate();
        try
        {
            return scene.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>().ToDictionary(m => m.Name.ToString(), m => m.Mesh);
        }
        finally
        {
            scene.Free();
        }
    }

    private void AddBulk(Node3D parent, Godot.Mesh form, Transform3D[] places, float from, float to, bool throwsShadow)
    {
        var bulk = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = form, InstanceCount = places.Length };
        for (var i = 0; i < places.Length; i++)
        {
            bulk.SetInstanceTransform(i, places[i]);
        }

        bulks.Add(bulk);
        parent.AddChild(new MultiMeshInstance3D
        {
            Name = $"Things{parent.GetChildCount()}", Multimesh = bulk, MaterialOverride = surface,
            CastShadow = throwsShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeBegin = from, VisibilityRangeEnd = to,
        });
    }

    private void AddCrates(Node3D parent, IReadOnlyList<OutpostThing> put, IReadOnlyDictionary<string, ThingForm> crateForms)
    {
        var made = crateForms.ToDictionary(f => f.Key, f => new ThingSurfaces(f.Value, chance));
        crates.AddRange(made.Values);
        foreach (var (thing, i) in put.Where(p => made.ContainsKey(p.Form)).Select((t, i) => (t, i)))
        {
            var node = new Node3D { Name = $"Crate{i}", Transform = Placed(thing.At) };
            made[thing.Form].AddTo(node, new Wear(Wear.Marks[1 + (i % 2)].Condition, 1) with { Seed = (31 + (101 * i)) & 0xffff }, surface);
            foreach (var body in node.GetChildren().OfType<GeometryInstance3D>())
            {
                body.VisibilityRangeEnd = body.Name == "body" || body.Name == "shell" || body.Name == "lid" ? GoneMetres : CrateShadowMetres;
            }

            parent.AddChild(node);
        }
    }
}

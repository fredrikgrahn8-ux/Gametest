using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>The small things that stand about at the outpost: crates of the game's own, each as used as chance has it.</summary>
internal sealed class OutpostThings : IDisposable
{
    // From here a crate is no more than a few pixels, and it throws no shadow that anybody sees from here.
    private const float GoneMetres = 75;
    private const float CrateShadowMetres = 40;

    private readonly List<ThingSurfaces> crates = [];
    private readonly ImageTexture3D chance = WornSurfaces.NewChance();

    /// <summary>The things under the outpost's node.</summary>
    /// <param name="parent">The node.</param>
    /// <param name="put">Where they stand.</param>
    /// <param name="crateForms">The crates' forms, by their names.</param>
    /// <param name="ground">What earth on them would be drawn with; none of these has any.</param>
    public OutpostThings(Node3D parent, IReadOnlyList<OutpostThing> put, IReadOnlyDictionary<string, ThingForm> crateForms, Material ground)
    {
        var made = crateForms.ToDictionary(f => f.Key, f => new ThingSurfaces(f.Value, chance));
        crates.AddRange(made.Values);
        foreach (var (thing, i) in put.Select((t, i) => (t, i)))
        {
            var node = new Node3D { Name = $"Crate{i}", Transform = Placed(thing.At) };
            made[thing.Form].AddTo(node, new Wear(Wear.Marks[1 + (i % 2)].Condition, 1) with { Seed = (31 + (101 * i)) & 0xffff }, ground);
            foreach (var body in node.GetChildren().OfType<GeometryInstance3D>())
            {
                body.VisibilityRangeEnd = body.Name == "body" || body.Name == "shell" || body.Name == "lid" ? GoneMetres : CrateShadowMetres;
            }

            parent.AddChild(node);
        }
    }

    public void Dispose()
    {
        crates.ForEach(c => c.Dispose());
        chance.Dispose();
    }

    /// <summary>A frame of the library's, whose rows are its ways, for the engine.</summary>
    internal static Transform3D Placed(System.Numerics.Matrix4x4 at) => new(
        new Basis(new Vector3(at.M11, at.M12, at.M13), new Vector3(at.M21, at.M22, at.M23), new Vector3(at.M31, at.M32, at.M33)), new Vector3(at.M41, at.M42, at.M43));
}

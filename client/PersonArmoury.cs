using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The weapons of the match's people: some of the library's examples, one for each by the player's number. Each is worked out once, beside the frames, however many carry it; the rules say nothing of which one anybody has.
/// </summary>
internal sealed class PersonArmoury : IDisposable
{
    // Those of steel and polymer that this world made; a wooden stock and a telescope could be of our own time.
    private static readonly string[] Examples = ["standard", "cell", "heavy", "smooth"];

    /// <summary>What all of them carry instead, for pictures; null in a match.</summary>
    public static string? All { get; set; }

    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly IReadOnlyList<Shader> shaders = WornSurfaces.Shaders();
    private readonly Dictionary<string, Task<(WornForm Form, HeldForm Held)>> made = [];
    private readonly Dictionary<string, WornSurfaces> surfaces = [];
    private readonly Dictionary<string, List<(string Name, Godot.Mesh Mesh, Material Material)>> parts = [];
    private bool isGone;

    /// <summary>The weapon of the player with this number.</summary>
    public static string Of(int number) => All ?? Examples[Math.Max(number - 1, 0) % Examples.Length];

    /// <summary>Puts it under a node, when it is done; what hands need to know of it, or null when nobody asks any more.</summary>
    public async Task<HeldForm?> Put(string example, Node3D parent, int number)
    {
        if (!made.TryGetValue(example, out var work))
        {
            made[example] = work = Task.Run(() => HandsCarbine.WorkOut(CarbineBench.Middle(), CarbineMix.Of(CarbineLibrary.Examples.Concat(CarbineLibrary.DraftExamples).First(e => e.Name == example))));
        }

        WornForm form;
        HeldForm held;
        try
        {
            (form, held) = await work;
        }
        catch
        {
            // Not kept: the next who carries it tries again.
            made.Remove(example);
            throw;
        }

        if (isGone || !GodotObject.IsInstanceValid(parent))
        {
            return null;
        }

        if (!surfaces.ContainsKey(example))
        {
            var worn = surfaces[example] = new WornSurfaces(form, chance);
            worn.AddTo(parent);
            parts[example] = [.. parent.GetChildren().OfType<MeshInstance3D>().Select(p => (p.Name.ToString(), p.Mesh, p.MaterialOverride))];
        }
        else
        {
            // The next who carries it has the same forms and surfaces, and only wear of its own.
            foreach (var (name, mesh, material) in parts[example])
            {
                parent.AddChild(new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = material });
            }
        }

        foreach (var part in parent.GetChildren().OfType<GeometryInstance3D>())
        {
            WornSurfaces.Show(part, new Wear(Wear.Marks[1].Condition, 1 + number));
        }

        return held;
    }

    public void Dispose()
    {
        isGone = true;
        foreach (var worn in surfaces.Values)
        {
            worn.Dispose();
        }

        chance.Dispose();
        GC.KeepAlive(shaders);
    }
}

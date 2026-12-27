using System.Collections.Concurrent;
using Gametest.Generators;
using Gametest.Logic.Things;
using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>A hand on something: where the wrist is in the thing's own coordinates, in metres, and how the fingers lie.</summary>
internal sealed record HandOn(Limb Wrist, float[][] Fingers, Quaternion Thumb);

/// <summary>How both hands of one body hold one of the tools.</summary>
internal sealed record ToolHold(HandOn Right, HandOn Left);

/// <summary>
/// The torch and the breaching tool as somebody holds them (<see cref="GearForm"/>): the form once for all, and for each body the hands closed on it. A tool's x is ahead, y up and z to the right of who holds it.
/// </summary>
internal sealed class PersonTools : IDisposable
{
    // The hands feel for what is within this of where they hold.
    private const float NearMetres = 0.13f;
    private const float Condition = 0.55f;

    /// <summary>Where the torch burns, and where the claws bite.</summary>
    public static readonly Vector3 Nozzle = new(0.246f, 0.022f, -0.051f);
    public static readonly Vector3 Claws = new(0.196f, 0.04f, 0);

    // The tube that goes on from the nozzle where the arm does not reach: a steel pipe, burnt at its end, in a collar.
    private const float TubeMetres = 0.0085f;
    private const float BurntMetres = 0.07f;
    private static readonly StringName Tube = "Tube";
    private static readonly NodePath TubeAt = "Tube";

    // Where each hand is, which way its fingers go and which way its palm faces. The torch is carried by its grip and borne up under the bottle; the breaching tool by its handle, and under its fore end.
    private static readonly Dictionary<InHand, (Num.Vector3 At, Num.Vector3 Fingers, Num.Vector3 Palm)[]> Holds = new()
    {
        [InHand.Torch] = [(new(-0.104f, 0.118f, -0.076f), new(0.4f, -0.9f, -0.15f), new(0, -0.2f, -1)), (new(0.06f, 0.004f, 0.03f), new(0.35f, 0, 1), new(0, 1, -0.15f))],
        [InHand.Tool] = [(new(-0.05f, 0.1376f, 0), new(0.4f, -0.9f, -0.15f), new(0, -0.2f, -1)), (new(0.03f, 0.013f, 0), new(0.35f, 0, 1), new(0, 1, -0.15f))],
    };

    private static readonly ConcurrentDictionary<InHand, IReadOnlyList<Num.Vector3>> felt = new();
    private static readonly Dictionary<(string, InHand), Task<ToolHold>> holds = [];

    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly IReadOnlyList<Shader> shaders = ThingSurfaces.Shaders();
    private readonly Material sand;
    private readonly Dictionary<InHand, ThingSurfaces> forms = [];
    private bool isGone;
    private float wet;
    private StandardMaterial3D? steel;
    private StandardMaterial3D? burnt;

    // One of each that nobody sees: the engine makes ready beside the frames what is there already, and then it is ready when it is taken up.
    private readonly Node3D store = new() { Name = "ToolStore", Visible = false };

    /// <summary>Begins to work the forms out, beside the frames.</summary>
    /// <param name="parent">A node that is there as long as this is.</param>
    /// <param name="sand">What the ground is drawn with; no tool has any on it.</param>
    public PersonTools(Node parent, Material sand)
    {
        this.sand = sand;
        parent.AddChild(store);
        _ = Make(InHand.Torch, GearThings.CuttingTorch);
        _ = Make(InHand.Tool, GearThings.TestTool);
    }

    /// <summary>The hold of a body's hands, worked out once for each body and tool. The skeleton is only read, now.</summary>
    public static Task<ToolHold> Hold(string who, InHand tool, HandShape right, HandShape left)
    {
        if (!holds.TryGetValue((who, tool), out var known))
        {
            holds[(who, tool)] = known = WorkOut(who, tool, right, left);
        }

        return known;
    }

    /// <summary>Where the torch burns, or the end of its tube.</summary>
    /// <param name="tubeMetres">How long the tube is.</param>
    public static Vector3 TipOf(float tubeMetres) => Nozzle + (tubeMetres * Vector3.Right);

    /// <summary>The tube before the torch's nozzle is so long now; at nothing there is none.</summary>
    /// <param name="torch">The node with the torch's form.</param>
    /// <param name="metres">How long.</param>
    public void ShowTube(Node3D torch, float metres)
    {
        var tube = torch.GetNodeOrNull<Node3D>(TubeAt);
        if (metres < 0.01f)
        {
            tube?.Visible = false;
            return;
        }

        tube ??= NewTube(torch);
        tube.Visible = true;
        var (pipe, end) = (tube.GetChild<Node3D>(0), tube.GetChild<Node3D>(1));
        var black = Math.Min(BurntMetres, metres / 2);
        (pipe.Position, pipe.Scale) = (new Vector3((metres - black) / 2, 0, 0), new Vector3(1, metres - black, 1));
        (end.Position, end.Scale) = (new Vector3(metres - (black / 2), 0, 0), new Vector3(1, black, 1));
    }

    /// <summary>An open hand with its palm on a point: for a wall, an edge or a thing on the ground.</summary>
    /// <param name="hand">The hand.</param>
    /// <param name="bent">How much the fingers are bent, from flat at 0 to round an edge at 1.</param>
    public static HandOn Open(HandShape hand, float bent)
    {
        float[] finger = [0.12f + (0.75f * bent), 0.16f + (0.75f * bent), 0.1f + (0.4f * bent)];
        return new HandOn(WeaponHold.Wrist(Num.Vector3.Zero, Num.Vector3.UnitY, Num.Vector3.UnitZ, hand.PalmMiddle), [[0, 0.2f + (0.3f * bent), 0.2f + (0.3f * bent)], finger, finger, finger, finger], Quaternion.Identity);
    }

    /// <summary>Puts the tool's form under a node, or nothing while it is worked out.</summary>
    public bool Show(Node3D node, InHand tool)
    {
        if (!forms.TryGetValue(tool, out var form))
        {
            return false;
        }

        form.AddTo(node, new Wear(Condition, 3), sand);
        return true;
    }

    /// <summary>How wet they are, 0 to 1.</summary>
    public void ShowWet(float wet)
    {
        this.wet = wet;
        foreach (var form in forms.Values)
        {
            form.ShowWet(wet);
        }
    }

    public void Dispose()
    {
        isGone = true;
        store.Free();
        foreach (var form in forms.Values)
        {
            form.Dispose();
        }

        steel?.Dispose();
        burnt?.Dispose();
        chance.Dispose();
        GC.KeepAlive(shaders);
    }

    private static HandOn Lay(HandShape hand, (Num.Vector3 At, Num.Vector3 Fingers, Num.Vector3 Palm) on, IReadOnlyList<Num.Vector3> form)
    {
        var near = form.Chunk(3).Where(t => t.Any(p => Num.Vector3.Distance(p, on.At) < NearMetres)).SelectMany(t => t).ToList();
        var wrist = hand.Settle(on.At, Num.Vector3.Normalize(on.Fingers), Num.Vector3.Normalize(on.Palm), near);
        var fingers = hand.Close(wrist, near);
        // The thumb over the forefinger, as round a bar.
        fingers[HandShape.Thumb] = [0, 0.45f, 0.55f];
        return new HandOn(wrist, fingers, new Quaternion(Vector3.Back, 0.35f) * new Quaternion(Vector3.Up, 0.45f));
    }

    /// <summary>Beside the frames. What fails is told once and is tried again the next time that a hand takes the tool.</summary>
    private static async Task<ToolHold> WorkOut(string who, InHand tool, HandShape right, HandShape left)
    {
        try
        {
            return await Task.Run(() =>
            {
                var form = felt.GetOrAdd(tool, Felt);
                return new ToolHold(Lay(right, Holds[tool][0], form), Lay(left, Holds[tool][1], form));
            });
        }
        catch (Exception e)
        {
            GD.PrintErr($"match: the {who}'s hands could not be closed on a tool: {e.GetType().Name}: {e.Message}");
            holds.Remove((who, tool));
            throw;
        }
    }

    private static IReadOnlyList<Num.Vector3> Felt(InHand tool) =>
        [.. GearForm.Build(tool == InHand.Torch ? GearThings.CuttingTorch : GearThings.TestTool).SelectMany(p => p.Mesh.Indices.Select(i => new Num.Vector3(p.Mesh.Positions[3 * i], p.Mesh.Positions[(3 * i) + 1], p.Mesh.Positions[(3 * i) + 2])))];

    private Node3D NewTube(Node3D torch)
    {
        steel ??= new StandardMaterial3D { AlbedoColor = new Color("#6f706e"), Metallic = 0.75f, Roughness = 0.5f };
        burnt ??= new StandardMaterial3D { AlbedoColor = new Color("#2b2b2e"), Metallic = 0.55f, Roughness = 0.65f };
        var tube = new Node3D { Name = Tube, Position = Nozzle };
        tube.AddChild(Round("Pipe", TubeMetres, 1, steel));
        tube.AddChild(Round("Burnt", TubeMetres * 0.94f, 1, burnt));
        tube.AddChild(Round("Collar", TubeMetres * 1.7f, 0.05f, burnt));
        torch.AddChild(tube);
        return tube;

        // A cylinder of Godot's stands up; the tube lies along x.
        static MeshInstance3D Round(string name, float metres, float length, Material material) => new()
        {
            Name = name, Mesh = new CylinderMesh { TopRadius = metres, BottomRadius = metres, Height = length, RadialSegments = 10, Rings = 1 }, MaterialOverride = material, RotationDegrees = new Vector3(0, 0, -90),
        };
    }

    private async Task Make(InHand tool, CrateRecipe recipe)
    {
        try
        {
            var form = await Task.Run(() => new ThingForm(GearForm.Build(recipe), GearForm.WearPlaces(recipe), []));
            if (!isGone)
            {
                forms[tool] = new ThingSurfaces(form, chance);
                forms[tool].ShowWet(wet);
                var one = new Node3D { Name = $"{tool}" };
                store.AddChild(one);
                Show(one, tool);
                if (tool == InHand.Torch)
                {
                    ShowTube(one, 1);
                }
            }
        }
        catch (Exception e)
        {
            // The hands are then empty.
            GD.PrintErr($"match: a tool could not be given its form: {e.GetType().Name}: {e.Message}");
        }
    }
}

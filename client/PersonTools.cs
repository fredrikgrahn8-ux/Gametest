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

    // Where each hand is, which way its fingers go and which way its palm faces. The torch is carried by its grip and borne up under the bottle; the breaching tool by its handle, and under its fore end.
    private static readonly Dictionary<InHand, (Num.Vector3 At, Num.Vector3 Fingers, Num.Vector3 Palm)[]> Holds = new()
    {
        [InHand.Torch] = [(new(-0.104f, 0.118f, -0.076f), new(0.4f, -0.9f, -0.15f), new(0, -0.2f, -1)), (new(0.06f, 0.004f, 0.03f), new(0.35f, 0, 1), new(0, 1, -0.15f))],
        [InHand.Tool] = [(new(-0.05f, 0.1376f, 0), new(0.4f, -0.9f, -0.15f), new(0, -0.2f, -1)), (new(0.03f, 0.013f, 0), new(0.35f, 0, 1), new(0, 1, -0.15f))],
    };

    private static readonly Dictionary<InHand, IReadOnlyList<Num.Vector3>> felt = [];
    private static readonly Dictionary<(string, InHand), Task<ToolHold>> holds = [];

    private readonly ImageTexture3D chance = WornSurfaces.NewChance();
    private readonly IReadOnlyList<Shader> shaders = ThingSurfaces.Shaders();
    private readonly Material sand;
    private readonly Dictionary<InHand, ThingSurfaces> forms = [];
    private bool isGone;

    /// <summary>Begins to work the forms out, beside the frames.</summary>
    /// <param name="sand">What the ground is drawn with; no tool has any on it.</param>
    public PersonTools(Material sand)
    {
        this.sand = sand;
        _ = Make(InHand.Torch, GearThings.CuttingTorch);
        _ = Make(InHand.Tool, GearThings.TestTool);
    }

    /// <summary>The hold of a body's hands, worked out once for each body and tool. The skeleton is only read, now.</summary>
    public static Task<ToolHold> Hold(string who, InHand tool, HandShape right, HandShape left)
    {
        if (!holds.TryGetValue((who, tool), out var known))
        {
            var form = Felt(tool);
            holds[(who, tool)] = known = Task.Run(() => new ToolHold(Lay(right, Holds[tool][0], form), Lay(left, Holds[tool][1], form)));
        }

        return known;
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
        foreach (var form in forms.Values)
        {
            form.ShowWet(wet);
        }
    }

    public void Dispose()
    {
        isGone = true;
        foreach (var form in forms.Values)
        {
            form.Dispose();
        }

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

    private static IReadOnlyList<Num.Vector3> Felt(InHand tool)
    {
        if (!felt.TryGetValue(tool, out var known))
        {
            var parts = GearForm.Build(tool == InHand.Torch ? GearThings.CuttingTorch : GearThings.TestTool);
            felt[tool] = known = [.. parts.SelectMany(p => p.Mesh.Indices.Select(i => new Num.Vector3(p.Mesh.Positions[3 * i], p.Mesh.Positions[(3 * i) + 1], p.Mesh.Positions[(3 * i) + 2])))];
        }

        return known;
    }

    private async Task Make(InHand tool, CrateRecipe recipe)
    {
        try
        {
            var form = await Task.Run(() => new ThingForm(GearForm.Build(recipe), GearForm.WearPlaces(recipe), []));
            if (!isGone)
            {
                forms[tool] = new ThingSurfaces(form, chance);
            }
        }
        catch (Exception e)
        {
            // The hands are then empty.
            GD.PrintErr($"match: a tool could not be given its form: {e.GetType().Name}: {e.Message}");
        }
    }
}

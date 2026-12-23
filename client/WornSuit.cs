using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What one of the two people has on: a part of a suit in each slot, or nothing. It hangs on the body's own skeleton, so that it follows every movement and hold; what is
/// covered is not drawn, and the body stands as much higher as the boots have soles.
/// </summary>
/// <remarks>
/// To dress somebody of the match, in <c>PersonDress.PutOn</c>: <c>return WornSuit.PutOn(body, Suit.Coat);</c>. Elsewhere: <c>var worn = WornSuit.PutOn(body, Suit.Coat)</c>, once the body is in the tree, and then <c>worn.State = ...</c> as the weather goes.
/// </remarks>
internal sealed class WornSuit : IPersonDress
{
    private const float BareBack = 0.105f;
    private const string WeavesPath = "res://suits/weaves.webp";
    private static readonly Dictionary<(Suit, Figure), PackedScene> forms = [];

    // With something in all of these, nothing is seen of the undersuit.
    private static readonly GearSlot[] Covers = [GearSlot.ChestPlate, GearSlot.ArmGuards, GearSlot.LegGuards, GearSlot.Boots];

    private readonly PlaceholderBody body;
    private readonly Skeleton3D skeleton;
    private readonly Dictionary<GearSlot, List<MeshInstance3D>> parts = [];
    private readonly Dictionary<Suit, ShaderMaterial> materials = [];
    private readonly List<(MeshInstance3D Mesh, string Kind, Mesh Whole)> own;
    private readonly Node3D root;
    private BoneAttachment3D? lamp;
    private SuitState state = SuitState.Usual;

    private WornSuit(PlaceholderBody body)
    {
        this.body = body;
        skeleton = body.Skeleton ?? throw new InvalidOperationException("a figure cannot be dressed before it is in the tree");
        root = skeleton.GetParent<Node3D>();
        while (root.GetParent() != body)
        {
            root = root.GetParent<Node3D>();
        }

        own = [.. skeleton.GetChildren().OfType<MeshInstance3D>().Select(m => (m, m.Name.ToString().TrimEnd('1'), m.Mesh))];
        skeleton.AddChild(new SuitCloth { Name = nameof(SuitCloth) });
    }

    /// <summary>What is worn in each slot.</summary>
    public Dictionary<GearSlot, Suit> Slots { get; } = [];

    /// <summary>How it has fared, and the weather.</summary>
    public SuitState State
    {
        get => state;
        set
        {
            if (state == value)
            {
                return;
            }

            state = value;
            Cloth.Wind = value.Wind;
            Light();
            foreach (var material in materials.Values)
            {
                Show(material);
            }
        }
    }

    /// <summary>How far out from the chest's joint what is on the back reaches, in metres.</summary>
    public float BackMetres => Slots.Where(s => s.Key is GearSlot.Backpack or GearSlot.Cloak or GearSlot.ChestPlate).Select(s => (float)s.Value.MeasuresFor(body.Who).Back).DefaultIfEmpty(BareBack).Max();

    /// <summary>The triangles that are drawn near by.</summary>
    public int Triangles => skeleton.GetChildren().OfType<MeshInstance3D>().Where(m => m.Visible && m.VisibilityRangeBegin <= 0).Sum(m => m.Mesh.GetFaces().Length / 3);

    /// <summary>For somebody who has nothing on yet but the undersuit.</summary>
    /// <exception cref="InvalidOperationException">The body is not in the tree yet, or is not one of the two people that suits are cut for.</exception>
    public static WornSuit On(PlaceholderBody body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return body.Who.IsPerson ? new WornSuit(body) : throw new InvalidOperationException($"the suits are cut for the two people, and not for {body.Who.Word}");
    }

    /// <summary>A whole suit on somebody; see <see cref="On"/>.</summary>
    public static WornSuit PutOn(PlaceholderBody body, Suit suit)
    {
        var worn = On(body);
        worn.Wear(Suit.Slots.ToDictionary(slot => slot, _ => suit));
        return worn;
    }

    /// <summary>Changes what is worn: a suit for each slot that has something in it.</summary>
    public void Wear(IReadOnlyDictionary<GearSlot, Suit> asked)
    {
        ArgumentNullException.ThrowIfNull(asked);
        foreach (var (slot, meshes) in parts.ToList())
        {
            if (!asked.TryGetValue(slot, out var same) || same != Slots[slot])
            {
                meshes.ForEach(m => m.Free());
                parts.Remove(slot);
                Slots.Remove(slot);
            }
        }

        foreach (var suit in asked.Where(a => !Slots.ContainsKey(a.Key)).Select(a => a.Value).Distinct().ToList())
        {
            Add(suit, [.. asked.Where(a => a.Value == suit && !Slots.ContainsKey(a.Key)).Select(a => a.Key)]);
        }

        Cloth.Shape(skeleton, parts.SelectMany(p => p.Value.Select(mesh => (mesh, Slots[p.Key].MeasuresFor(body.Who).Bends))));
        lamp?.Free();
        lamp = Slots.TryGetValue(GearSlot.Harness, out var harness) ? Lamp(harness.MeasuresFor(body.Who).Lamp) : null;
        Light();
        Cover();
    }

    private SuitCloth Cloth => skeleton.GetNode<SuitCloth>(nameof(SuitCloth));

    private void Add(Suit suit, List<GearSlot> slots)
    {
        if (!forms.TryGetValue((suit, body.Who), out var scene))
        {
            forms[(suit, body.Who)] = scene = GD.Load<PackedScene>(suit.File(body.Who, ".glb"));
        }

        var made = scene.Instantiate();
        var from = made.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First();
        for (var i = 0; i < from.GetBoneCount(); i++)
        {
            // The suit's own bones; the person's are here already.
            var name = from.GetBoneName(i);
            if (skeleton.FindBone(name) < 0)
            {
                var bone = skeleton.AddBone(name);
                skeleton.SetBoneParent(bone, skeleton.FindBone(from.GetBoneName(from.GetBoneParent(i))));
                skeleton.SetBoneRest(bone, from.GetBoneRest(i));
                skeleton.ResetBonePose(bone);
            }
        }

        var material = Of(suit);
        foreach (var part in from.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            var name = part.Name.ToString();
            var level = name[^1] is '1' or '2' ? name[^1] - '0' : 0;
            if (!Enum.TryParse<GearSlot>(level > 0 ? name[..^1] : name, out var slot) || !slots.Contains(slot))
            {
                continue;
            }

            from.RemoveChild(part);
            part.Owner = null;
            skeleton.AddChild(part);
            part.Skeleton = part.GetPathTo(skeleton);
            part.MaterialOverride = material;
            (part.VisibilityRangeBegin, part.VisibilityRangeEnd) = level switch { 0 => (0, PersonLook.NearMetres), 1 => (PersonLook.NearMetres, PersonLook.MiddleMetres), _ => (PersonLook.MiddleMetres, 0) };
            (parts.TryGetValue(slot, out var list) ? list : parts[slot] = []).Add(part);
            Slots[slot] = suit;
        }

        made.Free();
        Cloth.TakeUp(skeleton, "");
    }

    /// <summary>The weather it is in; its wear and its mud stay as they are.</summary>
    public void Feel(float wet, Vector3 wind) => State = state with { Wet = wet, Wind = wind };

    /// <summary>What lies wholly under something else is not drawn, the hair is cut away inside a hat, and the boots' soles lift the body.</summary>
    private void Cover()
    {
        var hands = Slots.ContainsKey(GearSlot.Gloves);
        var suit = Covers.All(Slots.ContainsKey);
        foreach (var (mesh, kind, whole) in own)
        {
            mesh.Visible = kind switch { "Hands" => !hands, "Undersuit" => !suit, _ => true };
            if (kind == "Hair")
            {
                mesh.Mesh = Slots.TryGetValue(GearSlot.Helmet, out var hat) ? HairUnderHat.Of(whole, hat.MeasuresFor(body.Who)) : whole;
            }
        }

        root.Position = new Vector3(0, Slots.TryGetValue(GearSlot.Boots, out var boots) ? (float)boots.MeasuresFor(body.Who).Sole : 0, 0);
    }

    /// <summary>The light of the lamp on the carrying strap: out of its pane, down and ahead, and no other way.</summary>
    private BoneAttachment3D? Lamp(IReadOnlyList<double> told)
    {
        if (told.Count == 0)
        {
            return null;
        }

        Vector3 Told(int i) => new((float)told[i], (float)told[i + 1], (float)told[i + 2]);
        var held = new BoneAttachment3D { Name = nameof(Lamp), BoneName = "UpperChest" };
        skeleton.AddChild(held);
        var light = new SpotLight3D
        {
            LightColor = new Color(1f, 0.90f, 0.74f), LightEnergy = 3.2f, SpotRange = 14, SpotAngle = 34, SpotAngleAttenuation = 0.8f, SpotAttenuation = 1.1f, ShadowEnabled = true,
            DistanceFadeEnabled = true, DistanceFadeBegin = 60, DistanceFadeLength = 20, DistanceFadeShadow = 25,
        };
        held.AddChild(light);
        light.Transform = skeleton.GetBoneGlobalRest(skeleton.FindBone("UpperChest")).AffineInverse() * new Transform3D(Basis.LookingAt(Told(3)), Told(0) + (0.01f * Told(3)));
        return held;
    }

    private void Light() => lamp?.Visible = state.IsLampLit;

    private ShaderMaterial Of(Suit suit)
    {
        if (materials.TryGetValue(suit, out var known))
        {
            return known;
        }

        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/suit.gdshader") };
        material.SetShaderParameter("form_map", GD.Load<Texture2D>(suit.File(body.Who, "_form.webp")));
        material.SetShaderParameter("made_map", GD.Load<Texture2D>(suit.File(body.Who, "_made.webp")));
        material.SetShaderParameter("weaves", GD.Load<TextureLayered>(WeavesPath));
        SuitColours.Of(suit, body.Who).PutOn(material);
        Show(material);
        return materials[suit] = material;
    }

    private void Show(ShaderMaterial material)
    {
        material.SetShaderParameter("wear", state.Wear);
        material.SetShaderParameter("wet", state.Wet);
        material.SetShaderParameter("mud", state.Mud);
        material.SetShaderParameter("wind", state.Wind);
        material.SetShaderParameter("lamp", state.IsLampLit ? 1f : 0f);
    }
}

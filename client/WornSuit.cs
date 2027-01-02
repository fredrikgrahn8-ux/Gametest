using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// What one of the two people has on: a part of a suit in each slot, or nothing. It hangs on the body's own skeleton, so that it follows every movement and hold; what is
/// covered is not drawn, and the body stands as much higher as the boots have soles.
/// </summary>
/// <remarks>
/// Somebody of the match is dressed in <c>PersonDress.PutOn</c>. Elsewhere: <c>var worn = WornSuit.PutOn(body, Suit.Coat)</c>, once the body is in the tree, and then <c>worn.State = ...</c> as the weather goes.
/// </remarks>
internal sealed class WornSuit : IPersonDress
{
    private const float BareBack = 0.105f;
    private const string Far = "Far";

    // Kept: while the weather changes they are told in every picture.
    private static readonly StringName WearName = "wear";
    private static readonly StringName WetName = "wet";
    private static readonly StringName MudName = "mud";
    private static readonly StringName WindName = "wind";
    private static readonly StringName LampName = "lamp";
    private static readonly StringName ChargeName = "charge";
    private static readonly NodePath ClothAt = nameof(SuitCloth);

    private readonly PlaceholderBody body;
    private readonly Skeleton3D skeleton;
    private readonly List<MeshInstance3D> parts = [];
    private readonly Dictionary<Suit, ShaderMaterial> materials = [];
    private readonly List<(MeshInstance3D Part, Mesh Mesh, Skin Skin)> own;
    private readonly List<MeshInstance3D> bare;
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

        own = [.. skeleton.GetChildren().OfType<MeshInstance3D>().Select(m => (m, m.Mesh, m.Skin))];
        bare = [.. own.Select(o => o.Part).Where(p => Kind(p) is "Head" or "Hands" or "Hair")];
        skeleton.AddChild(new SuitCloth { Name = nameof(SuitCloth), Body = body, Wind = state.Wind });
    }

    /// <summary>What is worn in each slot.</summary>
    public Dictionary<GearSlot, Suit> Slots { get; } = [];

    /// <summary>The forms that hang on the body, at all three distances.</summary>
    public IReadOnlyList<MeshInstance3D> Parts => parts;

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

            // The face and the hair are the person's own surfaces, which others share: how wet they are is told for each form.
            foreach (var part in bare)
            {
                part.SetInstanceShaderParameter(WetName, value.Wet);
            }
        }
    }

    /// <summary>How far out from the chest's joint what is on the back reaches, in metres.</summary>
    public float BackMetres => Slots.Where(s => s.Key is GearSlot.Backpack or GearSlot.Cloak or GearSlot.ChestPlate).Select(s => (float)s.Value.MeasuresFor(body.Who.Size).Back).DefaultIfEmpty(BareBack).Max();

    /// <summary>How far before the lips the front of what covers nose and mouth is, in metres; 0 where the mouth is bare.</summary>
    public float MouthMetres { get; private set; }

    /// <summary>How much farther out than on the hunter's coat a weapon's butt is held.</summary>
    public StockRoom Stock => Slots.TryGetValue(GearSlot.ChestPlate, out var chest) ? chest.MeasuresFor(body.Who.Size).Stock : default;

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
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(suit);
        // What cannot be read says so before the body is touched.
        var files = SuitFiles.Of(suit, body.Who.Size);
        var worn = On(body);
        try
        {
            worn.Wear(files.Slots.ToDictionary(slot => slot, _ => suit));
        }
        catch
        {
            worn.TakeOff();
            throw;
        }

        return worn;
    }

    /// <summary>Changes what is worn: a suit for each slot that has something in it. A slot that the suit has no part in stays empty.</summary>
    /// <exception cref="FileNotFoundException">A suit cannot be read; what was worn is worn still.</exception>
    public void Wear(IReadOnlyDictionary<GearSlot, Suit> asked)
    {
        ArgumentNullException.ThrowIfNull(asked);
        var files = asked.Values.Distinct().ToDictionary(suit => suit, suit => SuitFiles.Of(suit, body.Who.Size));
        var wanted = asked.Where(a => files[a.Value].Slots.Contains(a.Key)).ToDictionary();
        if (wanted.Count == Slots.Count && wanted.All(w => Slots.GetValueOrDefault(w.Key) == w.Value))
        {
            return;
        }

        var forms = files.Values.Select(f => (File: f, Forms: f.For(wanted.Where(w => w.Value == f.Suit).Select(w => w.Key).ToHashSet()))).ToList();
        parts.ForEach(part => part.Free());
        parts.Clear();
        Slots.Clear();
        foreach (var (slot, suit) in wanted)
        {
            Slots[slot] = suit;
        }

        foreach (var (file, some) in forms)
        {
            file.AddBones(skeleton);
            var material = Of(file);
            foreach (var form in some)
            {
                Hang(form, material, file.Measures);
            }
        }

        var coat = Slots.GetValueOrDefault(GearSlot.ChestPlate)?.Word;
        body.Throat = (skeleton.FindBone($"{coat}_{SuitCloth.Collar}"), skeleton.FindBone($"{coat}_{SuitCloth.Gaiter}"));
        Cloth.TakeUp(skeleton, coat, Slots.GetValueOrDefault(GearSlot.Backpack)?.Word);
        lamp?.Free();
        lamp = Slots.TryGetValue(GearSlot.Harness, out var harness) ? Lamp(harness.MeasuresFor(body.Who.Size).Lamp) : null;
        Light();
        Cover();
    }

    /// <summary>Everything off, as if there had been nothing.</summary>
    public void TakeOff()
    {
        parts.ForEach(part => part.Free());
        parts.Clear();
        Slots.Clear();
        body.Throat = (-1, -1);
        lamp?.Free();
        lamp = null;
        Cover();
        Cloth.Free();
    }

    private static string Kind(MeshInstance3D part) => part.Name.ToString().TrimEnd('1');

    private SuitCloth Cloth => skeleton.GetNode<SuitCloth>(ClothAt);

    private void Hang(SuitForm form, ShaderMaterial material, SuitMeasures measures)
    {
        var part = new MeshInstance3D { Mesh = form.Mesh, Skin = form.Skin, MaterialOverride = material };
        PersonLook.ShowAt(part, form.Level);
        skeleton.AddChild(part);
        part.Skeleton = part.GetPathTo(skeleton);
        parts.Add(part);
        Cloth.Shape(skeleton, part, measures.Bends);
    }

    /// <summary>The weather it is in; its wear and its mud stay as they are.</summary>
    public void Feel(float wet, Vector3 wind) => State = state with { Wet = wet, Wind = wind };

    /// <summary>What the rules have said of its wearer's lamp and cells.</summary>
    public void Tell(bool isLampLit, double charge) => State = state with { IsLampLit = isLampLit, Charge = (float)charge };

    /// <summary>What lies wholly under something else is not drawn, the hair is cut away inside a hat, and the boots' soles lift the body.</summary>
    private void Cover()
    {
        var hands = Slots.ContainsKey(GearSlot.Gloves);
        var suit = GearZones.HidesUndersuit(Slots.Keys.ToHashSet());
        var hat = Slots.TryGetValue(GearSlot.Helmet, out var worn) ? SuitFiles.Of(worn, body.Who.Size) : null;
        var head = hat is not { Measures.Sealed: true };
        foreach (var (part, mesh, skin) in own)
        {
            var kind = Kind(part);
            part.Visible = kind switch { "Hands" => !hands, "Undersuit" => !suit, Far => head || !suit || !hands, "Hair" => head && hat?.Body.ContainsKey(part.Name.ToString()) != false, _ => head };
            var left = hat is not null && (kind == "Hair" || (kind == Far && suit && hands)) ? hat.Body.GetValueOrDefault(part.Name.ToString()) : null;
            (part.Mesh, part.Skin) = left is null ? (kind == "Undersuit" && !suit ? SeenOf(mesh, skin) : mesh, skin) : (left.Mesh, left.Skin);
        }

        // What covers the mouth is sewn into the coat's collar.
        MouthMetres = Slots.TryGetValue(GearSlot.ChestPlate, out var coat) ? (float)coat.MeasuresFor(body.Who.Size).MouthOver : 0;
        root.Position = new Vector3(0, Slots.TryGetValue(GearSlot.Boots, out var boots) ? (float)boots.MeasuresFor(body.Who.Size).Sole : 0, 0);
    }

    /// <summary>The undersuit as it is seen: whole, or down to the trousers' edge.</summary>
    private Mesh SeenOf(Mesh mesh, Skin skin) => UndersuitCut.IsFor(Slots.Keys.ToHashSet())
        ? UndersuitCut.Of(mesh, skin, skeleton, SuitFiles.Of(Slots[GearSlot.LegGuards], body.Who.Size).For(new HashSet<GearSlot> { GearSlot.LegGuards }).Max(f => f.Mesh.GetAabb().End.Y))
        : mesh;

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

    private ShaderMaterial Of(SuitFiles files)
    {
        if (materials.TryGetValue(files.Suit, out var known))
        {
            return known;
        }

        var material = new ShaderMaterial { Shader = WornSurfaces.ShaderAt("res://materials/suit.gdshader") };
        material.SetShaderParameter("form_map", files.Form);
        material.SetShaderParameter("made_map", files.Made);
        material.SetShaderParameter("weaves", files.Weaves);
        SuitColours.PutOn(material, files.Measures.Dyes);
        Show(material);
        return materials[files.Suit] = material;
    }

    private void Show(ShaderMaterial material)
    {
        material.SetShaderParameter(WearName, state.Wear);
        material.SetShaderParameter(WetName, state.Wet);
        material.SetShaderParameter(MudName, state.Mud);
        material.SetShaderParameter(WindName, state.Wind);
        material.SetShaderParameter(LampName, state.IsLampLit ? 1f : 0f);
        material.SetShaderParameter(ChargeName, state.Charge);
    }
}

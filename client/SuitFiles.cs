using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>A form of a suit, the bones that it hangs on, and its level of detail.</summary>
internal sealed record SuitForm(Mesh Mesh, Skin Skin, int Level);

/// <summary>
/// The files of a suit that is cut for one person, all of them read before anybody is dressed in it: a file that is not there or cannot be read says so here, while nothing has been changed yet. They are kept, and shared by all who
/// wear it.
/// </summary>
internal sealed class SuitFiles
{
    /// <summary>How the names of its files end that are read beside the frames.</summary>
    public static readonly string[] Ends = [".glb", "_form.webp", "_made.webp"];

    private const string WeavesPath = "res://suits/weaves.webp";
    private static readonly Dictionary<(Suit, Figure), SuitFiles> read = [];

    private readonly List<(GearSlot Slot, SuitForm Form)> parts = [];
    private readonly List<SuitForm> whole = [];
    private readonly Dictionary<string, SuitForm> body = [];
    private readonly List<(string Name, string Parent, Transform3D AtRest)> bones = [];

    private SuitFiles(Suit suit, Figure who)
    {
        Suit = suit;
        Measures = suit.MeasuresFor(who);
        Form = Load<Texture2D>(suit.File(who, "_form.webp"));
        Made = Load<Texture2D>(suit.File(who, "_made.webp"));
        Weaves = Load<TextureLayered>(WeavesPath);
        var made = Load<PackedScene>(suit.File(who, ".glb")).Instantiate();
        try
        {
            TakeForms(made.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().First());
        }
        finally
        {
            made.Free();
        }
    }

    public Suit Suit { get; }

    public SuitMeasures Measures { get; }

    /// <summary>The picture of its folds, that of how it is made and worn, and the weaves that all suits have in common.</summary>
    public Texture2D Form { get; }

    public Texture2D Made { get; }

    public TextureLayered Weaves { get; }

    /// <summary>The slots that it has something in.</summary>
    public IReadOnlySet<GearSlot> Slots { get; private set; } = new HashSet<GearSlot>();

    /// <summary>What is seen of the person's own parts with this on, by the parts' names: the hair under its hat, if any is seen, and from afar only what the whole suit leaves open.</summary>
    public IReadOnlyDictionary<string, SuitForm> Body => body;

    /// <summary>Begins to read a suit's files for both people beside the frames, so that nothing stands still when the first of them comes.</summary>
    public static void Ask(Suit suit)
    {
        foreach (var path in Paths(suit))
        {
            // What cannot be read is told of by whoever wants to put it on.
            _ = ResourceLoader.LoadThreadedRequest(path);
        }
    }

    /// <summary>Whether what was asked for has come, or will not.</summary>
    public static bool HasCome(Suit suit) => Paths(suit).All(path => ResourceLoader.LoadThreadedGetStatus(path) != ResourceLoader.ThreadLoadStatus.InProgress);

    /// <summary>A suit's files for one person, read once.</summary>
    /// <exception cref="FileNotFoundException">One of them is not there, or is no such file.</exception>
    /// <exception cref="FormatException">Its measures are none.</exception>
    public static SuitFiles Of(Suit suit, Figure who) => read.TryGetValue((suit, who), out var known) ? known : read[(suit, who)] = new SuitFiles(suit, who);

    /// <summary>The bones that the suit has of its own, by the names that they get on a body: no two suits' are the same.</summary>
    public void AddBones(Skeleton3D skeleton)
    {
        foreach (var (name, parent, rest) in bones)
        {
            if (skeleton.FindBone(name) < 0)
            {
                var bone = skeleton.AddBone(name);
                skeleton.SetBoneParent(bone, skeleton.FindBone(parent));
                skeleton.SetBoneRest(bone, rest);
                skeleton.ResetBonePose(bone);
            }
        }
    }

    /// <summary>What is drawn of some of its slots. All of them are drawn as one form, and only what takes a shape at bent joints for itself; some of them are drawn one by one.</summary>
    public IEnumerable<SuitForm> For(IReadOnlySet<GearSlot> slots) =>
        slots.SetEquals(Slots) ? [.. parts.Select(p => p.Form).Where(HasShapes), .. whole] : parts.Where(p => slots.Contains(p.Slot)).Select(p => p.Form);

    private static bool HasShapes(SuitForm form) => form.Mesh is ArrayMesh mesh && mesh.GetBlendShapeCount() > 0;

    private static string[] Paths(Suit suit) => [WeavesPath, .. Figure.All.Where(f => f.IsPerson).SelectMany(f => Ends.Select(end => suit.File(f, end)))];

    private static T Load<T>(string path)
        where T : Resource => (Read(path) as T) ?? throw new FileNotFoundException($"{path} is not there or is no {typeof(T).Name}");

    // What has been asked for is held for whoever asked until it is fetched.
    private static Resource? Read(string path) => ResourceLoader.LoadThreadedGetStatus(path) is ResourceLoader.ThreadLoadStatus.Loaded or ResourceLoader.ThreadLoadStatus.InProgress ? ResourceLoader.LoadThreadedGet(path)
        : ResourceLoader.Exists(path) ? ResourceLoader.Load(path) : null;

    private void TakeForms(Skeleton3D from)
    {
        var prefix = $"{Suit.Word}_";
        var own = Enumerable.Range(0, from.GetBoneCount()).Where(i => SuitCloth.IsLoose(from.GetBoneName(i))).ToHashSet();
        string Named(int bone) => own.Contains(bone) ? prefix + from.GetBoneName(bone) : from.GetBoneName(bone);
        bones.AddRange(own.Order().Select(i => (Named(i), Named(from.GetBoneParent(i)), from.GetBoneRest(i))));
        var skins = new Dictionary<Skin, Skin>();
        foreach (var part in from.GetChildren().OfType<MeshInstance3D>())
        {
            var name = part.Name.ToString();
            var level = name[^1] is '1' or '2' ? name[^1] - '0' : 0;
            var kind = level > 0 ? name[..^1] : name;
            var skin = part.Skin ?? throw new FormatException($"{Suit.Word}'s part '{name}' hangs on no bones");
            if (!skins.TryGetValue(skin, out var named))
            {
                skins[skin] = named = Renamed(skin, from, Named);
            }

            var form = new SuitForm(part.Mesh, named, level);
            if (Enum.TryParse<GearSlot>(kind, out var slot))
            {
                parts.Add((slot, form));
            }
            else if (kind == "Whole")
            {
                whole.Add(form);
            }
            else
            {
                body[name] = form;
            }
        }

        Slots = parts.Select(p => p.Slot).ToHashSet();
        if (whole.Count != 3 || (!Measures.Sealed && !(body.ContainsKey("Far") && body.ContainsKey("Hair") == body.ContainsKey("Hair1"))))
        {
            throw new FormatException($"the suit '{Suit.Word}' was not finished by tools/suits/finish.py");
        }
    }

    private static Skin Renamed(Skin skin, Skeleton3D from, Func<int, string> named)
    {
        var other = (Skin)skin.Duplicate();
        for (var i = 0; i < other.GetBindCount(); i++)
        {
            var name = other.GetBindName(i);
            var bone = name.IsEmpty ? other.GetBindBone(i) : from.FindBone(name);
            other.SetBindName(i, named(bone));
        }

        return other;
    }
}

using Gametest.Rules.Bodies;

namespace Gametest.Client;

/// <summary>A suit that hangs in the wardrobe, cut for each of the two people. Its parts are told by slot, so that one can wear some of one suit and some of another.</summary>
/// <param name="Word">Its name on the command line, and its files'.</param>
/// <param name="Shown">Its name on the bench.</param>
internal sealed record Suit(string Word, string Shown)
{
    private const string Folder = "res://suits/";

    private readonly Dictionary<Figure, SuitMeasures> measures = [];

    /// <summary>The long coat and half cape with a hat, for one who is mostly outdoors.</summary>
    public static Suit Coat { get; } = new("coat", "long coat");

    /// <summary>The waxed coat with leather over the shoulders, a field cap with goggles, and a knitted gaiter in a high collar.</summary>
    public static Suit Hunter { get; } = new("hunter", "hunter's coat");

    /// <summary>The light combat suit: cloth with a dark carrier, taped seams and one plate, and a closed face.</summary>
    public static Suit Light { get; } = new("light", "light suit");

    /// <summary>The medium combat suit: the same cloth with a plate on every limb.</summary>
    public static Suit Medium { get; } = new("medium", "medium suit");

    /// <summary>The heavy combat suit: plates all round in a frame that carries them, and a face of plate.</summary>
    public static Suit Heavy { get; } = new("heavy", "heavy suit");

    /// <summary>The front that is worn at the outpost's counter: not for anybody who goes out, and so not in the wardrobe.</summary>
    public static Suit Counter { get; } = new("counter", "counter front");

    /// <summary>All that hang in the wardrobe.</summary>
    public static IReadOnlyList<Suit> All { get; } = [Coat, Hunter, Light, Medium, Heavy];

    /// <summary>The slots that a suit can have a part in, in the order that they are put on: all but what is under it and what is in the hands or carried for itself.</summary>
    public static IReadOnlyList<GearSlot> Slots { get; } =
        [GearSlot.LegGuards, GearSlot.Boots, GearSlot.ChestPlate, GearSlot.ArmGuards, GearSlot.ShoulderGuards, GearSlot.Gloves, GearSlot.Belt, GearSlot.Harness, GearSlot.Backpack, GearSlot.Cloak, GearSlot.Helmet];

    /// <summary>The one with this name.</summary>
    /// <exception cref="FormatException">There is none.</exception>
    public static Suit Of(string word) => All.FirstOrDefault(s => s.Word == word) ?? throw new FormatException($"there is no suit '{word}'; there are {string.Join(", ", All.Select(s => s.Word))}");

    /// <summary>What the client must know of it on one person, read once.</summary>
    public SuitMeasures MeasuresFor(Figure who)
    {
        if (!measures.TryGetValue(who, out var known))
        {
            measures[who] = known = SuitMeasures.Read(Godot.FileAccess.GetFileAsString(File(who, ".json")));
        }

        return known;
    }

    /// <summary>One of its files for one person: the form, or a picture.</summary>
    public string File(Figure who, string end) => $"{Folder}{who.Word}_{Word}{end}";
}

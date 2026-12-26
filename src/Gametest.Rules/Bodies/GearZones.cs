namespace Gametest.Rules.Bodies;

/// <summary>The seventeen places for gear (<c>docs/game-concept.md</c> 7.3): eight of armour, four layers and carriers, two modules and three in the hands.</summary>
public enum GearSlot
{
    Helmet,
    ShoulderGuards,
    ChestPlate,
    ArmGuards,
    Gloves,
    LegGuards,
    Boots,
    Belt,
    Undersuit,
    Cloak,
    Harness,
    Backpack,
    ModuleOne,
    ModuleTwo,
    MainWeapon,
    Sidearm,
    Tool,
}

/// <summary>The parts of a body that gear lies on.</summary>
[Flags]
public enum BodyZone
{
    None = 0,
    Crown = 1 << 0,
    Face = 1 << 1,
    Neck = 1 << 2,
    Shoulders = 1 << 3,
    Chest = 1 << 4,
    Back = 1 << 5,
    Waist = 1 << 6,
    Hips = 1 << 7,
    UpperArms = 1 << 8,
    Forearms = 1 << 9,
    Hands = 1 << 10,
    Thighs = 1 << 11,
    Knees = 1 << 12,
    Shins = 1 << 13,
    Feet = 1 << 14,
}

/// <summary>On which side of the body something is worn.</summary>
[Flags]
public enum GearSide
{
    Left = 1,
    Right = 2,
    Both = Left | Right,
}

/// <summary>The room that a slot has on some zones of the body, whatever is worn there.</summary>
/// <param name="Slot">Whose room it is.</param>
/// <param name="Zones">Where.</param>
/// <param name="FromMm">How far out from the skin it begins, in millimetres.</param>
/// <param name="ToMm">How far out it ends, at the most.</param>
/// <param name="Closed">Whether what is worn there goes all the way round, so that what lies under it is taken away.</param>
/// <param name="Side">On which side.</param>
public readonly record struct GearLayer(GearSlot Slot, BodyZone Zones, int FromMm, int ToMm, bool Closed, GearSide Side = GearSide.Both);

/// <summary>
/// The seventeen zones of a suit: in which order the parts lie on each other, how much room each has, and what each hides. A part of any weight class keeps within its
/// slot's room, and so parts of different classes can be mixed and never meet.
/// </summary>
public static class GearZones
{
    private const BodyZone Trunk = BodyZone.Chest | BodyZone.Back | BodyZone.Waist;
    private const BodyZone Legs = BodyZone.Thighs | BodyZone.Knees;
    private const BodyZone Clothed = BodyZone.Neck | BodyZone.Shoulders | Trunk | BodyZone.Hips | BodyZone.UpperArms | BodyZone.Forearms | Legs | BodyZone.Shins | BodyZone.Feet;

    /// <summary>Every slot's room, from the skin outward.</summary>
    public static IReadOnlyList<GearLayer> All { get; } =
    [
        new(GearSlot.Undersuit, Clothed, 0, 20, Closed: true),
        new(GearSlot.Gloves, BodyZone.Hands, 0, 15, Closed: true),
        // What is on the head goes over the hair; it may be open in front, and hang over the neck.
        new(GearSlot.Helmet, BodyZone.Crown, 0, 150, Closed: true),
        new(GearSlot.Helmet, BodyZone.Face, 0, 150, Closed: false),
        new(GearSlot.Helmet, BodyZone.Neck, 60, 150, Closed: false),
        new(GearSlot.LegGuards, BodyZone.Hips, 20, 45, Closed: true),
        new(GearSlot.LegGuards, Legs, 20, 70, Closed: true),
        // Over a boot's shaft, so that water runs off it and not into it.
        new(GearSlot.Boots, BodyZone.Feet, 20, 75, Closed: true),
        new(GearSlot.Boots, BodyZone.Shins, 20, 40, Closed: true),
        new(GearSlot.LegGuards, BodyZone.Shins, 40, 90, Closed: true),
        new(GearSlot.ChestPlate, Trunk, 20, 90, Closed: true),
        new(GearSlot.ChestPlate, BodyZone.Neck | BodyZone.Shoulders, 20, 60, Closed: true),
        // A coat's skirts, or a trunk's lower edge: over the trousers, and open below.
        new(GearSlot.ChestPlate, BodyZone.Hips, 45, 90, Closed: false),
        new(GearSlot.ArmGuards, BodyZone.UpperArms | BodyZone.Forearms, 20, 65, Closed: true),
        new(GearSlot.ShoulderGuards, BodyZone.Shoulders | BodyZone.UpperArms, 65, 95, Closed: false),
        new(GearSlot.Belt, BodyZone.Waist | BodyZone.Hips, 90, 110, Closed: false),
        new(GearSlot.Harness, BodyZone.Shoulders | BodyZone.Chest | BodyZone.Back, 95, 110, Closed: false),
        new(GearSlot.Cloak, BodyZone.Shoulders | BodyZone.UpperArms | Trunk, 110, 140, Closed: false),
        new(GearSlot.Backpack, BodyZone.Back | BodyZone.Waist, 140, 450, Closed: false),
        new(GearSlot.ModuleOne, BodyZone.Hips, 110, 170, Closed: false, GearSide.Left),
        new(GearSlot.ModuleTwo, BodyZone.Hips, 110, 170, Closed: false, GearSide.Right),
        // A bag at the hip is a backpack too.
        new(GearSlot.Backpack, BodyZone.Hips, 170, 400, Closed: false),
        new(GearSlot.Sidearm, BodyZone.Thighs, 70, 130, Closed: false, GearSide.Right),
        new(GearSlot.Tool, BodyZone.Thighs, 70, 150, Closed: false, GearSide.Left),
        new(GearSlot.MainWeapon, BodyZone.Hands, 15, 90, Closed: false),
    ];

    /// <summary>What can lie on one zone, on one side, from the skin outward.</summary>
    public static IReadOnlyList<GearLayer> On(BodyZone zone, GearSide side) =>
        [.. All.Where(layer => layer.Zones.HasFlag(zone) && (layer.Side & side) != 0).OrderBy(layer => layer.FromMm)];

    /// <summary>Where the undersuit, or the skin where there is none, is hidden by what is worn, and is taken away.</summary>
    public static BodyZone HiddenUnder(IReadOnlySet<GearSlot> worn) =>
        All.Where(layer => Hides(layer, worn)).Aggregate(BodyZone.None, (hidden, layer) => hidden | layer.Zones);

    /// <summary>Whether nothing is seen of the undersuit, so that it need not be drawn.</summary>
    public static bool HidesUndersuit(IReadOnlySet<GearSlot> worn) => (Clothed & ~HiddenUnder(worn)) == BodyZone.None;

    /// <summary>The innermost part that hides a zone, or null when it is seen.</summary>
    public static GearSlot? HiddenBy(BodyZone zone, IReadOnlySet<GearSlot> worn) =>
        On(zone, GearSide.Both).Where(layer => Hides(layer, worn)).Select(layer => (GearSlot?)layer.Slot).FirstOrDefault();

    private static bool Hides(GearLayer layer, IReadOnlySet<GearSlot> worn) => layer.Closed && layer.Slot != GearSlot.Undersuit && worn.Contains(layer.Slot);
}

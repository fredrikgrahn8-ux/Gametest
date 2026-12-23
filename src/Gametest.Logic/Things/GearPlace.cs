namespace Gametest.Logic.Things;

/// <summary>The seventeen places a thing can be worn or held, in the concept's order. The values are fixed.</summary>
public enum GearPlace : byte
{
    /// <summary>No place: in the backpack.</summary>
    None = 0,

    /// <summary>Armour: helmet.</summary>
    Helmet = 1,

    /// <summary>Armour: shoulder guards.</summary>
    ShoulderGuards = 2,

    /// <summary>Armour: chest plate.</summary>
    ChestPlate = 3,

    /// <summary>Armour: arm guards.</summary>
    ArmGuards = 4,

    /// <summary>Armour: gloves.</summary>
    Gloves = 5,

    /// <summary>Armour: leg guards.</summary>
    LegGuards = 6,

    /// <summary>Armour: boots.</summary>
    Boots = 7,

    /// <summary>Armour: belt.</summary>
    Belt = 8,

    /// <summary>Layers and carriers: undersuit.</summary>
    Undersuit = 9,

    /// <summary>Layers and carriers: cloak.</summary>
    Cloak = 10,

    /// <summary>Layers and carriers: harness.</summary>
    Harness = 11,

    /// <summary>Layers and carriers: backpack.</summary>
    Backpack = 12,

    /// <summary>Modules: suit module 1.</summary>
    SuitModule1 = 13,

    /// <summary>Modules: suit module 2.</summary>
    SuitModule2 = 14,

    /// <summary>Hands: main weapon.</summary>
    MainWeapon = 15,

    /// <summary>Hands: sidearm.</summary>
    Sidearm = 16,

    /// <summary>Hands: tool.</summary>
    Tool = 17,
}

/// <summary>The four groups of places. The values are fixed.</summary>
public enum GearGroup : byte
{
    /// <summary>Helmet to belt, places 1 to 8.</summary>
    Armour = 0,

    /// <summary>Undersuit to backpack, places 9 to 12.</summary>
    LayersAndCarriers = 1,

    /// <summary>The two suit modules, places 13 and 14.</summary>
    Modules = 2,

    /// <summary>Main weapon, sidearm and tool, places 15 to 17.</summary>
    Hands = 3,
}

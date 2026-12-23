namespace Gametest.Generators;

/// <summary>What something at the outpost is made of. The number is what the shader (<c>client/materials/outpost.gdshader</c>) reads: whoever changes one changes the other.</summary>
public enum OutpostStuff : byte
{
    /// <summary>Concrete cast on the spot, with the marks of the boards it was cast in, which lie along U.</summary>
    Cast = 0,

    /// <summary>Concrete from the Landing's moulds, smooth, in modules.</summary>
    Moulded = 1,

    /// <summary>Weathered timber, its grain along U; a wall of it has a board for each 18 cm of V.</summary>
    Timber = 2,

    /// <summary>A single piece of timber.</summary>
    Beam = 3,

    /// <summary>Dark sheet roof; its seams run along V, one for each 45 cm of U.</summary>
    Sheet = 4,

    /// <summary>Brushed steel, brushed along U.</summary>
    Steel = 5,

    /// <summary>Galvanised steel, dull and mottled.</summary>
    Zinc = 6,

    /// <summary>Steel under a worn grey-green coat.</summary>
    Painted = 7,

    /// <summary>Glass with a dark room behind it.</summary>
    Glass = 8,

    /// <summary>Glass with a light behind it.</summary>
    LitGlass = 9,

    /// <summary>The glass of a lamp.</summary>
    Lamp = 10,

    /// <summary>Cloth: a tarpaulin.</summary>
    Cloth = 11,

    /// <summary>Rubber, tar and cable.</summary>
    Black = 12,

    /// <summary>Paper on a board.</summary>
    Paper = 13,

    /// <summary>The colour of what one takes hold of.</summary>
    Grip = 14,

    /// <summary>Boards within doors, never rained on.</summary>
    Indoors = 15,

    /// <summary>Cut wood and peat, seen from the end.</summary>
    Cut = 16,

    /// <summary>A flag's cloth, that the wind moves: V is how far along its line it is, and UV2 how free it hangs.</summary>
    Flag = 17,

    /// <summary>The scale's plate, bright where sacks have been set down.</summary>
    Bright = 18,

    /// <summary>Leather, felt and wool.</summary>
    Leather = 19,

    /// <summary>A slab in the yard, walked on.</summary>
    Slab = 20,

    /// <summary>Concrete laid by a machine in thin layers, one on the other along V.</summary>
    Printed = 21,

    /// <summary>Hull plate that has been in orbit and come down: painted once, scorched, in panels with their fasteners. Its number of chance says which of its colours it has.</summary>
    Hull = 22,

    /// <summary>The tiles of a heat shield, some of them gone.</summary>
    Tile = 23,

    /// <summary>Matt composite, moulded.</summary>
    Composite = 24,

    /// <summary>The inside of what flew: pale panels, dark where hands have been.</summary>
    Lining = 25,

    /// <summary>What has been painted on hull plate through a stencil.</summary>
    Mark = 26,

    /// <summary>A worn display, some of its parts dead.</summary>
    Display = 27,

    /// <summary>The strip on a cell that shows its charge, which is its number of chance.</summary>
    Charge = 28,
}

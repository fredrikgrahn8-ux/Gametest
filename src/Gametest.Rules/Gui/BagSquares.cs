using Gametest.Logic.Things;

namespace Gametest.Rules.Gui;

/// <summary>
/// Where the squares of the open bag are, in the window's pixels, and which of them a place is on. The slots go from the left and
/// then down, and only the last row can be shorter.
/// </summary>
/// <param name="Left">Where the first square begins.</param>
/// <param name="Top">Where the first row begins.</param>
/// <param name="Width">From there to where the last square of a whole row ends.</param>
/// <param name="High">How high a square is.</param>
/// <param name="InRow">How many there are in a whole row.</param>
/// <param name="Count">How many there are.</param>
public sealed record BagSquares(float Left, float Top, float Width, float High, int InRow, int Count)
{
    /// <summary>How many rows there are.</summary>
    public int Rows => (Count + InRow - 1) / InRow;

    /// <summary>
    /// The squares of a backpack: its slots in two rows, or in four where so many beside each other have no room, and after them
    /// one for each that the law would not let in.
    /// </summary>
    /// <param name="left">Where they begin.</param>
    /// <param name="top">Where they begin.</param>
    /// <param name="width">How much room there is beside each other.</param>
    /// <param name="line">How much of it the line after the last one takes.</param>
    /// <param name="wideAtLeast">What a square has to have of it.</param>
    /// <param name="high">How high a square is.</param>
    /// <param name="last">The last slot where something lies.</param>
    public static BagSquares In(float left, float top, float width, float line, float wideAtLeast, float high, int last)
    {
        const int Half = Backpack.Slots / 2;
        return new(left, top, width - line, high, Half * wideAtLeast <= width ? Half : Half / 2, Math.Max(Backpack.Slots, last + 1));
    }

    /// <summary>Sixteen squares four by four, and after them one for each that is too many: the bag's with something open beside it, and those of what is open.</summary>
    /// <param name="left">Where they begin.</param>
    /// <param name="top">Where they begin.</param>
    /// <param name="width">How much room there is beside each other.</param>
    /// <param name="line">How much of it the line after the last one takes.</param>
    /// <param name="high">How high a square is.</param>
    /// <param name="last">The last one where something lies, counted from 0.</param>
    public static BagSquares FourByFour(float left, float top, float width, float line, float high, int last) =>
        new(left, top, width - line, high, Backpack.Slots / 4, Math.Max(Backpack.Slots, last + 1));

    /// <summary>Where the last row ends.</summary>
    public float Bottom => Top + (Rows * High);

    /// <summary>How many squares a row has.</summary>
    /// <param name="row">The row, counted from 0.</param>
    public int CountIn(int row) => Math.Clamp(Count - (row * InRow), 0, InRow);

    /// <summary>Where a column begins, or where the last one ends: a whole pixel from the first one's edge.</summary>
    /// <param name="column">The column, counted from 0.</param>
    public float Edge(int column) => Left + MathF.Round(column * Width / InRow);

    /// <summary>The edges of a slot's square.</summary>
    /// <param name="slot">The slot.</param>
    public (float Left, float Top, float Right, float Bottom) Of(int slot)
    {
        var (row, column) = Math.DivRem(slot, InRow);
        return (Edge(column), Top + (row * High), Edge(column + 1), Top + ((row + 1) * High));
    }

    /// <summary>The slot whose square a place is on, or null for none. Where two squares meet it is the later one's.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public int? SlotAt(float x, float y)
    {
        for (var slot = 0; slot < Count; slot++)
        {
            var (left, top, right, bottom) = Of(slot);
            if (x >= left && x < right && y >= top && y < bottom)
            {
                return slot;
            }
        }

        return null;
    }

    /// <summary>The place nearest to one that is within the rows; beside a shorter last row it is on no square.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public (float X, float Y) Inside(float x, float y) => (Math.Clamp(x, Left, Edge(InRow) - 1), Math.Clamp(y, Top, Top + (Rows * High) - 1));

    /// <summary>
    /// Where a place on the squares is when they have moved, or are lower than they were: what is said over the bag pushes it down and
    /// lets it up again, and a pointer that stood still would then be on another square.
    /// </summary>
    /// <param name="before">The squares as they were.</param>
    /// <param name="x">Where it was, from the left.</param>
    /// <param name="y">Where it was, from the top.</param>
    public (float X, float Y) Follow(BagSquares before, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(before);
        return Inside(x + Left - before.Left, Top + ((y - before.Top) * High / before.High));
    }
}

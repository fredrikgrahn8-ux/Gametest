using Gametest.Logic.Things;

namespace Gametest.Rules.Gui;

/// <summary>A line of the open bag that is a place of its own: where it is, in the window's pixels.</summary>
/// <param name="Left">Where it begins.</param>
/// <param name="Top">Where it begins.</param>
/// <param name="Width">How wide it is.</param>
/// <param name="High">How high it is.</param>
public sealed record BagLine(float Left, float Top, float Width, float High)
{
    /// <summary>Whether a place is on it.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public bool Has(float x, float y) => x >= Left && x < Left + Width && y >= Top && y < Top + High;
}

/// <summary>What the open bag has of the window, and the sizes of what it is made of; all in the window's pixels.</summary>
/// <param name="Left">Where it begins.</param>
/// <param name="Top">Where it begins, under what is said at the top.</param>
/// <param name="Width">How wide it is.</param>
/// <param name="Bottom">Where all of it must end.</param>
public sealed record BagRoom(float Left, float Top, float Width, float Bottom)
{
    /// <summary>Between two holders, the bag and what is open beside it.</summary>
    public float Gap { get; init; }

    /// <summary>A heading, with the air under it.</summary>
    public float Heading { get; init; }

    /// <summary>The line that shows what the bag weighs, with the air under it.</summary>
    public float Weighs { get; init; }

    /// <summary>The line of what is chosen; the one that throws away has as much under it.</summary>
    public float Row { get; init; }

    /// <summary>The air over the line that throws away.</summary>
    public float Air { get; init; }

    /// <summary>A line between two squares.</summary>
    public float Line { get; init; }

    /// <summary>The narrowest that a square is where eight are beside each other.</summary>
    public float WideAtLeast { get; init; }

    /// <summary>The lowest that a square is with something open beside the bag: a name of two words is read in it.</summary>
    public float HighAtLeast { get; init; }

    /// <summary>How high a square is where there is room for it.</summary>
    public float High { get; init; }
}

/// <summary>
/// All that can be pointed at while the bag is open: its squares, those of what stands open beside it, and the line that throws
/// away while something is held. A place is told by the one count of <see cref="Spots"/>.
/// </summary>
/// <param name="Bag">The bag's squares.</param>
/// <param name="Box">The squares of what is open beside it, or null for nothing.</param>
/// <param name="Throw">The line that throws away, or null while nothing is held that can go there, and where it has no room.</param>
public sealed record BagPlaces(BagSquares Bag, BagSquares? Box, BagLine? Throw)
{
    /// <summary>Where the bag's heading begins.</summary>
    public float BagHead { get; init; }

    /// <summary>Where the heading of what is open beside it begins.</summary>
    public float BoxHead { get; init; }

    /// <summary>Where the line of what is chosen begins, under all the squares.</summary>
    public float Under { get; init; }

    /// <summary>Where that line ends.</summary>
    public float UnderEnds { get; init; }

    /// <summary>Where all of it ends to the right.</summary>
    public float Right { get; init; }

    /// <summary>
    /// The bag alone: its squares in two rows, or in four where so many beside each other have no room (<see cref="BagSquares.In"/>).
    /// </summary>
    /// <param name="room">What there is of the window.</param>
    /// <param name="last">The bag's last slot where something lies.</param>
    /// <param name="throws">Whether something is held that can be thrown away.</param>
    public static BagPlaces Alone(BagRoom room, int last, bool throws)
    {
        ArgumentNullException.ThrowIfNull(room);
        var bag = BagSquares.In(room.Left, room.Top + room.Heading + room.Weighs, room.Width, room.Line, room.WideAtLeast, room.High, last);
        var under = bag.Bottom + room.Line;
        return new(bag, null, throws ? ThrowUnder(room, under, bag.Width) : null) { BagHead = room.Top, Under = under, UnderEnds = under + room.Row, Right = bag.Left + bag.Width + room.Line };
    }

    /// <summary>
    /// The bag and what is open beside it, each four by four: beside each other, and together as wide as the bag alone, or with the box
    /// over the bag where eight squares and the air between the two have no room. Where the window is low the squares are.
    /// </summary>
    /// <param name="room">What there is of the window.</param>
    /// <param name="last">The bag's last slot where something lies.</param>
    /// <param name="boxLast">The same of the box, counted from 0.</param>
    /// <param name="throws">Whether something is held that can be thrown away.</param>
    public static BagPlaces WithBox(BagRoom room, int last, int boxLast, bool throws)
    {
        ArgumentNullException.ThrowIfNull(room);
        var isBeside = (Backpack.Slots / 2 * room.WideAtLeast) + room.Gap <= room.Width;
        var each = isBeside ? MathF.Floor((room.Width - room.Gap) / 2) : room.Width;
        BagSquares Of(float left, float top, float high, int filled) => BagSquares.FourByFour(left, top, each, room.Line, high, filled);

        var (bagRows, boxRows) = (Of(0, 0, 1, last).Rows, Of(0, 0, 1, boxLast).Rows);
        var words = isBeside ? room.Heading + room.Weighs + room.Line : (2 * room.Heading) + room.Weighs + (2 * room.Line) + room.Gap;
        var left = room.Bottom - room.Top - words - (2 * room.Row) - room.Air;
        var high = Math.Clamp(MathF.Floor(left / (isBeside ? Math.Max(bagRows, boxRows) : bagRows + boxRows)), room.HighAtLeast, room.High);

        var bagHead = isBeside ? room.Top : room.Top + room.Heading + (boxRows * high) + room.Line + room.Gap;
        var bag = Of(room.Left, bagHead + room.Heading + room.Weighs, high, last);
        var box = isBeside ? Of(room.Left + each + room.Gap, bag.Top, high, boxLast) : Of(room.Left, room.Top + room.Heading, high, boxLast);
        var under = Math.Max(bag.Bottom, box.Bottom) + room.Line;
        var right = (isBeside ? box.Left : bag.Left) + bag.Width + room.Line;
        return new(bag, box, throws ? ThrowUnder(room, under, bag.Width) : null) { BagHead = bagHead, BoxHead = room.Top, Under = under, UnderEnds = under + room.Row, Right = right };
    }

    /// <summary>What is at a place, by <see cref="Spots"/>, or null for nothing that can be pointed at.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public int? SpotAt(float x, float y) =>
        Bag.SlotAt(x, y) ?? (Box?.SlotAt(x, y) is { } slot ? Spots.BoxFirst - slot : Throw?.Has(x, y) == true ? Spots.Throw : null);

    /// <summary>Whether a place is on the windows that are open: their headings, their squares, the lines under them and the air between all of it. Beside them is the world.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public bool Covers(float x, float y)
    {
        var top = Box is null ? BagHead : Math.Min(BagHead, BoxHead);
        var bottom = Throw is { } line ? line.Top + line.High : UnderEnds;
        return x >= Bag.Left && x < Right && y >= top && y < bottom;
    }

    /// <summary>The edges of a place.</summary>
    /// <param name="spot">The place, by <see cref="Spots"/>; one that is there.</param>
    public (float Left, float Top, float Right, float Bottom) Of(int spot) =>
        Spots.IsInBag(spot) ? Bag.Of(spot)
        : Spots.IsBeside(spot) && Box is { } box ? box.Of(Spots.BoxFirst - spot)
        : Throw is { } line ? (line.Left, line.Top, line.Left + line.Width, line.Top + line.High)
        : throw new ArgumentOutOfRangeException(nameof(spot), spot, "there is no such place now");

    /// <summary>
    /// The place nearest to one that the pointer can be at. It goes over what lies between the places too, on nothing there: held
    /// inside them it would never come from one side to the other with a mouse that moves slowly.
    /// </summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public (float X, float Y) Reachable(float x, float y)
    {
        var (left, top) = (Math.Min(Bag.Left, Box?.Left ?? Bag.Left), Math.Min(Bag.Top, Box?.Top ?? Bag.Top));
        var right = Math.Max(Bag.Edge(Bag.InRow), Box?.Edge(Box.InRow) ?? 0);
        var bottom = Math.Max(Math.Max(Bag.Bottom, Box?.Bottom ?? 0), Throw is { } line ? line.Top + line.High : 0);
        return (Math.Clamp(x, left, right - 1), Math.Clamp(y, top, bottom - 1));
    }

    /// <summary>Where a place is when all has moved (<see cref="BagSquares.Follow"/>): on the same square of the same side.</summary>
    /// <param name="before">The places as they were.</param>
    /// <param name="x">Where it was, from the left.</param>
    /// <param name="y">Where it was, from the top.</param>
    /// <returns>The place; null when something has opened or shut beside the bag, for then the squares are others.</returns>
    public (float X, float Y)? Follow(BagPlaces before, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(before);
        if (Box is null != before.Box is null || Bag.InRow != before.Bag.InRow)
        {
            return null;
        }

        return before.SpotAt(x, y) is { } spot && Spots.IsBeside(spot) ? Box!.Follow(before.Box!, x, y)
            : before.SpotAt(x, y) is { } slot && Spots.IsInBag(slot) ? Bag.Follow(before.Bag, x, y)
            : Reachable(x + Bag.Left - before.Bag.Left, y + Under - before.Under);
    }

    // Under the line of what is chosen; not where it would stand on what is under the bag, since a countdown there matters more.
    private static BagLine? ThrowUnder(BagRoom room, float under, float width)
    {
        var line = new BagLine(room.Left, under + room.Row + room.Air, width, room.Row);
        return line.Top + line.High <= room.Bottom ? line : null;
    }
}

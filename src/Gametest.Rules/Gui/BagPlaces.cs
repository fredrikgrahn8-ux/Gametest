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

/// <summary>The question in the middle of the bag's windows, and its two buttons.</summary>
/// <param name="Box">All of it.</param>
/// <param name="Confirm">The button that says yes.</param>
/// <param name="Decline">The button that says no.</param>
public sealed record BagAsks(BagLine Box, BagLine Confirm, BagLine Decline);

/// <summary>The window in the middle of the bag's windows that asks how many of a stack, and what is in it.</summary>
/// <param name="Box">All of it.</param>
/// <param name="Slider">The slider, as high as a hand needs and not as its line.</param>
/// <param name="Number">The number at its end, which is typed and not pointed at.</param>
/// <param name="Ok">The button that says the number.</param>
/// <param name="Cancel">The button that shuts the window.</param>
public sealed record BagSplit(BagLine Box, BagLine Slider, BagLine Number, BagLine Ok, BagLine Cancel)
{
    /// <summary>How far along the slider a place is, from 0 at its first pixel to 1 at its last; beyond the ends it is the end.</summary>
    /// <param name="x">From the left.</param>
    public float ShareAt(float x) => Math.Clamp((x - Slider.Left) / Math.Max(1f, Slider.Width - 1), 0f, 1f);
}

/// <summary>How large the two buttons are, each as wide as its word needs.</summary>
/// <param name="Confirm">How wide the first is: the one that says yes, or OK.</param>
/// <param name="Decline">How wide the one that says no is, or Cancel.</param>
/// <param name="High">How high both are.</param>
public readonly record struct BagButtons(float Confirm, float Decline, float High);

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

    /// <summary>The button that takes all that fits out of what is open beside the bag, in the heading of that; null while it is not there.</summary>
    public BagLine? TakeAll { get; init; }

    /// <summary>Where the line of what is chosen begins, under all the squares.</summary>
    public float Under { get; init; }

    /// <summary>Where that line ends.</summary>
    public float UnderEnds { get; init; }

    /// <summary>Where what is said under all of that ends, why it is so or that Alt says it; null for nothing said.</summary>
    public float? WordsEnd { get; init; }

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

    /// <summary>The same with the button that takes all, which ends where the squares under it do; without anything beside the bag there is none.</summary>
    /// <param name="wide">How wide it is.</param>
    /// <param name="high">How high it is.</param>
    public BagPlaces WithTakeAll(float wide, float high) => Box is { } box ? this with { TakeAll = new(box.Left + box.Width - wide, BoxHead, wide, high) } : this;

    /// <summary>The question that stands over the squares, or null when nothing is asked.</summary>
    public BagAsks? Asks { get; init; }

    /// <summary>
    /// The same with a question over the middle of the squares: between their sides, or over the bag alone where the other stands over
    /// it, so that it is on no heading. Its buttons are beside each other at its bottom.
    /// </summary>
    /// <param name="room">What there is of the window.</param>
    /// <param name="wide">How wide it is.</param>
    /// <param name="high">How high it is.</param>
    /// <param name="edge">The air inside its sides.</param>
    /// <param name="buttons">The size of its buttons.</param>
    /// <param name="between">The air between the two.</param>
    public BagPlaces Asking(BagRoom room, float wide, float high, float edge, BagButtons buttons, float between)
    {
        var box = OverTheMiddle(room, wide, high);
        var (first, second) = AtTheBottom(box, edge, buttons, between);
        return this with { Asks = new(box, first, second) };
    }

    /// <summary>The window that stands over the squares and asks how many, or null when it does not.</summary>
    public BagSplit? Splits { get; init; }

    /// <summary>The same with the window that asks how many, where a question stands: its buttons at its bottom, and over them the slider with the number at its end.</summary>
    /// <param name="room">What there is of the window.</param>
    /// <param name="wide">How wide it is.</param>
    /// <param name="high">How high it is.</param>
    /// <param name="edge">The air inside its sides, and between the slider and the buttons.</param>
    /// <param name="buttons">The size of its buttons; the slider is as high as they are.</param>
    /// <param name="number">How wide the number is.</param>
    /// <param name="between">The air between the two buttons, and before the number.</param>
    public BagPlaces Splitting(BagRoom room, float wide, float high, float edge, BagButtons buttons, float number, float between)
    {
        ArgumentNullException.ThrowIfNull(room);
        var box = OverTheMiddle(room, wide, high);
        var (first, second) = AtTheBottom(box, edge, buttons, between);
        var over = first.Top - edge - buttons.High;
        var ends = box.Left + wide - edge;
        var slider = new BagLine(box.Left + edge, over, ends - number - between - box.Left - edge, buttons.High);
        return this with { Splits = new(box, slider, new(ends - number, over, number, buttons.High), first, second) };
    }

    // Between the sides of the squares, and as low as it can without leaving what the bag covers.
    private BagLine OverTheMiddle(BagRoom room, float wide, float high)
    {
        var squares = Under - room.Line - Bag.Top;
        var top = Bag.Top + MathF.Round(Math.Max(0, Math.Min((squares - high) / 2, UnderEnds - Bag.Top - high)));
        return new(MathF.Round((Bag.Left + Right - room.Line - wide) / 2), top, wide, high);
    }

    private static (BagLine First, BagLine Second) AtTheBottom(BagLine box, float edge, BagButtons buttons, float between)
    {
        var (left, top) = (box.Left + MathF.Round((box.Width - buttons.Confirm - between - buttons.Decline) / 2), box.Top + box.High - edge - buttons.High);
        return (new(left, top, buttons.Confirm, buttons.High), new(left + buttons.Confirm + between, top, buttons.Decline, buttons.High));
    }

    /// <summary>What is at a place, by <see cref="Spots"/>, or null for nothing that can be pointed at. While something is asked that is its two buttons and nothing else, and the slider where it is how many.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public int? SpotAt(float x, float y) =>
        Splits is { } splits ? (splits.Ok.Has(x, y) ? Spots.Ok : splits.Cancel.Has(x, y) ? Spots.Cancel : splits.Slider.Has(x, y) ? Spots.Slider : null)
        : Asks is { } asks ? (asks.Confirm.Has(x, y) ? Spots.Confirm : asks.Decline.Has(x, y) ? Spots.Decline : null)
        : Bag.SlotAt(x, y) ?? (Box?.SlotAt(x, y) is { } slot ? Spots.BoxFirst - slot : Throw?.Has(x, y) == true ? Spots.Throw : TakeAll?.Has(x, y) == true ? Spots.TakeAll : null);

    /// <summary>Whether a place is on the windows that are open: their headings, their squares, the lines and the words under them and the air between all of it. Beside them is the world.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public bool Covers(float x, float y)
    {
        var top = Box is null ? BagHead : Math.Min(BagHead, BoxHead);
        var bottom = Math.Max(Throw is { } line ? line.Top + line.High : UnderEnds, WordsEnd ?? 0);
        return (x >= Bag.Left && x < Right && y >= top && y < bottom) || (Asks?.Box ?? Splits?.Box)?.Has(x, y) == true;
    }

    /// <summary>The edges of a place.</summary>
    /// <param name="spot">The place, by <see cref="Spots"/>; one that is there.</param>
    public (float Left, float Top, float Right, float Bottom) Of(int spot) =>
        Spots.IsInBag(spot) ? Bag.Of(spot)
        : Spots.IsBeside(spot) && Box is { } box ? box.Of(Spots.BoxFirst - spot)
        : LineOf(spot) is { } line ? (line.Left, line.Top, line.Left + line.Width, line.Top + line.High)
        : throw new ArgumentOutOfRangeException(nameof(spot), spot, "there is no such place now");

    private BagLine? LineOf(int spot) => spot switch
    {
        Spots.Throw => Throw,
        Spots.Confirm => Asks?.Confirm,
        Spots.Decline => Asks?.Decline,
        Spots.TakeAll => TakeAll,
        Spots.Ok => Splits?.Ok,
        Spots.Cancel => Splits?.Cancel,
        Spots.Slider => Splits?.Slider,
        _ => null,
    };

    /// <summary>
    /// Whether the squares are elsewhere than they were, or others: a pointer that stood still can then be on another. A question that
    /// comes or goes counts too, and so does the window that asks how many, since its buttons take the squares' place. The line that throws
    /// away, the button that takes all and the words under the squares come and go without moving anything, and are none of them.
    /// </summary>
    /// <param name="before">The places as they were, or null for none.</param>
    /// <param name="now">The places as they are, or null for none.</param>
    public static bool HaveMoved(BagPlaces? before, BagPlaces? now) =>
        OnlyTheSquares(before) != OnlyTheSquares(now);

    private static BagPlaces? OnlyTheSquares(BagPlaces? places) => places is null ? null : places with { Throw = null, TakeAll = null, WordsEnd = null };

    // Under the line of what is chosen; not where it would stand on what is under the bag, since a countdown there matters more.
    private static BagLine? ThrowUnder(BagRoom room, float under, float width)
    {
        var line = new BagLine(room.Left, under + room.Row + room.Air, width, room.Row);
        return line.Top + line.High <= room.Bottom ? line : null;
    }
}

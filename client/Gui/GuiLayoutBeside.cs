using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The open bag's squares, what stands open beside it, and the line that throws away. Where each is <see cref="BagPlaces"/> says, so that
/// the pointer is on what is seen.
/// </summary>
internal sealed partial class GuiLayout
{
    // All that can be pointed at in the open bag; null while there is nothing to point at.
    private BagPlaces? places;

    /// <summary>The place nearest to one that the pointer in the open bag can be at.</summary>
    /// <param name="places">All that can be pointed at.</param>
    /// <param name="at">The place.</param>
    public static Vector2 Reachable(BagPlaces places, Vector2 at)
    {
        var (x, y) = places.Reachable(at.X, at.Y);
        return new Vector2(x, y);
    }

    // The bag, and beside it what is open there: each a heading and squares, and under both what is chosen and what comes of it. What the
    // law would not let in has squares of its own after the last. While something is held the line that throws away stands where the
    // reasons do else, so that nothing moves for it.
    private void Holders(List<GuiItem> bag, Vector2 at, float width, bool alt)
    {
        var filled = bag.Where(t => t.Slot is not null and not Spots.Throw).ToList();
        var (box, line) = (bag.Find(t => t is { IsBeside: true, Slot: null }), bag.Skip(1).FirstOrDefault(t => t is { IsBeside: false, Slot: null }));
        var throws = bag.Find(t => t.Slot == Spots.Throw);
        var last = filled.Where(t => !t.IsBeside).Select(t => t.Slot!.Value).DefaultIfEmpty(0).Max();
        var boxLast = filled.Where(t => t.IsBeside).Select(t => Spots.BoxFirst - t.Slot!.Value).DefaultIfEmpty(0).Max();
        var room = sizes.BagRoom(at, width, LowestOfBag(at, width));
        var all = box is null ? BagPlaces.Alone(room, last, throws is not null) : BagPlaces.WithBox(room, last, boxLast, throws is not null);
        places = all;

        Heading(bag[0], new Vector2(at.X, all.BagHead), all.Bag.Width);
        Weighs(bag[0], new Vector2(at.X, all.BagHead + room.Heading), all.Bag.Width);
        Grid(all.Bag, string.Empty);
        if (box is not null && all.Box is { } beside)
        {
            Words(GuiPart.Bag, "box heading", box.Title, beside.Left, all.BoxHead + (sizes.KeyHeight(GuiText.Key) / 2), GuiText.Heading);
            Grid(beside, "box ");
        }

        foreach (var thing in filled)
        {
            InSquare(thing, BoxOf(all, thing.Slot!.Value), thing.IsBeside ? "box " : string.Empty);
        }

        if (throws is not null && all.Throw is not null)
        {
            Throwing(throws, BoxOf(all, Spots.Throw), all);
        }

        if (filled.Find(t => t.Chosen) is { Slot: { } chosen })
        {
            CornersOf("corner ", BoxOf(all, chosen));
            Pointer(all, BoxOf(all, chosen));
        }

        var under = all.Under;
        if (line is not null)
        {
            ChosenRow(line, new Vector2(at.X, under), width);
            under += RowHigh;
        }

        CardGivesWay(under, at.X + width);

        // In a window so low that they would stand on a countdown under the bag they are left out: that matters more.
        var lines = bag[0].Why is null ? sizes.KeyHeight(GuiText.RestingKey) : 2 * sizes.LineOf(GuiText.Small);
        if (throws is null && under + sizes.KeyGap + lines <= room.Bottom + sizes.ThingGap - sizes.SmallGap)
        {
            Reasons(bag[0].Why, alt, new Vector2(at.X, under), width);
        }
    }

    // The bag ends over the card where it would stand on it.
    private float LowestOfBag(Vector2 at, float width) =>
        Math.Min(sizes.Window.Y - sizes.EdgeY, cardBegins < at.X + width + sizes.ThingGap ? TopOf(GuiPart.Doing, sizes.Window.Y) - sizes.ThingGap : sizes.Window.Y);

    // Where the squares are as low as they can be and the bag still comes down to a countdown, that stands lower, as far as the window goes:
    // the abilities, which are under it else, are not shown with the bag open.
    private void CardGivesWay(float bagEnds, float right)
    {
        var card = marks.Where(m => m.Part == GuiPart.Doing).ToList();
        if (card.Count == 0 || cardBegins >= right + sizes.ThingGap)
        {
            return;
        }

        var down = MathF.Ceiling(Math.Min(bagEnds + sizes.SmallGap - card.Min(m => m.Box.Position.Y), sizes.Window.Y - sizes.EdgeY - card.Max(m => m.Box.End.Y)));
        for (var i = 0; i < marks.Count && down > 0; i++)
        {
            if (marks[i].Part == GuiPart.Doing)
            {
                marks[i] = marks[i] with { Box = marks[i].Box with { Position = marks[i].Box.Position + new Vector2(0, down) } };
            }
        }
    }

    // The facts end where the squares do: in one line, or where that has no room beside the name in two smaller ones.
    private void Heading(GuiItem heading, Vector2 at, float width)
    {
        const GuiPart Part = GuiPart.Bag;
        var (keyHeight, indent) = (sizes.KeyHeight(GuiText.Key), sizes.KeyHeight(GuiText.Key) + sizes.KeyGap);
        var middle = at.Y + (keyHeight / 2);
        Key(Part, "close", heading.Key, at, GuiText.Key, GuiTone.White);
        Words(Part, "heading", heading.Title, at.X + indent, middle, GuiText.Heading);
        if (indent + Width(heading.Title, GuiText.Heading) + sizes.FactGap + FactsWidth(heading.Facts, GuiText.Small) <= width)
        {
            FactsToTheRight(heading.Facts, "load ", at.X + width, middle);
            return;
        }

        string[] each = [.. heading.Facts.SelectMany(f => f.Split(", "))];
        var line = sizes.LineOf(GuiText.Small);
        foreach (var (fact, i) in each.Select((f, i) => (f, i)))
        {
            var right = at.X + width - Width(fact, GuiText.Small);
            Words(Part, "load " + i, fact, right, middle + (line * (i - ((each.Length - 1) / 2f))), GuiText.Small);
        }
    }

    private void Grid(BagSquares squares, string name)
    {
        for (var row = 0; row <= squares.Rows; row++)
        {
            // As long as the row over it, since only the last can be shorter.
            var y = squares.Top + (row * squares.High);
            Hairline($"{name}row {row}", squares.Left, y, squares.Edge(squares.CountIn(Math.Max(0, row - 1))) - squares.Left + sizes.Hairline);
            for (var column = 0; row < squares.Rows && column <= squares.CountIn(row); column++)
            {
                // Between the lines and not over them, where the two would be seen as a dot.
                var side = new Rect2(squares.Edge(column), y + sizes.Hairline, sizes.Hairline, squares.High - sizes.Hairline);
                marks.Add(new LineMark(GuiPart.Bag, $"{name}row {row} side {column}", side, GuiTone.Unreached));
            }
        }
    }

    // A square of its own as wide as the bag, with corners round it while the pointer is on it: what is let go there is asked about.
    private void Throwing(GuiItem item, Rect2 box, BagPlaces all)
    {
        Hairline("throw top", box.Position.X, box.Position.Y, box.Size.X + sizes.Hairline);
        Hairline("throw bottom", box.Position.X, box.End.Y - sizes.Hairline, box.Size.X + sizes.Hairline);
        foreach (var side in new[] { box.Position.X, box.End.X })
        {
            marks.Add(new LineMark(
                GuiPart.Bag, side > box.Position.X ? "throw right" : "throw left", new Rect2(side, box.Position.Y + sizes.Hairline, sizes.Hairline, box.Size.Y - (2 * sizes.Hairline)), GuiTone.Unreached));
        }

        var isOn = pointer is { } put && Reachable(all, put) is var tip && all.SpotAt(tip.X, tip.Y) == Spots.Throw;
        var x = box.Position.X + sizes.KeyHeight(GuiText.Key) + sizes.KeyGap;
        Words(GuiPart.Bag, "throw", item.Title, x, box.GetCenter().Y, GuiText.Small, isOn ? GuiTone.White : GuiTone.Dimmed);
        if (isOn)
        {
            CornersOf("throw corner ", box with { Size = new Vector2(box.Size.X, box.Size.Y - sizes.Hairline) });
        }
    }

    // What E does with the chosen one, or the question: what is asked first, what is lost by it, and the yes at the far end, away from
    // where the key stands else.
    private void ChosenRow(GuiItem line, Vector2 at, float width)
    {
        if (line.Action.Length == 0)
        {
            ThingRow(line, "chosen", "key", at, width, GuiText.Title);
            return;
        }

        var (keyWidth, keyHeight, middle) = (KeyWidth(line.Key, GuiText.Key), sizes.KeyHeight(GuiText.Key), at.Y + (RowHigh / 2));
        var x = at.X + keyHeight + sizes.KeyGap;
        Words(GuiPart.Bag, "asks", line.Title, x, middle, GuiText.Title);
        Facts(GuiPart.Bag, line.Facts, x + Width(line.Title, GuiText.Title) + sizes.WordGap, middle, "asks ", GuiText.Small, GuiTone.White);
        x = at.X + width - Width(line.Action, GuiText.Title);
        Words(GuiPart.Bag, "yes", line.Action, x, middle, GuiText.Title);
        Key(GuiPart.Bag, "yes key", line.Key, new Vector2(x - sizes.PartGap - keyWidth, middle - (keyHeight / 2)), GuiText.Key, line.Now ? GuiTone.Now : GuiTone.White);
    }

    private static Rect2 BoxOf(BagPlaces all, int spot)
    {
        var (left, top, right, bottom) = all.Of(spot);
        return new Rect2(left, top, right - left, bottom - top);
    }

    private void CornersOf(string name, Rect2 box) =>
        Corners(GuiPart.Bag, box with { Position = box.Position + (Vector2.One * sizes.Hairline / 2) }, Vector2.One * sizes.KeyGap, name);

    // Where it was put, or on the chosen square, beside the name's second word and over the number. A dot goes along with it
    // while it holds something, and the corners stay where that lies.
    private void Pointer(BagPlaces all, Rect2 chosen)
    {
        var beside = new Vector2(chosen.End.X - (2 * sizes.Arrow.X) - (sizes.Arrow.X / 2), chosen.Position.Y + sizes.SmallGap + sizes.LineOf(GuiText.Small) + sizes.Hairline);
        var tip = (pointer is { } put ? Reachable(all, put) : beside).Round();
        var (foot, aside) = (tip + new Vector2(0, sizes.Arrow.Y), tip + (Vector2.One * sizes.Arrow.X));
        marks.Add(new ArrowMark(GuiPart.Bag, "pointer", Around(foot, tip, aside), GuiTone.White, foot, tip, aside));
        if (holds)
        {
            Dot(GuiPart.Bag, "held", aside.X + (sizes.Dot / 2), foot.Y, sizes.Dot, true);
        }
    }
}

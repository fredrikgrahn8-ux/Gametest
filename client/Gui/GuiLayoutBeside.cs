using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The open bag's squares, what stands open beside it, the line that throws away, the question before that is done, and the window that asks how many of a stack. Where each is <see cref="BagPlaces"/> says, so that
/// the pointer is on what is seen.
/// </summary>
internal sealed partial class GuiLayout
{
    // All that can be pointed at in the open bag; null while there is nothing to point at.
    private BagPlaces? places;

    // The bag, and beside it what is open there: each a heading and squares, and under both what is chosen and what comes of it. What the
    // law would not let in has squares of its own after the last. While something is held the line that throws away stands where the
    // reasons do else, so that nothing moves for it.
    private void Holders(List<GuiItem> bag, Vector2 at, float width, bool alt)
    {
        var filled = bag.Where(t => t.Slot is { } slot && slot != Spots.Throw && !Spots.IsButton(slot)).ToList();
        var asks = bag.Find(t => t.Does == GuiDo.ThrowAway);
        var howMany = bag.Find(t => t.Does == GuiDo.HowMany);
        var (box, line) = (bag.Find(t => t is { IsBeside: true, Slot: null }), bag.Skip(1).FirstOrDefault(t => t is { IsBeside: false, Slot: null } && t != asks && t != howMany));
        var throws = bag.Find(t => t.Slot == Spots.Throw);
        var last = filled.Where(t => !t.IsBeside).Select(t => t.Slot!.Value).DefaultIfEmpty(0).Max();
        var boxLast = filled.Where(t => t.IsBeside).Select(t => Spots.BoxFirst - t.Slot!.Value).DefaultIfEmpty(0).Max();
        var room = sizes.BagRoom(at, width, LowestOfBag(at, width));
        var all = box is null ? BagPlaces.Alone(room, last, throws is not null) : BagPlaces.WithBox(room, last, boxLast, throws is not null);
        var takesAll = bag.Find(t => t.Slot == Spots.TakeAll);
        all = takesAll is null ? all : all.WithTakeAll(KeyWidth(takesAll.Title, GuiText.Key), sizes.KeyHeight(GuiText.Key));
        all = asks is null ? all : Asking(all, room, bag, asks);
        all = howMany is null ? all : Splitting(all, room, bag, howMany);
        places = all;

        Heading(bag[0], new Vector2(at.X, all.BagHead), all.Bag.Width);
        Weighs(bag[0], new Vector2(at.X, all.BagHead + room.Heading), all.Bag.Width);
        Grid(all.Bag, string.Empty);
        if (box is not null && all.Box is { } beside)
        {
            var middle = all.BoxHead + (sizes.KeyHeight(GuiText.Key) / 2);
            Words(GuiPart.Bag, "box heading", box.Title, beside.Left, middle, GuiText.Heading);
            FactsInHeading(box.Facts, "stays ", beside.Left + Width(box.Title, GuiText.Heading), beside.Left + beside.Width, middle);
            if (takesAll is not null)
            {
                Button(GuiPart.Bag, "button " + takesAll.Title, takesAll.Title, BoxOf(all, Spots.TakeAll).Position, pointsAt == Spots.TakeAll);
            }

            Grid(beside, "box ");
        }

        var first = marks.Count;
        foreach (var thing in filled)
        {
            InSquare(thing, BoxOf(all, thing.Slot!.Value), thing.IsBeside ? "box " : string.Empty);
        }

        // Words that go in under the question are left out, and those clear of it stay: a square in sight does not look empty.
        for (var i = marks.Count - 1; i >= first; i--)
        {
            if (IsUnder(all, marks[i].Box))
            {
                marks.RemoveAt(i);
            }
        }

        if (throws is not null && all.Throw is not null)
        {
            Throwing(throws, BoxOf(all, Spots.Throw));
        }

        // Round a square that the question lies on a part of, the corners would be loose pieces beside it.
        if (filled.Find(t => t.Chosen) is { Slot: { } chosen } && !IsUnder(all, BoxOf(all, chosen)))
        {
            CornersOf("corner ", BoxOf(all, chosen));
        }

        var under = all.Under;
        if (line is not null)
        {
            ThingRow(line, "chosen", "key", new Vector2(at.X, under), width, GuiText.Title);
        }

        // The question stands elsewhere, and what is under the row does not move for it.
        under += line is null && asks is null && howMany is null ? 0 : RowHigh;

        CardGivesWay(under, at.X + width);

        // In a window so low that they would stand on a countdown under the bag they are left out: that matters more.
        var lines = bag[0].Why is null ? sizes.KeyHeight(GuiText.RestingKey) : 2 * sizes.LineOf(GuiText.Small);
        if (throws is null && under + sizes.KeyGap + lines <= room.Bottom + sizes.ThingGap - sizes.SmallGap)
        {
            var before = marks.Count;
            Reasons(bag[0].Why, alt, new Vector2(at.X, under), width);
            places = all with { WordsEnd = marks.Count == before ? null : marks.Skip(before).Max(m => m.Box.End.Y) };
        }

        if (asks is not null)
        {
            Question(asks, bag, all.Asks!);
        }

        if (howMany is not null)
        {
            HowMany(howMany, bag, all.Splits!);
        }
    }

    // The question's place: as wide as the widest of what is in it, and as high as that is.
    private BagPlaces Asking(BagPlaces all, BagRoom room, List<GuiItem> bag, GuiItem asks)
    {
        float WidthOf(int button) => KeyWidth(bag.Find(t => t.Slot == button)!.Title, GuiText.Key);
        var buttons = new BagButtons(WidthOf(Spots.Confirm), WidthOf(Spots.Decline), sizes.KeyHeight(GuiText.Key));
        var widest = new[] { Width(asks.Title, GuiText.Title), FactsWidth(asks.Facts, GuiText.Small), buttons.Confirm + sizes.ThingGap + buttons.Decline }.Max();
        var high = sizes.LineOf(GuiText.Title) + sizes.LineOf(GuiText.Small) + sizes.KeyGap + buttons.High + (2 * sizes.ThingGap);
        return all.Asking(room, widest + (2 * sizes.ThingGap), high, sizes.ThingGap, buttons, sizes.ThingGap);
    }

    // What is asked, what is lost by it, and the two buttons, on a ground of their own over the squares.
    private void Question(GuiItem asks, List<GuiItem> bag, BagAsks at)
    {
        var before = marks.Count;
        OverTheSquares(asks, bag, at.Box, (Spots.Confirm, at.Confirm), (Spots.Decline, at.Decline));
        ToTheTop(before);
    }

    // As wide as its slider wants, or as what else is in it does with the longest words and numbers there are: what is typed moves nothing under the pointer.
    private BagPlaces Splitting(BagPlaces all, BagRoom room, List<GuiItem> bag, GuiItem asks)
    {
        float WidthOf(int button) => KeyWidth(bag.Find(t => t.Slot == button)!.Title, GuiText.Key);
        var buttons = new BagButtons(WidthOf(Spots.Ok), WidthOf(Spots.Cancel), sizes.KeyHeight(GuiText.Key));
        var widest = new[] { sizes.SplitWidth, Width(GuiWords.HowManyAsks, GuiText.Title), FactsWidth([asks.Facts[0], GuiWords.WithoutThis(88_800)], GuiText.Small), buttons.Confirm + sizes.ThingGap + buttons.Decline }.Max();
        var number = "0123456789".Max(d => Width(new string(d, GuiStyle.MostDigits), GuiText.Key)) + (2 * sizes.PartGap);
        var high = sizes.LineOf(GuiText.Title) + sizes.LineOf(GuiText.Small) + sizes.KeyGap + sizes.ThingGap + (2 * (buttons.High + sizes.ThingGap));
        return all.Splitting(room, Math.Min(widest + (2 * sizes.ThingGap), all.Right - room.Left - room.Line), high, sizes.ThingGap, buttons, number, sizes.ThingGap);
    }

    // How many, of what, what the bag weighs then, the slider with its number, and the two buttons, on the question's ground.
    private void HowMany(GuiItem asks, List<GuiItem> bag, BagSplit at)
    {
        var before = marks.Count;
        OverTheSquares(asks, bag, at.Box, (Spots.Ok, at.Ok), (Spots.Cancel, at.Cancel));

        // One bar that fills, as wide as the pointer has it and lower than the hand does.
        var says = bag.Find(t => t.Slot == Spots.Slider)!;
        var slider = BoxOf(at.Slider);
        var bar = new Rect2(slider.Position.X, MathF.Round(slider.GetCenter().Y - (sizes.BlockGap / 2)), slider.Size.X, sizes.BlockGap);
        var filled = says.Title.Length == 0 ? 0 : MathF.Round(Math.Max(sizes.Hairline, (says.Progress ?? 0) * bar.Size.X));
        marks.Add(new LineMark(GuiPart.Bag, "slider", bar with { Size = new Vector2(filled, bar.Size.Y) }, GuiTone.White));
        marks.Add(new LineMark(GuiPart.Bag, "slider left", new Rect2(bar.Position.X + filled, bar.Position.Y, bar.Size.X - filled, bar.Size.Y), GuiTone.Unreached));

        // The number in its frame, with a line under its last digit, or where the first will stand: here one types.
        var number = BoxOf(at.Number);
        Frame("number ", number);
        var (wide, last) = (Width(says.Title, GuiText.Key), Width(says.Title.Length == 0 ? "0" : $"{says.Title[^1]}", GuiText.Key));
        var ends = number.GetCenter().X + ((says.Title.Length == 0 ? last : wide) / 2);
        Words(GuiPart.Bag, "number", says.Title, number.GetCenter().X - (wide / 2), number.GetCenter().Y, GuiText.Key);
        marks.Add(new LineMark(GuiPart.Bag, "number line", new Rect2(MathF.Round(ends - last), number.End.Y - (2 * sizes.Hairline) - sizes.KeyLine, last, sizes.KeyLine), GuiTone.White));
        ToTheTop(before);
    }

    // What the question and the window that asks how many have alike: a ground of their own over the squares, what is asked with the fact under it, and two buttons.
    private void OverTheSquares(GuiItem asks, List<GuiItem> bag, BagLine at, params (int Spot, BagLine Line)[] buttons)
    {
        var box = BoxOf(at);
        marks.Add(new VeilMark(GuiPart.Bag, "asks ground", box));
        Frame("asks ", box);

        var (middle, y) = (box.GetCenter().X, box.Position.Y + sizes.ThingGap + (sizes.LineOf(GuiText.Title) / 2));
        Words(GuiPart.Bag, "asks", asks.Title, middle - (Width(asks.Title, GuiText.Title) / 2), y, GuiText.Title);
        y += (sizes.LineOf(GuiText.Title) + sizes.LineOf(GuiText.Small)) / 2;
        Facts(GuiPart.Bag, asks.Facts, middle - (FactsWidth(asks.Facts, GuiText.Small) / 2), y, "asks ", GuiText.Small, GuiTone.White);
        foreach (var (spot, line) in buttons)
        {
            // One that does nothing now is weak, and does not answer the pointer.
            var button = bag.Find(t => t.Slot == spot)!;
            Button(GuiPart.Bag, "button " + button.Title, button.Title, BoxOf(line).Position, pointsAt == spot && !button.Dim, button.Dim ? GuiTone.Dimmed : GuiTone.White);
        }
    }

    private void ToTheTop(int from)
    {
        for (var i = from; i < marks.Count; i++)
        {
            marks[i] = marks[i] with { OnTop = true };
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
        FactsInHeading(heading.Facts, "load ", at.X + indent + Width(heading.Title, GuiText.Heading), at.X + width, middle);
    }

    private void FactsInHeading(IReadOnlyList<string> facts, string name, float titleEnds, float right, float middle)
    {
        if (titleEnds + sizes.FactGap + FactsWidth(facts, GuiText.Small) <= right)
        {
            FactsToTheRight(facts, name, right, middle);
            return;
        }

        string[] each = [.. facts.SelectMany(f => f.Split(", "))];
        var line = sizes.LineOf(GuiText.Small);
        foreach (var (fact, i) in each.Select((f, i) => (f, i)))
        {
            Words(GuiPart.Bag, name + i, fact, right - Width(fact, GuiText.Small), middle + (line * (i - ((each.Length - 1) / 2f))), GuiText.Small);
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
    private void Throwing(GuiItem item, Rect2 box)
    {
        Frame("throw ", box);
        var isOn = pointsAt == Spots.Throw;
        var x = box.Position.X + sizes.KeyHeight(GuiText.Key) + sizes.KeyGap;
        Words(GuiPart.Bag, "throw", item.Title, x, box.GetCenter().Y, GuiText.Small, isOn ? GuiTone.White : GuiTone.Dimmed);
        if (isOn)
        {
            CornersOf("throw corner ", box with { Size = new Vector2(box.Size.X, box.Size.Y - sizes.Hairline) });
        }
    }

    private void Frame(string name, Rect2 box)
    {
        Hairline(name + "top", box.Position.X, box.Position.Y, box.Size.X + sizes.Hairline);
        Hairline(name + "bottom", box.Position.X, box.End.Y - sizes.Hairline, box.Size.X + sizes.Hairline);
        foreach (var side in new[] { box.Position.X, box.End.X })
        {
            marks.Add(new LineMark(
                GuiPart.Bag, name + (side > box.Position.X ? "right" : "left"), new Rect2(side, box.Position.Y + sizes.Hairline, sizes.Hairline, box.Size.Y - (2 * sizes.Hairline)), GuiTone.Unreached));
        }
    }

    private static bool IsUnder(BagPlaces all, Rect2 box) => (all.Asks?.Box ?? all.Splits?.Box) is { } over && BoxOf(over).Intersects(box);

    private static Rect2 BoxOf(BagLine line) => new(line.Left, line.Top, line.Width, line.High);

    private static Rect2 BoxOf(BagPlaces all, int spot)
    {
        var (left, top, right, bottom) = all.Of(spot);
        return new Rect2(left, top, right - left, bottom - top);
    }

    private void CornersOf(string name, Rect2 box) =>
        marks.AddRange(Corners(GuiPart.Bag, box with { Position = box.Position + (Vector2.One * sizes.Hairline / 2) }, Vector2.One * sizes.KeyGap, name));
}

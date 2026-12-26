using Gametest.Logic.Things;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>The open bag, or the locker's or the bank's rows in its place, at the top left.</summary>
internal sealed partial class GuiLayout
{
    // Each square of the open bag that can be pointed at, by its slot; none while no bag with anything in it is open.
    private readonly List<(int Slot, Rect2 Box)> squares = [];

    /// <summary>The place nearest to one that is inside the squares.</summary>
    /// <param name="squares">The squares, at least one.</param>
    /// <param name="at">The place.</param>
    public static Vector2 Inside(IReadOnlyList<(int Slot, Rect2 Box)> squares, Vector2 at)
    {
        var all = squares.Select(s => s.Box).Aggregate((a, b) => a.Merge(b));
        return at.Clamp(all.Position, all.End - Vector2.One);
    }

    // The heading, what lies there, and why.
    private void Bag(List<GuiItem> bag, float top, bool alt)
    {
        const GuiPart Part = GuiPart.Bag;

        // Under what is said at the top.
        var at = sizes.BagAt with { Y = MathF.Round(Math.Max(sizes.BagAt.Y, top)) };
        var width = Math.Min(bag[0].Key == "B" ? sizes.BagWidth : sizes.RowsWidth, sizes.Window.X - (2 * at.X));
        var keyHeight = sizes.KeyHeight(GuiText.Key);
        var indent = keyHeight + sizes.KeyGap;
        Key(Part, "close", bag[0].Key, at, GuiText.Key, GuiTone.White);
        Words(Part, "heading", bag[0].Title, at.X + indent, at.Y + (keyHeight / 2), GuiText.Heading);
        FactsToTheRight(bag[0].Facts, "load ", at.X + width, at.Y + (keyHeight / 2));

        var things = bag.Skip(1).ToList();
        var under = at with { Y = at.Y + keyHeight + sizes.KeyGap };
        var y = things.Exists(t => t.Slot is not null) ? Squares(bag[0], things, under, width) : Rows(things, under, width);
        if (bag[0].Why is { } why)
        {
            Paragraph(Part, why, at.X + indent, y + sizes.PartGap, width - indent);
        }
        else if (alt)
        {
            RestingAlt(Part, at.X + indent, y + sizes.KeyGap + (sizes.KeyHeight(GuiText.RestingKey) / 2));
        }
    }

    // A line for each thing, down to the card where it does not stand beside them. Where there is no room for all, three dots
    // under the keys say that it goes on.
    private float Rows(List<GuiItem> rows, Vector2 at, float width)
    {
        var under = cardBegins < at.X + width + sizes.ThingGap ? TopOf(GuiPart.Doing, sizes.Window.Y) - sizes.ThingGap : sizes.Window.Y;
        var bottom = Math.Min(under, sizes.Window.Y - sizes.BagAt.Y);
        var room = Math.Max(1, (int)((bottom - at.Y - (2 * sizes.LineOf(GuiText.Small))) / RowHigh));
        var y = at.Y;
        foreach (var (row, i) in rows.Take(room).Select((r, i) => (r, i)))
        {
            Hairline("line " + i, at.X, y, width);
            ThingRow(row, "thing " + i, "key " + row.Key, at with { Y = y }, width, row.Key.Length > 0 ? GuiText.Title : GuiText.QuietTitle);
            y += RowHigh;
        }

        Hairline("last line", at.X, y, width);
        if (room < rows.Count)
        {
            GoesOn(at.X, sizes.KeyHeight(GuiText.Key), y + (sizes.KeyGap / 2));
        }

        return y;
    }

    private float RowHigh => sizes.KeyHeight(GuiText.Key) + (2 * sizes.KeyGap);

    // A thing's key, its name and what there is to say of it.
    private void ThingRow(GuiItem thing, string name, string keyName, Vector2 at, float width, GuiText text)
    {
        var (keyHeight, middle) = (sizes.KeyHeight(GuiText.Key), at.Y + (RowHigh / 2));
        if (thing.Key.Length > 0)
        {
            Key(GuiPart.Bag, keyName, thing.Key, new Vector2(at.X, middle - (keyHeight / 2)), GuiText.Key, thing.Now ? GuiTone.Now : GuiTone.White);
        }

        Words(GuiPart.Bag, name, thing.Title, at.X + keyHeight + sizes.KeyGap, middle, text);
        FactsToTheRight(thing.Facts, name + " ", at.X + width, middle);
    }

    // The backpack: what it weighs, its squares in two rows, or in four where so many beside each other have no room, and under
    // them the chosen one's own line, which stands in no square. What the law would not let in has squares of its own after the last.
    private float Squares(GuiItem heading, List<GuiItem> things, Vector2 at, float width)
    {
        Weighs(heading, at, width);
        var filled = things.Where(t => t.Slot is not null).ToList();
        var count = Math.Max(Backpack.Slots, filled.Max(t => t.Slot!.Value) + 1);
        var inRow = Backpack.Slots / 2;
        inRow = inRow * sizes.SlotAtLeast <= width ? inRow : inRow / 2;
        var top = at.Y + sizes.Line + sizes.KeyGap;
        float Edge(int column) => at.X + MathF.Round(column * (width - sizes.Hairline) / inRow);
        for (var slot = 0; slot < count; slot++)
        {
            var (left, right) = (Edge(slot % inRow), Edge((slot % inRow) + 1));
            squares.Add((slot, new Rect2(left, top + (slot / inRow * sizes.SlotHigh), right - left, sizes.SlotHigh)));
        }

        var rows = (count + inRow - 1) / inRow;
        for (var row = 0; row <= rows; row++)
        {
            // As long as the row over it, since only the last can be shorter.
            var y = top + (row * sizes.SlotHigh);
            Hairline("row " + row, at.X, y, Edge(Math.Min(inRow, count - (Math.Max(0, row - 1) * inRow))) - at.X + sizes.Hairline);
            for (var column = 0; row < rows && column <= Math.Min(inRow, count - (row * inRow)); column++)
            {
                // Between the lines and not over them, where the two would be seen as a dot.
                var side = new Rect2(Edge(column), y + sizes.Hairline, sizes.Hairline, sizes.SlotHigh - sizes.Hairline);
                marks.Add(new LineMark(GuiPart.Bag, $"row {row} side {column}", side, GuiTone.Unreached));
            }
        }

        foreach (var thing in filled)
        {
            InSquare(thing, squares[thing.Slot!.Value].Box);
        }

        if (filled.Find(t => t.Chosen) is { Slot: { } chosen })
        {
            var box = squares[chosen].Box;
            Corners(GuiPart.Bag, box with { Position = box.Position + (Vector2.One * sizes.Hairline / 2) }, Vector2.One * sizes.KeyGap);
            Pointer(box);
        }

        var under = top + (rows * sizes.SlotHigh) + sizes.Hairline;
        if (things.Find(t => t.Slot is null) is not { } line)
        {
            return under;
        }

        ThingRow(line, "chosen", "key", at with { Y = under }, width, GuiText.Title);
        return under + RowHigh;
    }

    // How much of all that it holds: white as far as it would be without the chosen thing, and weaker from there on. A swap can
    // make it more, and then the weaker part is what comes.
    private void Weighs(GuiItem heading, Vector2 at, float width)
    {
        var now = heading.Progress ?? 0;
        var then = heading.Rest ?? now;
        var (stays, reaches) = (MathF.Round(width * Math.Min(now, then)), MathF.Round(width * Math.Max(now, then)));
        marks.Add(new LineMark(GuiPart.Bag, "weighs", new Rect2(at, stays, sizes.Line), GuiTone.White));
        marks.Add(new LineMark(GuiPart.Bag, "weighs the chosen", new Rect2(at.X + stays, at.Y, reaches - stays, sizes.Line), GuiTone.Light));
        Hairline("weighs no more", at.X + reaches, at.Y + ((sizes.Line - sizes.Hairline) / 2), width - reaches);
    }

    // The name from the top, a word to a line, and how many at the lower right.
    private void InSquare(GuiItem thing, Rect2 box)
    {
        var (name, line) = ($"slot {thing.Slot} ", sizes.LineOf(GuiText.Small));
        foreach (var (word, i) in thing.Title.Split(' ').Select((w, i) => (w, i)))
        {
            Words(GuiPart.Bag, name + "word " + i, word, box.Position.X + sizes.SmallGap, box.Position.Y + sizes.SmallGap + (line * (i + 0.5f)), GuiText.Small);
        }

        foreach (var many in thing.Facts)
        {
            Words(GuiPart.Bag, name + "many", many, box.End.X - sizes.SmallGap - Width(many, GuiText.Small), box.End.Y - sizes.SmallGap - (line / 2), GuiText.Small);
        }
    }

    // Where it was put, or on the chosen square, beside the name's second word and over the number. A dot goes along with it
    // while it holds something, and the corners stay where that lies.
    private void Pointer(Rect2 chosen)
    {
        var beside = new Vector2(chosen.End.X - (2 * sizes.Arrow.X) - (sizes.Arrow.X / 2), chosen.Position.Y + sizes.SmallGap + sizes.LineOf(GuiText.Small) + sizes.Hairline);
        var tip = (pointer is { } put ? Inside(squares, put) : beside).Round();
        var (foot, aside) = (tip + new Vector2(0, sizes.Arrow.Y), tip + (Vector2.One * sizes.Arrow.X));
        marks.Add(new ArrowMark(GuiPart.Bag, "pointer", Around(foot, tip, aside), GuiTone.White, foot, tip, aside));
        if (holds)
        {
            Dot(GuiPart.Bag, "held", aside.X + (sizes.Dot / 2), foot.Y, sizes.Dot, true);
        }
    }

    private void GoesOn(float x, float width, float middle)
    {
        var dot = MathF.Ceiling(sizes.Dot / 2);
        for (var i = -1; i <= 1; i++)
        {
            Dot(GuiPart.Bag, $"after {i}", MathF.Round(x + (width / 2)) + (i * 2 * dot), middle, dot, true);
        }
    }

    private void Hairline(string name, float x, float y, float width) =>
        marks.Add(new LineMark(GuiPart.Bag, name, new Rect2(x, MathF.Round(y), width, sizes.Hairline), GuiTone.Unreached));

    private void FactsToTheRight(IReadOnlyList<string> facts, string name, float right, float middle) =>
        Facts(GuiPart.Bag, facts, right - FactsWidth(facts, GuiText.Small), middle, name, GuiText.Small, GuiTone.Dimmed);
}

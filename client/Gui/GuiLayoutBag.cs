using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>The open bag, or the locker's or the bank's rows in its place, at the top left.</summary>
internal sealed partial class GuiLayout
{
    // The heading, what lies there, and why.
    private void Bag(List<GuiItem> bag, float top, bool alt)
    {
        // Under what is said at the top.
        var at = sizes.BagAt with { Y = MathF.Round(Math.Max(sizes.BagAt.Y, top)) };
        var width = Math.Min(bag[0].Key == "B" ? sizes.BagWidth : sizes.RowsWidth, sizes.Window.X - (2 * at.X));
        if (bag.Exists(t => t.IsBeside || t.Slot is not null))
        {
            Holders(bag, at, width, alt);
            return;
        }

        Heading(bag[0], at, width);
        var y = Rows([.. bag.Skip(1)], at with { Y = at.Y + sizes.KeyHeight(GuiText.Key) + sizes.KeyGap }, width);
        Reasons(bag[0].Why, alt, at with { Y = y }, width);
    }

    // Why it is so, or that Alt says it, under all of it.
    private void Reasons(string? why, bool alt, Vector2 at, float width)
    {
        var indent = sizes.KeyHeight(GuiText.Key) + sizes.KeyGap;
        if (why is not null)
        {
            Paragraph(GuiPart.Bag, why, at.X + indent, at.Y + sizes.PartGap, width - indent);
        }
        else if (alt)
        {
            RestingAlt(GuiPart.Bag, at.X + indent, at.Y + sizes.KeyGap + (sizes.KeyHeight(GuiText.RestingKey) / 2));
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
    private void InSquare(GuiItem thing, Rect2 box, string side)
    {
        var (name, line) = ($"{side}slot {thing.Slot} ", sizes.LineOf(GuiText.Small));
        foreach (var (word, i) in thing.Title.Split(' ').Select((w, i) => (w, i)))
        {
            Words(GuiPart.Bag, name + "word " + i, word, box.Position.X + sizes.SmallGap, box.Position.Y + sizes.SmallGap + (line * (i + 0.5f)), GuiText.Small);
        }

        foreach (var many in thing.Facts)
        {
            Words(GuiPart.Bag, name + "many", many, box.End.X - sizes.SmallGap - Width(many, GuiText.Small), box.End.Y - sizes.SmallGap - (line / 2), GuiText.Small);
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

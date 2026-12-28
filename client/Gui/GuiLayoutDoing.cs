using System.Globalization;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The card and the countdown, beside the player's own figure. A card is the key beside what it does, and under it what
/// that costs; a countdown is the danger with its seconds, why it comes, and then the key that ends it.
/// </summary>
internal sealed partial class GuiLayout
{
    private void Doing(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Doing;
        var urgent = item.Kind == GuiKind.Countdown;
        var act = urgent ? item.Action : item.Title;
        var indent = Math.Max(sizes.KeyHeight(GuiText.Key), item.Key.Length > 0 ? KeyWidth(item.Key, GuiText.Key) : 0) + sizes.KeyGap;
        var atEnd = alt ? sizes.ThingGap + RestingAltWidth() : 0;
        var needs = indent + Width(act, urgent ? GuiText.WayOut : GuiText.Title);
        needs = urgent ? Math.Max(needs, Width(item.Title, GuiText.Danger) + sizes.ThingGap + Width(item.Reach, GuiText.Name) + atEnd) : needs + atEnd;

        var end = sizes.Window.X - sizes.EdgeX;
        var width = Math.Max(sizes.CardWidth, needs);
        var x = DoingBegins(item, end - width);
        var top = item.OverOneWhoLies ? sizes.CardTopOverOneWhoLies : sizes.CardTop;
        var y = top;
        if (urgent)
        {
            y = Danger(item, x, y, width - atEnd, end);
        }

        if (act.Length > 0)
        {
            Act(item, act, new Vector2(x, y), indent);
            y += sizes.KeyHeight(GuiText.Key);
        }

        if (alt)
        {
            var (after, line) = urgent ? (x + width - atEnd, sizes.LineOf(GuiText.Danger)) : (x + indent + Width(act, GuiText.Title), sizes.KeyHeight(GuiText.Key));
            RestingAlt(Part, after + sizes.ThingGap, top + (line / 2));
        }

        y = urgent ? Aside(item, x + indent, y) : Costs(item, new Vector2(x, y), width, end, indent);

        if (item.Why is { } why)
        {
            var from = act.Length > 0 ? x + indent : x;
            Paragraph(Part, why, from, y + sizes.PartGap, Math.Min(Math.Max(width - indent, sizes.WhyWidth), end - from));
        }
    }

    // The card over the countdown, where both are to be seen: the countdown stands where it always does. Its marks have names of
    // their own, since both are of the same part.
    private void Over(GuiItem card)
    {
        var (count, begins, roof) = (marks.Count, cardBegins, TopOf(GuiPart.Doing, sizes.CardTop));
        keySays = card.KeySays;
        Doing(card, false);
        cardBegins = Math.Min(begins, cardBegins);
        var up = MathF.Ceiling(marks.Skip(count).Max(m => m.Box.End.Y) + sizes.ThingGap - roof);
        for (var i = count; i < marks.Count; i++)
        {
            marks[i] = marks[i] with { Name = "over " + marks[i].Name, Box = marks[i].Box with { Position = marks[i].Box.Position - new Vector2(0, up) } };
        }
    }

    // It always begins in the same place, so that the key is found there, with Alt held too. Only a title that is too long can
    // move it. With the camera over the left shoulder it stands on the figure's other side: the figure has no room beside it
    // at the right when a wall presses the camera close. The word before the key is never outside.
    private float DoingBegins(GuiItem item, float atMost)
    {
        var before = item.Key.Length > 0 && keySays.Length > 0 ? Width(keySays, GuiText.Name) + sizes.PartGap : 0;
        var x = Math.Max(sizes.EdgeX + before, Math.Min(figureIsRight ? sizes.CardLeftOfFigure : sizes.CardLeft, atMost));
        cardBegins = x - before;
        return x;
    }

    // The danger with its seconds and how far off it is heard; the time that is left, a block for each part of it; and why
    // it comes. Gives where the way out stands.
    private float Danger(GuiItem item, float x, float y, float width, float end)
    {
        const GuiPart Part = GuiPart.Doing;
        var line = sizes.LineOf(GuiText.Danger);
        Words(Part, "danger", item.Title, x, y + (line / 2), GuiText.Danger);
        Words(Part, "reach", item.Reach, x + width - Width(item.Reach, GuiText.Name), y + (line / 2), GuiText.Name);
        y += line + sizes.SmallGap;
        if (item.Progress is { } left)
        {
            Blocks(Part, new Rect2(x, y, width, sizes.UrgentLine), left);
            y += sizes.UrgentLine + sizes.SmallGap;
        }

        return FactRows(item, x, y, end) + sizes.SmallGap;
    }

    private void Act(GuiItem item, string act, Vector2 at, float indent)
    {
        const GuiPart Part = GuiPart.Doing;
        var middle = at.Y + (sizes.KeyHeight(GuiText.Key) / 2);
        if (item.Key.Length > 0)
        {
            Key(Part, "key", item.Key, at, GuiText.Key, item.Now ? GuiTone.Now : GuiTone.White);
        }

        // Before the key, as it is read; the key itself does not move.
        Words(Part, "hold", keySays, at.X - sizes.PartGap - Width(keySays, GuiText.Name), middle, GuiText.Name);

        Words(Part, "title", act, at.X + indent, middle, item.Kind == GuiKind.Countdown ? GuiText.WayOut : GuiText.Title);
    }

    // What it costs, then the way chosen with the wheel that changes it, and how far it has come.
    private float Costs(GuiItem item, Vector2 at, float width, float end, float indent)
    {
        const GuiPart Part = GuiPart.Doing;
        var y = FactRows(item, at.X + indent, at.Y, end);
        y = Aside(item, at.X + indent, y);
        if (item.Progress is { } progress)
        {
            y += sizes.PartGap;
            Progress(Part, new Rect2(at.X, y, width, sizes.Line), progress);
            y += sizes.Line;
        }

        return y;
    }

    private float Aside(GuiItem item, float x, float y)
    {
        if (item.Aside.Length == 0)
        {
            return y;
        }

        var line = sizes.LineOf(GuiText.Small);
        Sentence(GuiPart.Doing, "aside", item.AsideKey.Length > 0 ? $"[{item.AsideKey}] {item.Aside}" : item.Aside, x, y + (line / 2));
        return y + line;
    }

    private float FactRows(GuiItem item, float x, float y, float end)
    {
        var rows = InRows(item.Facts, end - x);
        for (var i = 0; i < rows.Count; i++)
        {
            Facts(GuiPart.Doing, rows[i], x, y + (sizes.LineOf(GuiText.Name) / 2), i == 0 ? string.Empty : "more ");
            y += sizes.LineOf(GuiText.Name);
        }

        return y;
    }

    // The time that is left in blocks that go one by one, so that it does not look like the line of how far one has come.
    private void Blocks(GuiPart part, Rect2 box, float share)
    {
        var step = (box.Size.X + sizes.BlockGap) / GuiStyle.Blocks;
        for (var i = 0; i < GuiStyle.Blocks; i++)
        {
            var from = MathF.Round(box.Position.X + (i * step));
            var to = MathF.Round(box.Position.X + ((i + 1) * step) - sizes.BlockGap);
            marks.Add(new LineMark(
                part,
                "block " + i.ToString(CultureInfo.InvariantCulture),
                new Rect2(from, box.Position.Y, to - from, box.Size.Y),
                i < (share * GuiStyle.Blocks) - GuiStyle.LeastBlock ? GuiTone.White : GuiTone.Unreached)
            {
                Shadow = GuiStyle.ShadowOfMarks,
            });
        }
    }
}

using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The places of what is said: who notices the player and what the game says for a moment, at the top in the middle; the
/// player's own state at the bottom left, or over the card where that leaves no room beside it; and the job's steps over
/// that.
/// </summary>
internal sealed partial class GuiLayout
{
    // Whether the left has room beside the card, with the word before its key.
    private bool HasRoomBesideCard => sizes.EdgeX + sizes.NarrowWidth + sizes.PartGap <= cardBegins;

    // Where the left ends: at the bottom, or over the card.
    private float LeftEnds => HasRoomBesideCard ? sizes.Window.Y - sizes.EdgeY : TopOf(GuiPart.Doing, sizes.CardTop) - sizes.ThingGap;

    // What it is, its facts with an arrow when it comes from a side, and what to do; gives where the next can begin.
    private float Says(GuiPart part, GuiItem item, float y, bool alt, string name)
    {
        var (title, titleWidth) = (sizes.LineOf(GuiText.Title), Width(item.Title, GuiText.Title));
        float CentreOf(float wide) => MathF.Round((sizes.Window.X - wide) / 2);
        Words(part, name + "title", item.Title, CentreOf(titleWidth), y + (title / 2), GuiText.Title);
        if (alt)
        {
            RestingAlt(part, CentreOf(titleWidth) + titleWidth + sizes.ThingGap, y + (title / 2));
        }

        y += title;
        if (item.Facts.Count > 0)
        {
            var middle = y + (sizes.LineOf(GuiText.Name) / 2);
            var arrow = item.Side is null ? 0 : sizes.Arrow.X + sizes.PartGap;
            var x = CentreOf(FactsWidth(item.Facts) + arrow);
            if (item.Side is { } side)
            {
                Arrow(part, side, side == GuiSide.Right ? x + FactsWidth(item.Facts) + sizes.PartGap : x, middle);
            }

            Facts(part, item.Facts, item.Side == GuiSide.Right ? x : x + arrow, middle, name);
            y += sizes.LineOf(GuiText.Name);
        }

        foreach (var (line, i) in Lines(item.Why))
        {
            Sentence(part, name + Why(i), line, CentreOf(LineWidth(line)), y + (sizes.LineOf(GuiText.Small) / 2));
            y += sizes.LineOf(GuiText.Small);
        }

        return y + sizes.PartGap;
    }

    // From where, beside the words that say it: after them when it is to the right, else before them.
    private void Arrow(GuiPart part, GuiSide side, float x, float y)
    {
        var middle = new Vector2(x + (sizes.Arrow.X / 2), MathF.Round(y));
        var ahead = side switch
        {
            GuiSide.Right => Vector2.Right,
            GuiSide.Left => Vector2.Left,
            GuiSide.Ahead => Vector2.Up,
            _ => Vector2.Down,
        };
        var (tip, foot) = (ahead * sizes.Arrow.X / 2, new Vector2(ahead.Y, ahead.X) * sizes.Arrow.Y / 2);
        var (from, point, to) = (middle - tip - foot, middle + tip, middle - tip + foot);
        marks.Add(new ArrowMark(part, "arrow", Around(from, point, to), GuiTone.White, from, point, to) { Shadow = GuiStyle.ShadowOfMarks });
    }

    // From the bottom up: the first stands lowest, so that it does not move when others come.
    private void Self(List<GuiItem> self)
    {
        const GuiPart Part = GuiPart.Self;
        var y = LeftEnds;
        foreach (var (item, i) in self.Select((s, i) => (s, i)))
        {
            var (name, row, why) = ("self " + i, sizes.LineOf(GuiText.Name), Lines(item.Why).ToList());
            y -= row + (item.Progress is null ? 0 : sizes.Line) + (why.Count * sizes.LineOf(GuiText.Small));
            var middle = y + (row / 2);
            if (item.Key.Length > 0)
            {
                // What the key has chosen now, after what it does.
                var line = $"[{item.Key}] {item.Title}";
                Sentence(Part, name, line, sizes.EdgeX, middle);
                Facts(Part, item.Facts, sizes.EdgeX + LineWidth(line) + sizes.WordGap, middle, name + " ", GuiText.Small);
            }
            else
            {
                Words(Part, name, item.Title, sizes.EdgeX, middle, GuiText.Name);
                Facts(Part, item.Facts, sizes.EdgeX + Width(item.Title, GuiText.Name) + sizes.WordGap, middle, name + " ", GuiText.Small, GuiTone.Dimmed);
            }

            if (item.Progress is { } left)
            {
                Progress(Part, new Rect2(sizes.EdgeX, y + row, sizes.SelfLine, sizes.Line), left, item.Pale, item.PaleNow);
            }

            foreach (var (line, at) in why)
            {
                Sentence(Part, $"{name} {Why(at)}", line, sizes.EdgeX, y + row + sizes.Line + (sizes.LineOf(GuiText.Small) * (at + 0.5f)));
            }

            y -= sizes.PartGap;
        }
    }

    // A line for each step, with who does it at its right, and then how two share them.
    private void Steps(List<GuiItem> steps)
    {
        if (steps.Count == 0)
        {
            return;
        }

        const GuiPart Part = GuiPart.Steps;
        var row = sizes.LineOf(GuiText.Name);
        var why = Lines(steps.Select(s => s.Why).FirstOrDefault(w => w is not null)).ToList();
        var height = (steps.Count * row) + (why.Count == 0 ? 0 : sizes.PartGap + (why.Count * sizes.LineOf(GuiText.Small)));
        var y = MathF.Floor(Math.Min(LeftEnds, TopOf(GuiPart.Self, sizes.Window.Y) - sizes.ThingGap) - height);
        var column = sizes.EdgeX + steps.Where(s => s.Facts.Count > 0).Select(s => Width(s.Title, GuiText.Name)).DefaultIfEmpty(0).Max() + sizes.WordGap;
        foreach (var (step, i) in steps.Select((s, i) => (s, i)))
        {
            var (name, middle) = ("step " + i, y + (row / 2));
            if (step.Key.Length > 0)
            {
                Sentence(Part, name, $"[{step.Key}] {step.Title}", sizes.EdgeX, middle);
            }
            else
            {
                // What is done matters less, and says so in a word too.
                var done = step.Progress is not null;
                Words(Part, name, step.Title, sizes.EdgeX, middle, done ? GuiText.QuietName : GuiText.Name, done ? GuiTone.Dimmed : GuiTone.White);
                Facts(Part, step.Facts, column, middle, name + " ", GuiText.Small, GuiTone.Dimmed);
            }

            y += row;
        }

        foreach (var (line, i) in why)
        {
            Sentence(Part, Why(i), line, sizes.EdgeX, y + sizes.PartGap + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }
    }
}

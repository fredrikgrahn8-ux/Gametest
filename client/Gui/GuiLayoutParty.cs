using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The places of what the match adds: what the game says for a moment at the top in the middle, the player's own state
/// at the bottom left, and the job's steps over it, or over the card in a window too narrow to have them beside it.
/// </summary>
internal sealed partial class GuiLayout
{
    // Whether the steps have room at the left of the card, with the word before its key.
    private bool StepsBesideCard =>
        sizes.EdgeX + sizes.NarrowWidth + sizes.PartGap <= ((sizes.Window.X - sizes.CardWidth) / 2) - sizes.PartGap - Width(Hold, GuiText.Name);

    // What it is, its facts, and what to do; gives where the next can begin.
    private float Word(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Word;
        var (title, titleWidth) = (sizes.LineOf(GuiText.Title), Width(item.Title, GuiText.Title));
        float CentreOf(float wide) => MathF.Round((sizes.Window.X - wide) / 2);
        var y = sizes.EdgeY;
        Words(Part, "title", item.Title, CentreOf(titleWidth), y + (title / 2), GuiText.Title);
        if (alt)
        {
            RestingAlt(Part, CentreOf(titleWidth) + titleWidth + sizes.ThingGap, y + (title / 2));
        }

        y += title;
        if (item.Facts.Count > 0)
        {
            Facts(Part, item.Facts, CentreOf(FactsWidth(item.Facts)), y + (sizes.LineOf(GuiText.Name) / 2));
            y += sizes.LineOf(GuiText.Name);
        }

        foreach (var (line, i) in Lines(item.Why))
        {
            Sentence(Part, Why(i), line, CentreOf(LineWidth(line)), y + (sizes.LineOf(GuiText.Small) / 2));
            y += sizes.LineOf(GuiText.Small);
        }

        return y + sizes.PartGap;
    }

    // From the bottom up: the first stands lowest, so that it does not move when others come.
    private void Self(List<GuiItem> self)
    {
        const GuiPart Part = GuiPart.Self;
        var y = sizes.Window.Y - sizes.EdgeY;
        foreach (var (item, i) in self.Select((s, i) => (s, i)))
        {
            var (name, row, why) = ("self " + i, sizes.LineOf(GuiText.Name), Lines(item.Why).ToList());
            y -= row + (item.Progress is null ? 0 : sizes.Line) + (why.Count * sizes.LineOf(GuiText.Small));
            var middle = y + (row / 2);
            if (item.Key.Length > 0)
            {
                Sentence(Part, name, $"[{item.Key}] {item.Title}", sizes.EdgeX, middle);
            }
            else
            {
                Words(Part, name, item.Title, sizes.EdgeX, middle, GuiText.Name);
                Facts(Part, item.Facts, sizes.EdgeX + Width(item.Title, GuiText.Name) + sizes.WordGap, middle, name + " ", GuiText.Small, GuiTone.Dimmed);
            }

            if (item.Progress is { } left)
            {
                Progress(Part, new Rect2(sizes.EdgeX, y + row, sizes.SelfLine, sizes.Line), left);
            }

            foreach (var (line, at) in why)
            {
                Sentence(Part, $"{name} {Why(at)}", line, sizes.EdgeX, y + row + sizes.Line + (sizes.LineOf(GuiText.Small) * (at + 0.5f)));
            }

            y -= sizes.PartGap;
        }
    }

    // A line for each step, with who does it at its right, and then how two share them.
    private void Steps(List<GuiItem> steps, GuiItem? alone)
    {
        if (steps.Count == 0)
        {
            return;
        }

        const GuiPart Part = GuiPart.Steps;
        var row = sizes.LineOf(GuiText.Name);
        var why = Lines(steps.Select(s => s.Why).FirstOrDefault(w => w is not null)).ToList();
        var height = (steps.Count * row) + (why.Count == 0 ? 0 : sizes.PartGap + (why.Count * sizes.LineOf(GuiText.Small)));
        var self = marks.Where(m => m.Part == GuiPart.Self).Select(m => m.Box.Position.Y - sizes.ThingGap).Append(sizes.Window.Y - sizes.EdgeY).Min();
        var y = (StepsBesideCard ? self : sizes.CardTop - sizes.ThingGap) - height;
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

            if (step == alone)
            {
                RestingAlt(Part, sizes.EdgeX + Width(step.Title, GuiText.Name) + sizes.ThingGap, middle);
            }

            y += row;
        }

        foreach (var (line, i) in why)
        {
            Sentence(Part, Why(i), line, sizes.EdgeX, y + sizes.PartGap + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }
    }
}

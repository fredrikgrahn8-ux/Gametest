using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Puts the items in their places: doing at the bottom in the middle, abilities at the bottom right, danger at the edge
/// it comes from, the lock at the target, the bag at the top left. All sizes are the style's.
/// </summary>
internal sealed partial class GuiLayout
{
    private const string Alt = "Alt";
    private const string Hold = "hold";

    private readonly List<GuiMark> marks = [];
    private readonly GuiSizes sizes;
    private readonly Rect2 target;

    private GuiLayout(Vector2 window, Rect2 target)
    {
        sizes = new GuiSizes(window);
        this.target = target;
    }

    /// <summary>The marks for the items.</summary>
    /// <param name="items">What to show.</param>
    /// <param name="window">The view's size.</param>
    /// <param name="target">Where the target is seen, in the view's pixels.</param>
    public static IReadOnlyList<GuiMark> Of(IReadOnlyList<GuiItem> items, Vector2 window, Rect2 target)
    {
        var layout = new GuiLayout(window, target);
        layout.Place(items);
        return layout.marks;
    }

    private void Place(IReadOnlyList<GuiItem> items)
    {
        var doing = items.FirstOrDefault(i => i.Kind is GuiKind.Card or GuiKind.Countdown);
        var notice = items.FirstOrDefault(i => i.Kind == GuiKind.Notice);
        var marked = items.FirstOrDefault(i => i.Kind == GuiKind.Target);
        var row = items.Where(i => i.Kind == GuiKind.Ability).ToList();
        var dots = items.FirstOrDefault(i => i.Kind == GuiKind.Dots);
        var bag = items.Where(i => i.Kind == GuiKind.Bag).ToList();
        var word = items.FirstOrDefault(i => i.Kind == GuiKind.Word);

        // One mark says that Alt brings out more, however many items keep words back: at the abilities as soon as there
        // are any, so that it is always found in the same place, else at the first item.
        var atAbilities = dots is not null || row.Any(i => i.HasMore);
        var alone = atAbilities ? null : items.FirstOrDefault(i => i.HasMore && i.Kind != GuiKind.Self);

        // The unfolded abilities keep everything else to their left or over them.
        var free = sizes.Window.X;
        if (dots is not null)
        {
            Dots(dots);
        }
        else if (row.Any(i => i.Why is not null))
        {
            free = Unfolded(row);
        }
        else if (row.Count > 0)
        {
            Row(row);
        }

        if (doing is not null)
        {
            Doing(doing, free, doing == alone);
        }

        if (marked is not null)
        {
            Target(marked, marked == alone);
        }

        if (bag.Count > 0)
        {
            // The list ends above the card, and leaves room under it for a notice from its own side.
            var bottom = doing is null ? sizes.Window.Y - sizes.BagAt.Y : sizes.CardTop - sizes.ThingGap;
            Bag(bag, notice?.Place == GuiPlace.LeftEdge ? bottom - Height(notice) - sizes.ThingGap : bottom, bag[0] == alone);
        }

        Self([.. items.Where(i => i.Kind == GuiKind.Self)]);
        Steps([.. items.Where(i => i.Kind == GuiKind.Steps)], alone);
        var top = sizes.EdgeY;
        if (word is not null)
        {
            top = Word(word, word == alone);
        }

        if (notice is { Place: GuiPlace.LeftEdge or GuiPlace.RightEdge })
        {
            NoticeAtSide(notice, notice == alone);
        }
        else if (notice is not null)
        {
            NoticeInMiddle(notice, free, top, notice == alone);
        }
    }

    // The key, what it does, and how far it has come; then what it costs; then why. A countdown is the same and larger.
    private void Doing(GuiItem item, float free, bool alt)
    {
        const GuiPart Part = GuiPart.Doing;
        var urgent = item.Kind == GuiKind.Countdown;
        var (keyText, titleText) = urgent ? (GuiText.UrgentKey, GuiText.Heading) : (GuiText.Key, GuiText.Title);
        var keyHeight = sizes.KeyHeight(keyText);
        var indent = keyHeight + sizes.KeyGap;

        // A countdown whose time is not known has only facts.
        var left = urgent && item is { Progress: not null, Facts.Count: > 0 } ? item.Facts[0] : null;
        var facts = left is null ? item.Facts : [.. item.Facts.Skip(1)];
        var titleWidth = Width(item.Title, titleText);
        var titleNeeds = titleWidth + (left is null ? 0 : sizes.ThingGap + Width(left, titleText));

        // A card of the usual width stands in the middle, and a longer one begins in the same place, so that the key is
        // always found there, with Alt held too: facts that would reach the unfolded abilities take another line. Only a
        // title that is too long, or a narrow window, can move it.
        var end = Math.Min(free - sizes.ThingGap, sizes.Window.X - sizes.EdgeX);
        var x = MathF.Round((sizes.Window.X - sizes.CardWidth) / 2);
        x = Math.Max(sizes.EdgeX, Math.Min(x, end - Math.Max(sizes.CardWidth, indent + titleNeeds)));
        var rows = InRows(facts, end - x - indent);
        var factsWidth = rows.Select(r => FactsWidth(r)).DefaultIfEmpty(0).Max();
        var width = Math.Max(sizes.CardWidth, indent + Math.Max(titleNeeds, factsWidth));
        var y = sizes.CardTop;
        var middle = y + (keyHeight / 2);
        if (item.Key.Length > 0)
        {
            Key(Part, "key", item.Key, new Vector2(x, y), keyText, item.Now ? GuiTone.Now : GuiTone.White);
        }

        if (item.Hold)
        {
            // Before the key, as it is read; the key itself does not move.
            Words(Part, "hold", Hold, x - sizes.PartGap - Width(Hold, GuiText.Name), middle, GuiText.Name);
        }

        Words(Part, "title", item.Title, x + indent, middle, titleText);
        if (left is not null)
        {
            Words(Part, "left", left, x + width - Width(left, titleText), middle, titleText);
        }

        if (alt)
        {
            RestingAlt(Part, sizes.ThingGap + (left is null ? x + indent + Math.Max(titleWidth, factsWidth) : x + width), middle);
        }

        y += keyHeight;
        for (var i = 0; i < rows.Count; i++)
        {
            Facts(Part, rows[i], x + indent, y + (sizes.LineOf(GuiText.Name) / 2), i == 0 ? string.Empty : "more ");
            y += sizes.LineOf(GuiText.Name);
        }

        if (item.Progress is { } progress)
        {
            y += sizes.PartGap;
            var line = urgent ? sizes.UrgentLine : sizes.Line;
            Progress(Part, new Rect2(x, y, width, line), progress);
            y += line;
        }

        if (item.Why is { } why)
        {
            Paragraph(Part, why, x + indent, y + sizes.PartGap, Math.Min(Math.Max(width - indent, sizes.WhyWidth), end - x - indent));
        }
    }

    private float Height(GuiItem notice) => sizes.LineOf(GuiText.Title)
        + (notice.Facts.Count == 0 ? 0 : sizes.LineOf(GuiText.Name))
        + (notice.Why is { } words ? sizes.LineOf(GuiText.Small) * Wrapped(words, sizes.NarrowWidth).Count : 0);

    // Who, then from where with the arrow at its outer end, then what helps; all of it inside the margin.
    private void NoticeAtSide(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Notice;
        var right = item.Place == GuiPlace.RightEdge;
        var title = sizes.LineOf(GuiText.Title);
        var height = Height(item);

        // Over the unfolded abilities or the steps, and under the bag when that is on its side.
        var others = marks.Where(m => right ? m.Part is GuiPart.Abilities && m is KeyMark { Name: not "alt" } : m.Part is GuiPart.Steps).Select(m => m.Box.Position.Y).ToList();
        var y = others.Count == 0 ? sizes.NoticeTop : Math.Min(sizes.NoticeTop, others.Min() - sizes.ThingGap - height);
        y = right ? y : marks.Where(m => m.Part is GuiPart.Bag).Select(m => m.Box.End.Y + sizes.ThingGap).Append(y).Max();

        var edge = right ? sizes.Window.X - sizes.EdgeX : sizes.EdgeX;
        float At(float wide) => right ? edge - wide : edge;
        Words(Part, "title", item.Title, At(Width(item.Title, GuiText.Title)), y + (title / 2), GuiText.Title);
        y += title;
        y += From(item, At(FromWidth(item)), y);
        foreach (var (line, i) in Lines(item.Why))
        {
            Sentence(Part, Why(i), line, At(LineWidth(line)), y + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }

        if (alt)
        {
            RestingAlt(Part, At(RestingAltWidth()), y + (sizes.KeyHeight(GuiText.RestingKey) / 2));
        }
    }

    // From where, in words and with an arrow: after the words when it is to the right, else before them. Gives its height.
    private float From(GuiItem item, float x, float y)
    {
        if (item.Facts.Count == 0)
        {
            return 0;
        }

        const GuiPart Part = GuiPart.Notice;
        var (height, words) = (sizes.LineOf(GuiText.Name), Width(item.Facts[0], GuiText.Name));
        var right = item.Place == GuiPlace.RightEdge;
        var middle = new Vector2(x + (right ? words + sizes.PartGap : 0) + (sizes.Arrow.X / 2), MathF.Round(y + (height / 2)));
        var ahead = item.Place switch
        {
            GuiPlace.RightEdge => Vector2.Right,
            GuiPlace.LeftEdge => Vector2.Left,
            GuiPlace.TopEdge => Vector2.Up,
            _ => Vector2.Down,
        };
        var (tip, foot) = (ahead * sizes.Arrow.X / 2, new Vector2(ahead.Y, ahead.X) * sizes.Arrow.Y / 2);
        Arrow(Part, middle - tip - foot, middle + tip, middle - tip + foot);
        Words(Part, "from", item.Facts[0], right ? x : x + sizes.Arrow.X + sizes.PartGap, y + (height / 2), GuiText.Name);
        return height;
    }

    private float FromWidth(GuiItem item) =>
        item.Facts.Count == 0 ? 0 : Width(item.Facts[0], GuiText.Name) + sizes.PartGap + sizes.Arrow.X;

    // From ahead at the top, from behind at the bottom, and about the player at the top without an arrow.
    private void NoticeInMiddle(GuiItem item, float free, float top, bool alt)
    {
        const GuiPart Part = GuiPart.Notice;
        var behind = item.Place == GuiPlace.BottomEdge;
        var height = Height(item);
        var y = behind ? sizes.Window.Y - (sizes.EdgeY / 2) - height : top;
        var titleWidth = Width(item.Title, GuiText.Title);
        var lines = Lines(item.Why).ToList();
        var width = lines.Select(l => LineWidth(l.Line)).Append(titleWidth).Append(FromWidth(item)).Max();
        var centre = MathF.Round(Math.Min(sizes.Window.X / 2, behind ? free - sizes.ThingGap - (width / 2) : sizes.Window.X));
        if (behind)
        {
            var over = Lift(GuiPart.Doing, y - sizes.PartGap);
            if (!StepsBesideCard)
            {
                Lift(GuiPart.Steps, sizes.CardTop - sizes.ThingGap - over);
            }
        }

        var title = sizes.LineOf(GuiText.Title);
        Words(Part, "title", item.Title, centre - MathF.Round(titleWidth / 2), y + (title / 2), GuiText.Title);
        var from = title + From(item, centre - MathF.Round(FromWidth(item) / 2), y + title);
        foreach (var (line, i) in lines)
        {
            Sentence(Part, Why(i), line, centre - MathF.Round(LineWidth(line) / 2), y + from + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }

        if (alt)
        {
            RestingAlt(Part, centre + MathF.Round(titleWidth / 2) + sizes.ThingGap, y + (title / 2));
        }
    }

    // Moves a part up until it ends above the given height, and gives how far.
    private float Lift(GuiPart part, float above)
    {
        var over = Math.Max(0, marks.Where(m => m.Part == part).Select(m => m.Box.End.Y - above).DefaultIfEmpty(0).Max());
        for (var i = 0; i < marks.Count && over > 0; i++)
        {
            if (marks[i].Part == part)
            {
                marks[i] = marks[i] with { Box = marks[i].Box with { Position = marks[i].Box.Position - new Vector2(0, MathF.Ceiling(over)) } };
            }
        }

        return over;
    }

    // Four corners round the target: they reach for each other as the lock fills, and meet when it is full.
    private void Target(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Target;
        var box = target;
        var arm = box.Size * 0.5f * Math.Clamp(item.Progress ?? 0, GuiStyle.LeastCorner, 1f);
        foreach (var (name, right, down) in new[] { ("a", false, false), ("b", true, false), ("c", true, true), ("d", false, true) })
        {
            var corner = (box.Position + new Vector2(right ? box.Size.X : 0, down ? box.Size.Y : 0)).Round();
            var (from, to) = ((corner + new Vector2(right ? -arm.X : arm.X, 0)).Round(), (corner + new Vector2(0, down ? -arm.Y : arm.Y)).Round());
            marks.Add(new CornerMark(Part, "corner " + name, Around(from, corner, to), GuiTone.White, from, corner, to) { Shadow = GuiStyle.ShadowOfMarks });
        }

        var lines = Lines(item.Why).ToList();
        var width = lines.Select(l => LineWidth(l.Line)).Append(Width(item.Title, GuiText.Title)).Max();
        var after = box.End.X + sizes.KeyGap;
        var toTheRight = after + width <= sizes.Window.X - sizes.EdgeX;
        var y = Math.Clamp(box.Position.Y, sizes.EdgeY, sizes.CardTop);
        float At(float wide) => toTheRight ? after : box.Position.X - sizes.KeyGap - wide;
        var title = sizes.LineOf(GuiText.Title);
        Words(Part, "title", item.Title, At(Width(item.Title, GuiText.Title)), y + (title / 2), GuiText.Title);
        foreach (var (line, i) in lines)
        {
            Sentence(Part, Why(i), line, At(LineWidth(line)), y + title + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }

        if (alt)
        {
            RestingAlt(Part, At(RestingAltWidth()), y + title + (sizes.KeyHeight(GuiText.RestingKey) / 2));
        }
    }

    // The middle of the lowest line at the bottom right: the dots, the row and the Alt mark all stand on it.
    private float AbilitiesMiddle => sizes.Window.Y - sizes.EdgeY - (sizes.KeyHeight(GuiText.Key) / 2);

    // The words for one who is new stand over the dots, which do not move when they go. They end with the key that Alt is
    // shown by here, so that it is drawn once: the line stops before it, right over it.
    private void Dots(GuiItem item)
    {
        const GuiPart Part = GuiPart.Abilities;
        var middle = AbilitiesMiddle;
        var x = sizes.Window.X - sizes.EdgeX - RestingAltWidth();
        RestingAlt(Part, x, middle);
        x -= sizes.KeyGap + (GuiNow.AbilityPlaces * sizes.Dot) + ((GuiNow.AbilityPlaces - 1) * sizes.DotGap);
        for (var i = 1; i <= GuiNow.AbilityPlaces; i++)
        {
            var name = i.ToString(CultureInfo.InvariantCulture);
            Dot(Part, "dot " + name, x + (sizes.Dot / 2), middle, sizes.Dot, item.Facts.Contains(name));
            x += sizes.Dot + sizes.DotGap;
        }

        if (item.Why is { } why)
        {
            var line = middle - (sizes.KeyHeight(GuiText.RestingKey) / 2) - sizes.PartGap - (sizes.LineOf(GuiText.Small) / 2);
            var words = why.EndsWith($"[{Alt}]", StringComparison.Ordinal) ? why[..^(Alt.Length + 2)].TrimEnd() : why;
            Sentence(Part, Why(0), words, sizes.Window.X - sizes.EdgeX - LineWidth(words), line);
        }
    }

    // The row by itself, in one line from the right.
    private void Row(List<GuiItem> row)
    {
        const GuiPart Part = GuiPart.Abilities;
        var middle = AbilitiesMiddle;
        var x = sizes.Window.X - sizes.EdgeX;
        if (row.Any(i => i.HasMore))
        {
            x -= RestingAltWidth();
            RestingAlt(Part, x, middle);
            x -= sizes.ThingGap;
        }

        for (var i = row.Count - 1; i >= 0; i--)
        {
            var item = row[i];
            var (text, tone) = item.Ready ? (GuiText.Name, GuiTone.White) : (GuiText.QuietName, GuiTone.Dimmed);
            string[] words = [.. new[] { item.Title }.Concat(item.Facts).Where(w => w.Length > 0)];
            if (words.Length > 0)
            {
                x -= FactsWidth(words, text);
                Facts(Part, words, x, middle, item.Key + " ", text, tone);
                x -= sizes.PartGap;
            }

            x -= KeyWidth(item.Key, GuiText.Key);
            Key(Part, "key " + item.Key, item.Key, new Vector2(x, middle - (sizes.KeyHeight(GuiText.Key) / 2)), GuiText.Key, item.Now ? GuiTone.Now : tone);
            x -= i > 0 ? sizes.ThingGap : 0;
        }
    }

    // The row with Alt held: one below the other, with what each does; gives its left edge.
    private float Unfolded(List<GuiItem> row)
    {
        const GuiPart Part = GuiPart.Abilities;
        var keyHeight = sizes.KeyHeight(GuiText.Key);
        var indent = keyHeight + sizes.PartGap;
        var name = sizes.LineOf(GuiText.Name);
        var small = sizes.LineOf(GuiText.Small);
        float NameWidth(GuiItem i) => Width(i.Title, i.Ready ? GuiText.Name : GuiText.QuietName);
        var width = Math.Max(sizes.AbilitiesWidth, indent + row.Max(i => Math.Max(
            NameWidth(i) + (i.Facts.Count == 0 ? 0 : sizes.WordGap + FactsWidth(i.Facts, GuiText.Small)), LineWidth(i.Why ?? string.Empty))));
        float Height(GuiItem item) => item.Why is null ? keyHeight : name + small;
        var x = sizes.Window.X - sizes.EdgeX - width;
        var y = sizes.Window.Y - sizes.EdgeY - row.Sum(Height) - (sizes.PartGap * (row.Count - 1));
        foreach (var item in row)
        {
            // An empty place has one line, in the middle of its key.
            var tone = item.Ready ? GuiTone.White : GuiTone.Dimmed;
            var middle = y + (Height(item) / 2);
            Key(Part, "key " + item.Key, item.Key, new Vector2(x, MathF.Round(middle - (keyHeight / 2))), GuiText.Key, item.Now ? GuiTone.Now : tone);
            var line = item.Why is null ? middle : y + (name / 2);
            Words(Part, item.Key + " name", item.Title, x + indent, line, item.Ready ? GuiText.Name : GuiText.QuietName, tone);
            Facts(Part, item.Facts, x + indent + NameWidth(item) + sizes.WordGap, line, item.Key + " ", GuiText.Small, GuiTone.Dimmed);
            if (item.Why is { } why)
            {
                Sentence(Part, item.Key + " why", why, x + indent, y + name + (small / 2));
            }

            y += Height(item) + sizes.PartGap;
        }

        return x;
    }

    // The heading, a line for each thing, and why. Where there is no room the list follows the chosen thing, and three
    // dots under or over the keys say that it goes on.
    private void Bag(List<GuiItem> bag, float bottom, bool alt)
    {
        const GuiPart Part = GuiPart.Bag;
        var at = sizes.BagAt;
        var width = Math.Min(sizes.BagWidth, sizes.Window.X - (2 * at.X));
        var keyHeight = sizes.KeyHeight(GuiText.Key);
        var indent = keyHeight + sizes.KeyGap;
        var step = keyHeight + (2 * sizes.KeyGap);
        var y = at.Y;
        Key(Part, "close", bag[0].Key, new Vector2(at.X, y), GuiText.Key, GuiTone.White);
        Words(Part, "heading", bag[0].Title, at.X + indent, y + (keyHeight / 2), GuiText.Heading);
        FactsToTheRight(bag[0].Facts, "load ", at.X + width, y + (keyHeight / 2));
        y += keyHeight + sizes.KeyGap;

        var things = bag.Skip(1).ToList();
        var room = Math.Max(1, (int)((bottom - y - (2 * sizes.LineOf(GuiText.Small))) / step));
        var chosen = things.FindIndex(t => t.Key.Length > 0);
        var first = Math.Clamp(chosen - room + 1, 0, Math.Max(0, things.Count - room));
        if (first > 0)
        {
            GoesOn("before", at.X, keyHeight, y - (sizes.KeyGap / 2));
        }

        foreach (var (thing, i) in things.Skip(first).Take(room).Select((t, i) => (t, i)))
        {
            Hairline("line " + i, at.X, y, width);
            var middle = y + (step / 2);
            if (thing.Key.Length > 0)
            {
                Key(Part, "key", thing.Key, new Vector2(at.X, middle - (keyHeight / 2)), GuiText.Key, thing.Now ? GuiTone.Now : GuiTone.White);
            }

            Words(Part, "thing " + i, thing.Title, at.X + indent, middle, thing.Key.Length > 0 ? GuiText.Title : GuiText.QuietTitle);
            FactsToTheRight(thing.Facts, $"thing {i} ", at.X + width, middle);
            y += step;
        }

        Hairline("last line", at.X, y, width);
        if (first + room < things.Count)
        {
            GoesOn("after", at.X, keyHeight, y + (sizes.KeyGap / 2));
        }

        if (bag[0].Why is { } why)
        {
            Paragraph(Part, why, at.X + indent, y + sizes.PartGap, width - indent);
        }
        else if (alt)
        {
            RestingAlt(Part, at.X + indent, y + sizes.KeyGap + (sizes.KeyHeight(GuiText.RestingKey) / 2));
        }
    }

    private void GoesOn(string name, float x, float width, float middle)
    {
        var dot = MathF.Ceiling(sizes.Dot / 2);
        for (var i = -1; i <= 1; i++)
        {
            Dot(GuiPart.Bag, $"{name} {i}", MathF.Round(x + (width / 2)) + (i * 2 * dot), middle, dot, true);
        }
    }

    private void Hairline(string name, float x, float y, float width) =>
        marks.Add(new LineMark(GuiPart.Bag, name, new Rect2(x, MathF.Round(y), width, sizes.Hairline), GuiTone.Unreached));

    private void FactsToTheRight(IReadOnlyList<string> facts, string name, float right, float middle) =>
        Facts(GuiPart.Bag, facts, right - FactsWidth(facts, GuiText.Small), middle, name, GuiText.Small, GuiTone.Dimmed);

    private static string Why(int line) => "why " + line.ToString(CultureInfo.InvariantCulture);

    private void Progress(GuiPart part, Rect2 box, float share)
    {
        var reached = MathF.Round(box.Size.X * share);
        marks.Add(new LineMark(part, "progress", box with { Size = new Vector2(reached, box.Size.Y) }, GuiTone.White) { Shadow = GuiStyle.ShadowOfMarks });
        marks.Add(new LineMark(
            part, "progress left", new Rect2(box.Position.X + reached, box.Position.Y, box.Size.X - reached, box.Size.Y), GuiTone.Unreached)
        {
            Shadow = GuiStyle.ShadowOfMarks,
        });
    }

    private IEnumerable<(string Line, int Index)> Lines(string? why) =>
        why is null ? [] : Wrapped(why, sizes.NarrowWidth).Select((l, i) => (l, i));

    private void Paragraph(GuiPart part, string words, float x, float y, float width)
    {
        foreach (var (line, i) in Wrapped(words, width).Select((l, i) => (l, i)))
        {
            Sentence(part, Why(i), line, x, y + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }
    }

    private List<List<string>> InRows(IReadOnlyList<string> facts, float width)
    {
        var rows = new List<List<string>>();
        foreach (var fact in facts)
        {
            if (rows.Count > 0 && FactsWidth([.. rows[^1], fact]) <= width)
            {
                rows[^1].Add(fact);
            }
            else
            {
                rows.Add([fact]);
            }
        }

        return rows;
    }

    private float FactsWidth(IReadOnlyList<string> facts, GuiText text = GuiText.Name) =>
        facts.Sum(f => Width(f, text)) + (Math.Max(0, facts.Count - 1) * sizes.FactGap);

    // Facts in one line, parted by dots.
    private void Facts(
        GuiPart part, IReadOnlyList<string> facts, float x, float middle, string name = "", GuiText text = GuiText.Name, GuiTone tone = GuiTone.White)
    {
        for (var i = 0; i < facts.Count; i++)
        {
            var place = i.ToString(CultureInfo.InvariantCulture);
            if (i > 0)
            {
                Dot(part, $"{name}between {place}", x - (sizes.FactGap / 2), middle, sizes.FactDot, true);
            }

            Words(part, $"{name}fact {place}", facts[i], x, middle, text, tone);
            x += Width(facts[i], text) + sizes.FactGap;
        }
    }

    private void Dot(GuiPart part, string name, float x, float middle, float size, bool filled) => marks.Add(new DotMark(
        part, name, new Rect2(MathF.Round(x - (size / 2)), MathF.Round(middle - (size / 2)), size, size), GuiTone.Dimmed, filled)
    {
        Shadow = GuiStyle.ShadowOfMarks,
    });

    private float RestingAltWidth() => KeyWidth(Alt, GuiText.RestingKey);

    private void RestingAlt(GuiPart part, float x, float middle) => Key(
        part, "alt", Alt, new Vector2(x, middle - (sizes.KeyHeight(GuiText.RestingKey) / 2)), GuiText.RestingKey, GuiTone.Dimmed);

    private float KeyHeight(GuiText text) => text == GuiText.KeyInWords ? sizes.LineOf(GuiText.Small) - sizes.Hairline : sizes.KeyHeight(text);

    private float KeyWidth(string key, GuiText text) =>
        key.Length == 1 ? KeyHeight(text) : Width(key, text) + (KeyHeight(text) * GuiStyle.KeyAirShare);

    private void Key(GuiPart part, string name, string key, Vector2 at, GuiText text, GuiTone tone)
    {
        var box = new Rect2(at.Round(), new Vector2(MathF.Round(KeyWidth(key, text)), MathF.Round(KeyHeight(text))));
        marks.Add(new KeyMark(part, name, box, tone) { Shadow = GuiStyle.ShadowOfMarks });
        Words(
            part, name + " letter", key, box.GetCenter().X - (Width(key, text) / 2), box.GetCenter().Y, text, tone == GuiTone.Now ? GuiTone.OnNow : tone, 0);
    }

    // A line of words where a key in brackets is drawn as a key.
    private void Sentence(GuiPart part, string name, string line, float x, float middle)
    {
        foreach (var (run, i) in Runs(line).Select((r, i) => (r, i)))
        {
            x += run.Air;
            var runName = i == 0 ? name : $"{name} run {i.ToString(CultureInfo.InvariantCulture)}";
            if (run.IsKey)
            {
                Key(part, runName, run.Text, new Vector2(x, middle - (KeyHeight(GuiText.KeyInWords) / 2)), GuiText.KeyInWords, GuiTone.Dimmed);
            }
            else
            {
                Words(part, runName, run.Text, x, middle, GuiText.Small);
            }

            x += RunWidth(run) - run.Air;
        }
    }

    private float LineWidth(string line) => Runs(line).Sum(RunWidth);

    private float RunWidth((string Text, bool IsKey, float Air) run) =>
        run.Air + (run.IsKey ? KeyWidth(run.Text, GuiText.KeyInWords) : Width(run.Text, GuiText.Small));

    // The words and the keys of a line, and the air before each: a sign does not lean on the key it follows.
    private IEnumerable<(string Text, bool IsKey, float Air)> Runs(string line) => KeysInWords().Split(line)
        .Select((text, i) => (Text: text, IsKey: i % 2 == 1, Air: i > 0 && i % 2 == 0 && text.Length > 0 && text[0] != ' ' ? sizes.KeyAir : 0))
        .Where(r => r.Text.Length > 0);

    // A number stays with its unit, and with what it is reached at.
    [GeneratedRegex(@"(?<=\d) (?=(m|s|kg|l|kWh|ore)\b|%)|(?<=\bAt) (?=\d)")]
    private static partial Regex BesideNumber();

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex KeysInWords();

    // Words with the middle of their capitals at the given height. What is not small is white unless told otherwise.
    private void Words(GuiPart part, string name, string words, float x, float middle, GuiText text, GuiTone? tone = null, float shadow = 1)
    {
        if (words.Length == 0)
        {
            return;
        }

        var pixels = sizes.Of(text);
        var foot = MathF.Round(middle + (pixels * GuiStyle.CapShare / 2));
        var top = foot - MathF.Round(pixels * GuiStyle.CapShare);
        var box = new Rect2(MathF.Round(x), top, Width(words, text), foot + MathF.Round(pixels * GuiStyle.FootShare) - top);
        marks.Add(new WordsMark(part, name, box, tone ?? (text == GuiText.Small ? GuiTone.Dimmed : GuiTone.White), words, text, pixels) { Shadow = shadow });
    }

    private void Arrow(GuiPart part, Vector2 from, Vector2 tip, Vector2 to) =>
        marks.Add(new ArrowMark(part, "arrow", Around(from, tip, to), GuiTone.White, from, tip, to) { Shadow = GuiStyle.ShadowOfMarks });

    private static Rect2 Around(Vector2 a, Vector2 b, Vector2 c) => new Rect2(a, Vector2.Zero).Expand(b).Expand(c);

    private float Width(string words, GuiText text) =>
        MathF.Ceiling(GuiStyle.Typeface(text).GetStringSize(words, HorizontalAlignment.Left, -1, sizes.Of(text)).X);

    /// <summary>
    /// The words in lines that fit. A new sentence begins a new line when that costs no extra line, and otherwise the
    /// lines are made as even as they can be, so that no word is left alone.
    /// </summary>
    private List<string> Wrapped(string words, float width)
    {
        words = BesideNumber().Replace(words, "\u00a0");
        var tight = Filled(words.Split(' '), width);
        var sentences = Filled(words.Replace(". ", ".\n", StringComparison.Ordinal).Split('\n'), width);
        if (sentences.Count <= tight.Count && sentences.All(s => LineWidth(s) <= width))
        {
            return sentences;
        }

        for (var narrower = width - sizes.DotGap; narrower > width / 2; narrower -= sizes.DotGap)
        {
            var even = Filled(words.Split(' '), narrower);
            if (even.Count > tight.Count)
            {
                break;
            }

            tight = even;
        }

        return tight;
    }

    private List<string> Filled(IEnumerable<string> pieces, float width)
    {
        var lines = new List<string>();
        foreach (var piece in pieces)
        {
            if (lines.Count > 0 && LineWidth(lines[^1] + " " + piece) <= width)
            {
                lines[^1] += " " + piece;
            }
            else
            {
                lines.Add(piece);
            }
        }

        return lines;
    }
}

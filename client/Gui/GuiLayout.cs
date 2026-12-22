using System.Globalization;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Puts the items in their places: doing at the bottom in the middle, abilities at the bottom right, danger at the edge
/// it comes from, the lock at the target, the bag at the top left. All sizes are the style's.
/// </summary>
internal sealed class GuiLayout
{
    // A capital's height as a share of the text's size, in this typeface; the words are placed by it.
    internal const float CapShare = 0.7f;
    private const float FootShare = 0.22f;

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

        // One mark says that Alt brings out more, however many items keep words back: at the abilities as soon as there
        // are any, so that it is always found in the same place, else at the first item.
        var atAbilities = dots is not null || row.Any(i => i.HasMore);
        var alone = atAbilities ? null : items.FirstOrDefault(i => i.HasMore);

        var abilitiesFrom = sizes.Window.X;
        if (dots is not null)
        {
            Dots(dots);
        }
        else if (row.Count > 0)
        {
            if (row.Any(i => i.Why is not null))
            {
                abilitiesFrom = Unfolded(row);
            }
            else
            {
                Row(row);
            }
        }

        if (doing is not null)
        {
            Doing(doing, abilitiesFrom, doing == alone);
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

        if (notice is not null)
        {
            Notice(notice, notice == alone);
        }
    }

    // The key, what it does, and how far it has come; then what it costs; then why.
    private void Doing(GuiItem item, float abilitiesFrom, bool alt)
    {
        const GuiPart Part = GuiPart.Doing;
        var counts = item.Kind == GuiKind.Countdown;
        var keyHeight = sizes.KeyHeight(GuiText.Key);
        var indent = keyHeight + sizes.KeyGap;
        var left = counts && item.Facts.Count > 0 ? item.Facts[0] : null;
        var facts = counts ? [.. item.Facts.Skip(1)] : item.Facts;
        var titleWidth = Width(item.Title, GuiText.Title);
        var titleNeeds = titleWidth + (left is null ? 0 : sizes.ThingGap + Width(left, GuiText.Title));

        // A card of the usual width stands in the middle, and a longer one begins in the same place, so that the key is
        // always found there, with Alt held too: facts that would reach the unfolded abilities take another line. Only a
        // title that is too long, or a narrow window, can move it.
        var end = Math.Min(abilitiesFrom - sizes.ThingGap, sizes.Window.X - sizes.EdgeX);
        var x = MathF.Round((sizes.Window.X - sizes.CardWidth) / 2);
        x = Math.Max(sizes.EdgeX, Math.Min(x, end - Math.Max(sizes.CardWidth, indent + titleNeeds)));
        var rows = InRows(facts, end - x - indent);
        var factsWidth = rows.Select(FactsWidth).DefaultIfEmpty(0).Max();
        var width = Math.Max(sizes.CardWidth, indent + Math.Max(titleNeeds, factsWidth));
        var y = sizes.CardTop;
        var middle = y + (keyHeight / 2);
        if (item.Key.Length > 0)
        {
            Key(Part, "key", item.Key, new Vector2(x, y), GuiText.Key, item.Now ? GuiTone.Now : GuiTone.White);
        }

        Words(Part, "title", item.Title, x + indent, middle, GuiText.Title);
        if (left is not null)
        {
            Words(Part, "left", left, x + width - Width(left, GuiText.Title), middle, GuiText.Title);
        }

        if (alt)
        {
            RestingAlt(Part, sizes.ThingGap + (left is null ? x + indent + Math.Max(titleWidth, factsWidth) : x + width), middle);
        }

        y += keyHeight;
        for (var i = 0; i < rows.Count; i++)
        {
            Facts(Part, rows[i], x + indent, y + (sizes.LineOf(GuiText.Small) / 2), i == 0 ? string.Empty : "more ");
            y += sizes.LineOf(GuiText.Small);
        }

        if (item.Progress is { } progress)
        {
            y += sizes.PartGap;
            Progress(Part, new Rect2(x, y, width, sizes.Line), progress);
            y += sizes.Line;
        }

        if (item.Why is { } why)
        {
            Paragraph(Part, why, x + indent, y + sizes.PartGap, width - indent);
        }
    }

    private float Height(GuiItem notice) => sizes.LineOf(GuiText.Title)
        + (notice.Why is { } words ? sizes.LineOf(GuiText.Small) * Wrapped(words, sizes.NarrowWidth).Count : 0);

    private void Notice(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Notice;
        var why = item.Why is { } words ? Wrapped(words, sizes.NarrowWidth) : [];
        var title = sizes.LineOf(GuiText.Title);
        var small = sizes.LineOf(GuiText.Small);
        var height = Height(item);
        var titleWidth = Width(item.Title, GuiText.Title);
        var arrow = new Vector2(sizes.Dot, sizes.Dot * 1.8f);
        var atSide = item.Place is GuiPlace.LeftEdge or GuiPlace.RightEdge;
        var y = item.Place switch
        {
            GuiPlace.TopEdge => sizes.EdgeY,
            GuiPlace.BottomEdge => sizes.Window.Y - (sizes.EdgeY / 2) - height,
            _ => sizes.NoticeTop,
        };
        if (atSide)
        {
            // Over the unfolded abilities, and under the bag when that is on its side.
            var others = marks.Where(m => m.Part is GuiPart.Abilities && m is not DotMark).Select(m => m.Box.Position.Y).ToList();
            y = others.Count == 0 ? y : Math.Min(y, others.Min() - sizes.ThingGap - height);
            var right = item.Place == GuiPlace.RightEdge;
            y = right ? y : marks.Where(m => m.Part is GuiPart.Bag).Select(m => m.Box.End.Y + sizes.ThingGap).Append(y).Max();
            var tip = new Vector2(right ? sizes.Window.X - sizes.EdgeX : sizes.EdgeX, MathF.Round(y + (title / 2)));
            var back = tip + new Vector2(right ? -arrow.X : arrow.X, 0);
            Corner(Part, "arrow", back - new Vector2(0, arrow.Y / 2), tip, back + new Vector2(0, arrow.Y / 2), GuiStyle.ShadeMarks);
            var edge = back.X + (right ? -sizes.KeyGap : sizes.KeyGap);
            Words(Part, "title", item.Title, right ? edge - titleWidth : edge, tip.Y, GuiText.Title);
            for (var i = 0; i < why.Count; i++)
            {
                Words(
                    Part, Why(i), why[i], right ? edge - Width(why[i], GuiText.Small) : edge, y + title + (small * (i + 0.5f)), GuiText.Small);
            }

            if (alt)
            {
                var key = RestingAltWidth();
                RestingAlt(Part, right ? edge - key : edge, y + title + (sizes.KeyHeight(GuiText.RestingKey) / 2));
            }

            return;
        }

        var up = item.Place == GuiPlace.TopEdge;
        if (!up)
        {
            Lift(GuiPart.Doing, y - sizes.PartGap);
        }

        var centre = MathF.Round(sizes.Window.X / 2);
        var point = new Vector2(centre, up ? y - (sizes.EdgeY / 2) : sizes.Window.Y - (sizes.EdgeY / 4));
        var wing = new Vector2(arrow.Y / 2, up ? arrow.X : -arrow.X);
        Corner(Part, "arrow", point + new Vector2(-wing.X, wing.Y), point, point + wing, GuiStyle.ShadeMarks);
        Words(Part, "title", item.Title, centre - MathF.Round(titleWidth / 2), y + (title / 2), GuiText.Title);
        for (var i = 0; i < why.Count; i++)
        {
            Words(
                Part, Why(i), why[i], centre - MathF.Round(Width(why[i], GuiText.Small) / 2), y + title + (small * (i + 0.5f)), GuiText.Small);
        }

        if (alt)
        {
            RestingAlt(Part, centre + MathF.Round(titleWidth / 2) + sizes.ThingGap, y + (title / 2));
        }
    }

    // Moves a part up until it ends above the given height.
    private void Lift(GuiPart part, float above)
    {
        var over = marks.Where(m => m.Part == part).Select(m => m.Box.End.Y - above).DefaultIfEmpty(0).Max();
        for (var i = 0; i < marks.Count && over > 0; i++)
        {
            if (marks[i].Part == part)
            {
                marks[i] = marks[i] with { Box = marks[i].Box with { Position = marks[i].Box.Position - new Vector2(0, MathF.Ceiling(over)) } };
            }
        }
    }

    // Four corners round the target: they reach for each other as the lock fills, and meet when it is full.
    private void Target(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Target;
        var box = target;
        var arm = box.Size * 0.5f * Math.Clamp(item.Progress ?? 0, 0.15f, 1f);
        foreach (var (name, right, down) in new[] { ("a", false, false), ("b", true, false), ("c", true, true), ("d", false, true) })
        {
            var corner = box.Position + new Vector2(right ? box.Size.X : 0, down ? box.Size.Y : 0);
            Corner(
                Part, "corner " + name, corner + new Vector2(right ? -arm.X : arm.X, 0), corner, corner + new Vector2(0, down ? -arm.Y : arm.Y), 0);
        }

        var why = item.Why is { } words ? Wrapped(words, sizes.NarrowWidth) : [];
        var width = Math.Max(Width(item.Title, GuiText.Title), why.Select(w => Width(w, GuiText.Small)).DefaultIfEmpty(0).Max());
        var after = box.End.X + sizes.KeyGap;
        var toTheRight = after + width <= sizes.Window.X - sizes.EdgeX;
        var y = Math.Clamp(box.Position.Y, sizes.EdgeY, sizes.CardTop);
        float At(float wide) => toTheRight ? after : box.Position.X - sizes.KeyGap - wide;
        var title = sizes.LineOf(GuiText.Title);
        var small = sizes.LineOf(GuiText.Small);
        Words(Part, "title", item.Title, At(Width(item.Title, GuiText.Title)), y + (title / 2), GuiText.Title);
        for (var i = 0; i < why.Count; i++)
        {
            Words(Part, Why(i), why[i], At(Width(why[i], GuiText.Small)), y + title + (small * (i + 0.5f)), GuiText.Small);
        }

        if (alt)
        {
            RestingAlt(Part, At(RestingAltWidth()), y + title + (sizes.KeyHeight(GuiText.RestingKey) / 2));
        }
    }

    // The middle of the lowest line at the bottom right: the dots, the row and the Alt mark all stand on it.
    private float AbilitiesMiddle => sizes.Window.Y - sizes.EdgeY - (sizes.KeyHeight(GuiText.Key) / 2);

    private void Dots(GuiItem item)
    {
        var middle = AbilitiesMiddle;
        var x = sizes.Window.X - sizes.EdgeX - RestingAltWidth();
        RestingAlt(GuiPart.Abilities, x, middle);
        x -= sizes.KeyGap + (GuiNow.AbilityPlaces * sizes.Dot) + ((GuiNow.AbilityPlaces - 1) * sizes.DotGap);
        for (var i = 1; i <= GuiNow.AbilityPlaces; i++)
        {
            var name = i.ToString(CultureInfo.InvariantCulture);
            marks.Add(new DotMark(
                GuiPart.Abilities, "dot " + name, new Rect2(x, MathF.Round(middle - (sizes.Dot / 2)), sizes.Dot, sizes.Dot), GuiTone.Dimmed, item.Facts.Contains(name))
            {
                Shade = GuiStyle.ShadeMarks,
            });
            x += sizes.Dot + sizes.DotGap;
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
            var tone = item.Ready ? GuiTone.White : GuiTone.Dimmed;
            string[] words = [.. new[] { item.Title }.Concat(item.Facts).Where(w => w.Length > 0)];
            if (words.Length > 0)
            {
                x -= FactsWidth(words);
                Facts(Part, words, x, middle, item.Key + " ", tone);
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
        var width = Math.Max(sizes.AbilitiesWidth, indent + row.Max(i => Math.Max(
            Width(i.Title, GuiText.Name) + (i.Facts.Count == 0 ? 0 : sizes.FactGap + FactsWidth(i.Facts)), Width(i.Why ?? string.Empty, GuiText.Small))));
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
            if (item.Facts.Count > 0)
            {
                Facts(Part, item.Facts, x + indent + Width(item.Title, GuiText.Name) + sizes.FactGap, line, item.Key + " ");
            }

            if (item.Why is { } why)
            {
                Words(Part, item.Key + " why", why, x + indent, y + name + (small / 2), GuiText.Small);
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
            var centre = new Vector2(MathF.Round(x + (width / 2)) + (i * 2 * dot), MathF.Round(middle));
            marks.Add(new DotMark(GuiPart.Bag, $"{name} {i}", new Rect2(centre - new Vector2(dot / 2, dot / 2), dot, dot), GuiTone.Dimmed, true));
        }
    }

    private void Hairline(string name, float x, float y, float width) =>
        marks.Add(new LineMark(GuiPart.Bag, name, new Rect2(x, MathF.Round(y), width, sizes.Hairline), GuiTone.Unreached));

    private void FactsToTheRight(IReadOnlyList<string> facts, string name, float right, float middle) =>
        Facts(GuiPart.Bag, facts, right - FactsWidth(facts), middle, name);

    private static string Why(int line) => "why " + line.ToString(CultureInfo.InvariantCulture);

    private void Progress(GuiPart part, Rect2 box, float share)
    {
        var reached = MathF.Round(box.Size.X * share);
        marks.Add(new LineMark(part, "progress", box with { Size = new Vector2(reached, box.Size.Y) }, GuiTone.White));
        marks.Add(new LineMark(
            part, "progress left", new Rect2(box.Position.X + reached, box.Position.Y, box.Size.X - reached, box.Size.Y), GuiTone.Unreached));
    }

    private void Paragraph(GuiPart part, string words, float x, float y, float width)
    {
        var line = sizes.LineOf(GuiText.Small);
        foreach (var (text, i) in Wrapped(words, width).Select((t, i) => (t, i)))
        {
            Words(part, Why(i), text, x, y + (line * (i + 0.5f)), GuiText.Small);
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

    private float FactsWidth(IReadOnlyList<string> facts) =>
        facts.Sum(f => Width(f, GuiText.Small)) + (Math.Max(0, facts.Count - 1) * sizes.FactGap);

    private void Facts(GuiPart part, IReadOnlyList<string> facts, float x, float middle, string name = "", GuiTone tone = GuiTone.Dimmed)
    {
        for (var i = 0; i < facts.Count; i++)
        {
            Words(part, name + "fact " + i.ToString(CultureInfo.InvariantCulture), facts[i], x, middle, GuiText.Small, tone);
            x += Width(facts[i], GuiText.Small) + sizes.FactGap;
        }
    }

    private float RestingAltWidth() => KeyWidth("Alt", GuiText.RestingKey);

    private void RestingAlt(GuiPart part, float x, float middle) => Key(
        part, "alt", "Alt", new Vector2(x, middle - (sizes.KeyHeight(GuiText.RestingKey) / 2)), GuiText.RestingKey, GuiTone.Dimmed);

    private float KeyWidth(string key, GuiText text) =>
        key.Length == 1 ? sizes.KeyHeight(text) : Width(key, text) + (sizes.KeyHeight(text) * 0.7f);

    private void Key(GuiPart part, string name, string key, Vector2 at, GuiText text, GuiTone tone)
    {
        var box = new Rect2(at.Round(), new Vector2(MathF.Round(KeyWidth(key, text)), sizes.KeyHeight(text)));
        marks.Add(new KeyMark(part, name, box, tone) { Shade = GuiStyle.ShadeMarks });
        Words(
            part, name + " letter", key, box.GetCenter().X - (Width(key, text) / 2), box.GetCenter().Y, text, tone == GuiTone.Now ? GuiTone.OnNow : tone, 0);
    }

    // Words with the middle of their capitals at the given height. What is not small is white unless told otherwise.
    private void Words(
        GuiPart part, string name, string words, float x, float middle, GuiText text, GuiTone? tone = null, float shade = GuiStyle.ShadeWords)
    {
        if (words.Length == 0)
        {
            return;
        }

        var pixels = sizes.Of(text);
        var foot = MathF.Round(middle + (pixels * CapShare / 2));
        var top = foot - MathF.Round(pixels * CapShare);
        var box = new Rect2(MathF.Round(x), top, Width(words, text), foot + MathF.Round(pixels * FootShare) - top);
        marks.Add(new WordsMark(part, name, box, tone ?? (text == GuiText.Small ? GuiTone.Dimmed : GuiTone.White), words, text, pixels) { Shade = shade });
    }

    private void Corner(GuiPart part, string name, Vector2 from, Vector2 corner, Vector2 to, float shade)
    {
        var box = new Rect2(corner, Vector2.Zero).Expand(from).Expand(to);
        marks.Add(new CornerMark(part, name, box, GuiTone.White, from.Round(), corner.Round(), to.Round()) { Shade = shade });
    }

    private float Width(string words, GuiText text) =>
        MathF.Ceiling(GuiStyle.Typeface(text).GetStringSize(words, HorizontalAlignment.Left, -1, sizes.Of(text)).X);

    /// <summary>
    /// The words in lines that fit. A new sentence begins a new line when that costs no extra line, and otherwise the
    /// lines are made as even as they can be, so that no word is left alone.
    /// </summary>
    private List<string> Wrapped(string words, float width)
    {
        var tight = Filled(words.Split(' '), width);
        var sentences = Filled(words.Replace(". ", ".\n", StringComparison.Ordinal).Split('\n'), width);
        if (sentences.Count <= tight.Count && sentences.All(s => Width(s, GuiText.Small) <= width))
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
            if (lines.Count > 0 && Width(lines[^1] + " " + piece, GuiText.Small) <= width)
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

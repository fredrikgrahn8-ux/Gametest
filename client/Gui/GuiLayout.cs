using System.Globalization;
using System.Text.RegularExpressions;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Puts the items in their places: doing beside the player's own figure, at its right, abilities under it at the bottom
/// right, danger at the top in the middle, the lock at the target, the bag at the top left. All sizes are the style's.
/// </summary>
internal sealed partial class GuiLayout
{
    private const string Alt = "Alt";

    private readonly List<GuiMark> marks = [];
    private readonly GuiSizes sizes;
    private readonly Rect2 target;
    private readonly bool figureIsRight;

    // What stands before the key of the card, and where the card begins with it; without a card, the window's end.
    private string keySays = string.Empty;
    private float cardBegins;

    private GuiLayout(Vector2 window, Rect2 target, bool figureIsRight)
    {
        sizes = new GuiSizes(window);
        cardBegins = window.X;
        this.target = target;
        this.figureIsRight = figureIsRight;
    }

    /// <summary>The marks for the items.</summary>
    /// <param name="items">What to show.</param>
    /// <param name="window">The view's size.</param>
    /// <param name="target">Where the target is seen, in the view's pixels.</param>
    /// <param name="figureIsRight">Whether the player's own figure stands in the right half, as it does with the camera over the left shoulder.</param>
    public static IReadOnlyList<GuiMark> Of(IReadOnlyList<GuiItem> items, Vector2 window, Rect2 target, bool figureIsRight = false)
    {
        var layout = new GuiLayout(window, target, figureIsRight);
        layout.Place(items);
        return layout.marks;
    }

    private void Place(IReadOnlyList<GuiItem> items)
    {
        List<GuiItem> Of(GuiKind kind) => [.. items.Where(i => i.Kind == kind)];
        var row = Of(GuiKind.Ability);
        var dots = Of(GuiKind.Dots).FirstOrDefault();

        // One mark says that Alt brings out more, however many items keep words back: at the abilities as soon as there
        // are any, so that it is always found in the same place, else at the first item.
        var atAbilities = dots is not null || row.Any(i => i.HasMore);
        var alone = atAbilities ? null : items.FirstOrDefault(i => i.HasMore && i.Kind != GuiKind.Self);
        Abilities(dots, row);

        // Who notices the player is always in the same place, and what the game says is under it.
        var top = sizes.EdgeY;
        foreach (var item in Of(GuiKind.Notice).Concat(Of(GuiKind.Word)))
        {
            top = Says(item.Kind == GuiKind.Notice ? GuiPart.Notice : GuiPart.Word, item, top, item == alone, NamesOf(item.Title));
        }

        if (items.FirstOrDefault(i => i.Kind is GuiKind.Card or GuiKind.Countdown) is { } doing)
        {
            keySays = doing.KeySays;
            Doing(doing, doing == alone);
            KeepOff(GuiPart.Doing, GuiPart.Abilities);
        }

        if (Of(GuiKind.Target).FirstOrDefault() is { } marked)
        {
            Target(marked, marked == alone);
        }

        if (Of(GuiKind.Bag) is { Count: > 0 } bag)
        {
            Bag(bag, top, bag[0] == alone);
        }

        Self(Of(GuiKind.Self));
        Steps(Of(GuiKind.Steps));
    }

    // The keys' line and the pace have their own names, since they can stand under what the game says.
    private static string NamesOf(string title)
    {
        if (title == GuiWords.KeysElsewhere)
        {
            return "keys ";
        }

        return title == GuiWords.Pace(true) || title == GuiWords.Pace(false) ? "pace " : string.Empty;
    }

    private void Abilities(GuiItem? dots, List<GuiItem> row)
    {
        if (dots is not null)
        {
            Dots(dots);
        }
        else if (row.Any(i => i.Why is not null))
        {
            Unfolded(row);
        }
        else if (row.Count > 0)
        {
            Row(row);
        }
    }

    private float TopOf(GuiPart part, float orElse) => marks.Where(m => m.Part == part).Select(m => m.Box.Position.Y).DefaultIfEmpty(orElse).Min();

    // Moves a part up until none of it stands on or beside the other.
    private void KeepOff(GuiPart part, GuiPart other)
    {
        var others = marks.Where(m => m.Part == other).Select(m => m.Box.Grow(sizes.PartGap)).ToList();
        var over = marks.Where(m => m.Part == part)
            .SelectMany(m => others.Where(o => o.Intersects(m.Box)).Select(o => m.Box.End.Y - o.Position.Y))
            .DefaultIfEmpty(0).Max();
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

        // One who is seen high up in a narrow window has the words under what is said at the top.
        var words = new Rect2(At(width), y, width, title + (sizes.LineOf(GuiText.Small) * lines.Count));
        y = marks.Where(m => m.Part is GuiPart.Notice or GuiPart.Word && m.Box.Intersects(words)).Select(m => m.Box.End.Y + sizes.PartGap).Append(y).Max();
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

    // The words for one who is new stand over the dots, a dot for each ability, and the dots do not move when they go. They
    // end with the key that Alt is shown by here, so that it is drawn once: the last line stops right over it.
    private void Dots(GuiItem item)
    {
        const GuiPart Part = GuiPart.Abilities;
        var middle = AbilitiesMiddle;
        var x = sizes.Window.X - sizes.EdgeX - RestingAltWidth();
        RestingAlt(Part, x, middle);
        x -= sizes.KeyGap + (item.Facts.Count * sizes.Dot) + ((item.Facts.Count - 1) * sizes.DotGap);
        foreach (var name in item.Facts)
        {
            Dot(Part, "dot " + name, x + (sizes.Dot / 2), middle, sizes.Dot, true);
            x += sizes.Dot + sizes.DotGap;
        }

        if (item.Why is { } why)
        {
            var words = why.EndsWith($"[{Alt}]", StringComparison.Ordinal) ? why[..^(Alt.Length + 2)].TrimEnd() : why;
            var lines = Wrapped(words, sizes.DotsWhyWidth);
            var y = middle - (sizes.KeyHeight(GuiText.RestingKey) / 2) - sizes.PartGap - (sizes.LineOf(GuiText.Small) * lines.Count);
            foreach (var (line, i) in lines.Select((l, i) => (l, i)))
            {
                Sentence(Part, Why(i), line, sizes.Window.X - sizes.EdgeX - LineWidth(line), y + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
            }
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

    // The row with Alt held: one below the other, with what each does.
    private void Unfolded(List<GuiItem> row)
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
    }

    // The heading, a line for each thing, and why. Where there is no room the list follows the chosen thing, and three
    // dots under or over the keys say that it goes on.
    private void Bag(List<GuiItem> bag, float top, bool alt)
    {
        const GuiPart Part = GuiPart.Bag;
        // Under what is said at the top, and over the card where it does not stand beside it.
        var at = sizes.BagAt with { Y = Math.Max(sizes.BagAt.Y, top) };
        var width = Math.Min(sizes.BagWidth, sizes.Window.X - (2 * at.X));
        var under = cardBegins < at.X + width + sizes.ThingGap ? TopOf(GuiPart.Doing, sizes.Window.Y) - sizes.ThingGap : sizes.Window.Y;
        var bottom = Math.Min(under, sizes.Window.Y - sizes.BagAt.Y);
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

        // Its line stands in no slot. It has no key when it is ore, and none while something is on its way.
        var chosen = things.FindIndex(t => t.Slot is null);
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
                // The chosen thing has the one key of the bag; the rows of the locker and the bank have a number each.
                Key(Part, bag[0].Key == "B" ? "key" : "key " + thing.Key, thing.Key, new Vector2(at.X, middle - (keyHeight / 2)), GuiText.Key, thing.Now ? GuiTone.Now : GuiTone.White);
            }

            Words(Part, "thing " + i, thing.Title, at.X + indent, middle, thing.Slot is null ? GuiText.Title : GuiText.QuietTitle);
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

    // In whole pixels, as it is drawn: what comes after a key in a sentence begins where the key ends.
    private float KeyWidth(string key, GuiText text) =>
        MathF.Round(key.Length == 1 ? KeyHeight(text) : Width(key, text) + (KeyHeight(text) * GuiStyle.KeyAirShare));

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
        x = MathF.Round(x);
        foreach (var (run, i) in Runs(line).Select((r, i) => (r, i)))
        {
            x += run.Air;
            var runName = i == 0 ? name : $"{name} run {i.ToString(CultureInfo.InvariantCulture)}";
            if (run.IsKey)
            {
                // The odd pixel goes down and never up, into the line above.
                Key(part, runName, run.Text, new Vector2(x, MathF.Ceiling(middle - (KeyHeight(GuiText.KeyInWords) / 2))), GuiText.KeyInWords, GuiTone.Dimmed);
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

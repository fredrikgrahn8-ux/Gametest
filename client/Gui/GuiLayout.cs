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
    private readonly Rect2 markedAt;
    private readonly bool figureIsRight;
    private readonly int? pointsAt;

    // What stands before the key of the card, and where the card begins with it; without a card, the window's end.
    private string keySays = string.Empty;
    private float cardBegins;

    private GuiLayout(Vector2 window, Rect2 target, bool figureIsRight, int? pointsAt = null, Rect2 markedAt = default)
    {
        sizes = new GuiSizes(window);
        cardBegins = window.X;
        this.target = target;
        this.markedAt = markedAt;
        this.figureIsRight = figureIsRight;
        this.pointsAt = pointsAt;
    }

    /// <summary>The marks for the items, and all that can be pointed at in the open bag, or null for nothing.</summary>
    /// <param name="items">What to show.</param>
    /// <param name="window">The view's size.</param>
    /// <param name="target">Where the target is seen, in the view's pixels.</param>
    /// <param name="markedAt">Where the marked thing is seen.</param>
    /// <param name="figureIsRight">Whether the player's own figure stands in the right half, as it does with the camera over the left shoulder.</param>
    /// <param name="pointsAt">What the pointer in the open bag is on, by <see cref="Spots"/>, or null for none of its places.</param>
    public static (IReadOnlyList<GuiMark> Marks, BagPlaces? Places) Of(
        IReadOnlyList<GuiItem> items, Vector2 window, Rect2 target, Rect2 markedAt, bool figureIsRight, int? pointsAt)
    {
        var layout = new GuiLayout(window, target, figureIsRight, pointsAt, markedAt);
        layout.Place(items);
        return (layout.marks, layout.places);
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

        if (items.LastOrDefault(i => i.Kind is GuiKind.Card or GuiKind.Countdown) is { } doing)
        {
            keySays = doing.KeySays;
            Doing(doing, doing == alone);
            KeepOff(GuiPart.Doing, GuiPart.Abilities);
            if (items.First(i => i.Kind is GuiKind.Card or GuiKind.Countdown) is var first && first != doing)
            {
                Over(first);
            }
        }

        if (Of(GuiKind.Target).FirstOrDefault() is { } marked)
        {
            Target(marked, marked == alone);
        }

        if (Of(GuiKind.Bag) is { Count: > 0 } bag)
        {
            Bag(bag, top, bag[0] == alone);
        }

        // In a narrow window a row of two that wait reaches in to the suit's words, which stand over it then; and so does an ability that says much with Alt held.
        Self(Of(GuiKind.Self));
        KeepOff(GuiPart.Self, GuiPart.Abilities);
        Steps(Of(GuiKind.Steps));
        foreach (var item in Of(GuiKind.Marked))
        {
            Marked(item.Marks.Kind == PointedKind.Player);
        }
    }

    /// <summary>Whether a place is on the open bag, on what is open beside it, or on the rows in its place.</summary>
    /// <param name="places">All that can be pointed at in the open bag, or null for nothing.</param>
    /// <param name="marks">What is on the screen.</param>
    /// <param name="at">The place.</param>
    public static bool IsOnWindow(BagPlaces? places, IEnumerable<GuiMark> marks, Vector2 at)
    {
        if (places is not null)
        {
            return places.Covers(at.X, at.Y);
        }

        var rows = marks.Where(m => m.Part == GuiPart.Bag).Select(m => m.Box).ToList();
        return rows.Count > 0 && rows.Aggregate((a, b) => a.Merge(b)).HasPoint(at);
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

    // Moves a part up until none of it stands on or beside the other: off the lowest of it can be onto the next.
    private void KeepOff(GuiPart part, GuiPart other)
    {
        var others = marks.Where(m => m.Part == other).Select(m => m.Box.Grow(sizes.PartGap)).ToList();
        for (var over = TooLow(); over > 0; over = TooLow())
        {
            var up = new Vector2(0, MathF.Ceiling(over));
            for (var i = 0; i < marks.Count; i++)
            {
                if (marks[i].Part == part)
                {
                    marks[i] = marks[i] with { Box = marks[i].Box with { Position = marks[i].Box.Position - up } };
                }
            }
        }

        float TooLow() => marks.Where(m => m.Part == part)
            .SelectMany(m => others.Where(o => o.Intersects(m.Box)).Select(o => m.Box.End.Y - o.Position.Y))
            .DefaultIfEmpty(0).Max();
    }

    // Four corners round the target: they reach for each other as the lock fills, and meet when it is full.
    private void Target(GuiItem item, bool alt)
    {
        const GuiPart Part = GuiPart.Target;
        var box = target;
        marks.AddRange(Corners(Part, box, box.Size * 0.5f * Math.Clamp(item.Progress ?? 0, GuiStyle.LeastCorner, 1f)));

        var lines = Lines(item.Why).ToList();

        // What it is behind comes after how good the lock is, on the same line.
        var first = Width(item.Title, GuiText.Title);
        var firstWithFacts = first + (item.Facts.Count == 0 ? 0 : sizes.WordGap + FactsWidth(item.Facts));
        var width = lines.Select(l => LineWidth(l.Line)).Append(firstWithFacts).Max();
        var after = box.End.X + sizes.KeyGap;
        var toTheRight = after + width <= sizes.Window.X - sizes.EdgeX;
        var y = Math.Clamp(box.Position.Y, sizes.EdgeY, sizes.CardTop);
        float At(float wide) => toTheRight ? after : box.Position.X - sizes.KeyGap - wide;
        var title = sizes.LineOf(GuiText.Title);

        // One who is seen high up in a narrow window has the words under what is said at the top.
        var words = new Rect2(At(width), y, width, title + (sizes.LineOf(GuiText.Small) * lines.Count));
        y = marks.Where(m => m.Part is GuiPart.Notice or GuiPart.Word && m.Box.Intersects(words)).Select(m => m.Box.End.Y + sizes.PartGap).Append(y).Max();
        Words(Part, "title", item.Title, At(firstWithFacts), y + (title / 2), GuiText.Title);
        Facts(Part, item.Facts, At(firstWithFacts) + first + sizes.WordGap, y + (title / 2), "cover ");
        foreach (var (line, i) in lines)
        {
            Sentence(Part, Why(i), line, At(LineWidth(line)), y + title + (sizes.LineOf(GuiText.Small) * (i + 0.5f)));
        }

        if (alt)
        {
            RestingAlt(Part, At(RestingAltWidth()), y + title + (sizes.KeyHeight(GuiText.RestingKey) / 2));
        }
    }

    // Four short corners round what is marked: the person's in the target's white, the thing's dimmed. They stand in the world: a corner that comes under a window that is open is not
    // there. Nor is one that comes on words or a key, for what lies near is often beside its own card, and the card is read first; but where that would leave fewer than two, the frame grows past the words.
    private void Marked(bool isPerson)
    {
        var box = isPerson ? target : markedAt;
        if (!box.HasArea())
        {
            return;
        }

        var arm = (box.Size * 0.5f * GuiStyle.LeastCorner).Max(Vector2.One * sizes.SmallGap).Round();
        var read = marks.Where(m => m is WordsMark or KeyMark && !IsOnWindow(places, marks, m.Box.GetCenter())).Select(m => m.Box.Grow(sizes.SmallGap)).ToList();
        var frame = MarkedFrame.PastWords(
            (box.Position.X, box.Position.Y, box.Size.X, box.Size.Y), (arm.X, arm.Y), sizes.SmallGap, (sizes.Window.X, sizes.Window.Y),
            [.. read.Select(r => (r.Position.X, r.Position.Y, r.Size.X, r.Size.Y))], (x, y) => IsOnWindow(places, marks, new Vector2(x, y)));
        box = new Rect2(frame.Left, frame.Top, frame.Right - frame.Left, frame.Bottom - frame.Top);
        marks.AddRange([.. CornersRound(box).Where(c => IsBesideWindows(c) && IsClearOfWords(c))]);

        IEnumerable<CornerMark> CornersRound(Rect2 round) => Corners(GuiPart.Marked, round, arm, isPerson ? "person's corner " : "thing's corner ", isPerson ? GuiTone.White : GuiTone.Dimmed);

        bool IsBesideWindows(CornerMark corner) => !new[] { corner.From, corner.Corner, corner.To }.Any(at => IsOnWindow(places, marks, at));

        bool IsClearOfWords(CornerMark corner) => !read.Exists(r => r.Intersects(corner.Box));
    }

    private static IEnumerable<CornerMark> Corners(GuiPart part, Rect2 box, Vector2 arm, string named = "corner ", GuiTone tone = GuiTone.White)
    {
        foreach (var (name, right, down) in new[] { ("a", false, false), ("b", true, false), ("c", true, true), ("d", false, true) })
        {
            var corner = (box.Position + new Vector2(right ? box.Size.X : 0, down ? box.Size.Y : 0)).Round();
            var (from, to) = ((corner + new Vector2(right ? -arm.X : arm.X, 0)).Round(), (corner + new Vector2(0, down ? -arm.Y : arm.Y)).Round());
            yield return new CornerMark(part, named + name, Around(from, corner, to), tone, from, corner, to) { Shadow = GuiStyle.ShadowOfMarks };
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

    private static string Why(int line) => "why " + line.ToString(CultureInfo.InvariantCulture);

    // White as far as it has come, pale where it stood just now, and weak from there on. The pale piece stands out of the line to both sides, or
    // nobody would see it: it is a few pixels long, on sand that is as light. It is always there, without a size when nothing has gone: a mark that
    // is new comes by degrees, and half of its time would be over before it was seen.
    private void Progress(GuiPart part, Rect2 box, float share, float? pale = null, float? paleNow = null)
    {
        var (reached, stood, over) = SuitLine.PieceOf(box.Size.X, box.Size.Y, share, pale, paleNow);
        var gone = new Rect2(box.Position.X + reached, box.Position.Y, stood - reached, box.Size.Y);
        marks.Add(new LineMark(part, "progress", box with { Size = new Vector2(reached, box.Size.Y) }, GuiTone.White) { Shadow = GuiStyle.ShadowOfMarks });
        marks.Add(new LineMark(part, "progress gone", gone.GrowIndividual(0, over, 0, over), GuiTone.Gone) { Shadow = GuiStyle.ShadowOfMarks });
        marks.Add(new LineMark(
            part, "progress left", new Rect2(box.Position.X + stood, box.Position.Y, box.Size.X - stood, box.Size.Y), GuiTone.Unreached)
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

    // What is clicked and has no key: its word in a key's outline, as wide as the word needs, with corners round it while the pointer is
    // on it. It is never orange, which is a key's to press now.
    private void Button(GuiPart part, string name, string word, Vector2 at, bool isOn)
    {
        Key(part, name, word, at, GuiText.Key, GuiTone.White);
        if (isOn)
        {
            marks.AddRange(Corners(part, new Rect2(at, new Vector2(KeyWidth(word, GuiText.Key), KeyHeight(GuiText.Key))).Grow(sizes.SmallGap), Vector2.One * sizes.PartGap, name + " corner "));
        }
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

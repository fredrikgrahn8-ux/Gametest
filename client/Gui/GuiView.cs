using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Draws what <see cref="GuiNow"/> says is on the screen, and nothing else. What is new comes and what is gone goes in
/// less than a fifth of a second; what only changes its words changes at once. It takes no clicks and no keys, and says only what is where.
/// </summary>
public partial class GuiView : Control
{
    private readonly Dictionary<(GuiPart Part, string Name), Shown> shown = [];
    private readonly HashSet<GuiPart> hidden = [];

    private IReadOnlyList<GuiItem> items = [];
    private Rect2 target;
    private Rect2 marked;
    private BagPlaces? places;
    private IReadOnlyList<GuiMark> laid = [];
    private (string Says, Vector2 At)? pointed;
    private (string Says, Vector2 At)? hangs;
    private Control veil = null!;
    private BackBufferCopy world = null!;
    private Control shadow = null!;
    private SubViewport shape = null!;
    private SubViewport marksAlone = null!;
    private Control shaped = null!;
    private Control marksLayer = null!;
    private Control ink = null!;
    private IReadOnlyList<Rect2> shadowOver = [];
    private StartNow? start;
    private bool moving;

    /// <summary>A mark on its way in or out.</summary>
    private sealed class Shown(GuiMark mark)
    {
        public GuiMark Mark { get; set; } = mark;

        public bool Wanted { get; set; } = true;

        public float Alpha { get; set; }
    }

    /// <summary>Whether things come and go at once: for one who has asked their system for less motion, and for stills.</summary>
    public bool Still { get; set; } = DisplayServer.AccessibilityShouldReduceAnimation() == 1;

    /// <summary>Whether the words are left out and all else drawn: what lies behind the words, for the measuring.</summary>
    internal bool WithoutWords
    {
        get;
        set
        {
            field = value;
            ink.QueueRedraw();
        }
    }

    /// <summary>Whether only the shadow is drawn, for the measuring.</summary>
    internal bool WithoutInk
    {
        get => !ink.Visible;
        set => ink.Visible = !value;
    }

    /// <summary>Whether the shadow is left out, for the measuring.</summary>
    internal bool WithoutShadow
    {
        get => !shadow.Visible;
        set => shadow.Visible = world.Visible = !value;
    }

    /// <summary>Whether the player's own figure stands in the right half: the card is then on its other side.</summary>
    internal bool FigureIsRight
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Place();
            }
        }
    }

    /// <summary>The squares of the open bag have come, gone or moved.</summary>
    internal event Action? SquaresMove;

    /// <summary>All that can be pointed at in the open bag, or null for nothing.</summary>
    internal BagPlaces? Places => places;

    /// <summary>What the pointer in the open bag is on, by <see cref="Spots"/>, or null for none of its places.</summary>
    internal int? PointsAt
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Place();
            }
        }
    }

    /// <summary>The marks that are on the screen or on their way there.</summary>
    internal IEnumerable<GuiMark> Marks => shown.Values.Where(s => s.Wanted && !hidden.Contains(s.Mark.Part)).Select(s => s.Mark);

    /// <summary>The marks that are on their way out.</summary>
    internal IEnumerable<GuiMark> Going => shown.Values.Where(s => !s.Wanted).Select(s => s.Mark);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        // The marks alone give the shadow its shape, in two small pictures that are drawn when something changes.
        shape = new SubViewport { TransparentBg = true, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(shape);
        marksAlone = new SubViewport { TransparentBg = true, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        shape.AddChild(marksAlone);
        marksLayer = Layer(DrawMarksAlone, marksAlone);
        shaped = Layer(DrawShape, shape);

        veil = Layer(DrawVeil);
        world = new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Rect };
        AddChild(world);
        shadow = Layer(DrawShadow);
        ink = Layer(DrawInk);
        Resized += Place;
        Place();
    }

    /// <summary>Shows these items from now on. It may be called every frame: the same items cost nothing.</summary>
    /// <param name="now">The items, as <see cref="GuiNow.Of"/> gives them.</param>
    /// <param name="targetAt">Where the target is seen, in the view's pixels.</param>
    /// <param name="markedAt">Where the marked thing is seen.</param>
    public void Show(IReadOnlyList<GuiItem> now, Rect2 targetAt = default, Rect2 markedAt = default)
    {
        ArgumentNullException.ThrowIfNull(now);
        if (target == targetAt && marked == markedAt && Same(items, now))
        {
            return;
        }

        items = now;
        target = targetAt;
        marked = markedAt;
        Place();
    }

    /// <summary>What is at a place, by <see cref="Spots"/>, or null for nothing that can be pointed at.</summary>
    /// <param name="at">The place, in the view's pixels.</param>
    internal int? SlotAt(Vector2 at) => places?.SpotAt(at.X, at.Y);

    /// <summary>Whether a place is on the open bag, on what is open beside it, or on the rows in its place.</summary>
    /// <param name="at">The place, in the view's pixels.</param>
    internal bool IsOnWindow(Vector2 at) => GuiLayout.IsOnWindow(places, Marks, at);

    /// <summary>Shows what the pointer in the world is on, beside it. The rest is not laid out anew for it: the pointer moves in every picture.</summary>
    /// <param name="says">The words, in one line or two; null for none.</param>
    /// <param name="at">Where the pointer is, in the view's pixels.</param>
    /// <returns>Whether the words are on the screen.</returns>
    internal bool ShowPointed(string? says, Vector2 at)
    {
        (string Says, Vector2 At)? now = says is null ? null : (says, at.Round());
        if (now != pointed)
        {
            pointed = now;
            Put();
        }

        return Marks.Any(m => m.Part == GuiPart.Pointed);
    }

    /// <summary>Shows what hangs at the pointer, over all else. The rest is not laid out anew for it either.</summary>
    /// <param name="says">The words, in one line; null for nothing.</param>
    /// <param name="at">Where the pointer is, in the view's pixels.</param>
    internal void ShowHangs(string? says, Vector2 at)
    {
        (string Says, Vector2 At)? now = says is null ? null : (says, at.Round());
        if (now != hangs)
        {
            hangs = now;
            Put();
        }
    }

    /// <summary>Shows the start's screen from now on, over all of the window, and no items.</summary>
    /// <param name="now">How far it has come.</param>
    internal void ShowStart(StartNow now)
    {
        start = now;
        Place();
    }

    /// <summary>Leaves out these parts, for the measuring.</summary>
    internal void LeaveOut(params GuiPart[] parts)
    {
        hidden.Clear();
        hidden.UnionWith(parts);
        Redraw();
    }

    public override void _Process(double delta)
    {
        if (!moving)
        {
            return;
        }

        moving = false;
        var step = Still ? 1f : (float)delta / GuiStyle.ComeAndGoSeconds;
        foreach (var (key, mark) in shown.ToList())
        {
            mark.Alpha = Mathf.MoveToward(mark.Alpha, mark.Wanted ? 1f : 0f, step);
            if (!mark.Wanted && mark.Alpha <= 0)
            {
                shown.Remove(key);
            }

            moving |= mark.Alpha < 1f && (mark.Wanted || mark.Alpha > 0);
        }

        Redraw();
    }

    // The facts are a list, which is not compared by what is in it.
    private static bool Same(IReadOnlyList<GuiItem> before, IReadOnlyList<GuiItem> now) =>
        before.Count == now.Count
        && before.Zip(now).All(p => p.First.Facts.SequenceEqual(p.Second.Facts) && p.First with { Facts = p.Second.Facts } == p.Second);

    private Control Layer(Action draw, Node? on = null)
    {
        var layer = new Control { MouseFilter = MouseFilterEnum.Ignore };
        layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        layer.Draw += draw;
        (on ?? this).AddChild(layer);
        return layer;
    }

    private void Place()
    {
        if (ink is null || Size.X < 1 || Size.Y < 1)
        {
            return;
        }

        var before = places;
        if (start is { } from)
        {
            (laid, places) = (GuiLayout.OfStart(Size, from), null);
        }
        else
        {
            (laid, places) = GuiLayout.Of(items, Size, target, marked, FigureIsRight, PointsAt);
        }

        if (BagPlaces.HaveMoved(before, places))
        {
            SquaresMove?.Invoke();
        }

        Put();
    }

    private void Put()
    {
        if (ink is null || Size.X < 1 || Size.Y < 1)
        {
            return;
        }

        var marks = pointed is { } on && start is null ? [.. laid, .. GuiLayout.OfPointed(on.Says, on.At, Size, laid)] : laid;
        marks = hangs is { } part && start is null ? [.. marks, .. GuiLayout.OfHanging(part.Says, part.At, Size)] : marks;
        Leave(marks);
        foreach (var mark in marks)
        {
            if (shown.TryGetValue((mark.Part, mark.Name), out var there))
            {
                there.Mark = mark;
                there.Wanted = true;
            }
            else
            {
                shown.Add((mark.Part, mark.Name), new Shown(mark));
            }
        }

        moving = true;
        if (Still)
        {
            _Process(0);
        }
        else
        {
            Redraw();
        }
    }

    // What is gone fades, but never through what comes in its place: then it is away before that is seen. What the pointer was on goes at once.
    private void Leave(IReadOnlyList<GuiMark> marks)
    {
        var names = marks.Select(m => (m.Part, m.Name)).ToHashSet();
        var parts = marks.Select(m => m.Part).ToHashSet();
        foreach (var (key, mark) in shown.Where(s => !names.Contains(s.Key)).ToList())
        {
            mark.Wanted = false;
            if (key.Part == GuiPart.Pointed || parts.Contains(key.Part) || marks.Any(m => m.Box.Intersects(mark.Mark.Box)))
            {
                shown.Remove(key);
            }
        }
    }

    private void Redraw()
    {
        if (ink is null)
        {
            return;
        }

        var sizes = new GuiSizes(Size);
        var around = Seen().Where(HasShadow).Select(s => s.Mark.Box).ToList();
        shadowOver =
        [
            .. ShadowGroups.Of([.. around.Select(b => (b.Position.X, b.Position.Y, b.Size.X, b.Size.Y))], sizes.ShadowReach, (Size.X, Size.Y))
                .Select(g => new Rect2(g.Left, g.Top, g.Right - g.Left, g.Bottom - g.Top)),
        ];

        // Only what the shadow looks at is copied for it.
        world.Rect = shadowOver.Count == 0 ? default : shadowOver.Aggregate((a, b) => a.Merge(b)).Grow(sizes.ShadowLooksRound);
        if (around.Count > 0)
        {
            marksAlone.Size = (Vector2I)Size.Round();
            shape.Size = (Vector2I)(Size / 2).Ceil();
            shaped.Material = GuiStyle.ShadowShapeMaterial(sizes, marksAlone.GetTexture());
            marksLayer.QueueRedraw();
            shaped.QueueRedraw();
            marksAlone.RenderTargetUpdateMode = shape.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }

        shadow.Material = GuiStyle.ShadowMaterial(sizes);
        veil.QueueRedraw();
        shadow.QueueRedraw();
        ink.QueueRedraw();
    }

    private IEnumerable<Shown> Seen() => shown.Values.Where(s => !hidden.Contains(s.Mark.Part));

    private static float Eased(float share) => Mathf.SmoothStep(0, 1, share);

    // The world behind the open bag, which has no shadow of its own, and behind the start's screen, of which nothing is seen.
    private void DrawVeil()
    {
        if (start is { } from)
        {
            veil.DrawRect(new Rect2(Vector2.Zero, Size), GuiStyle.Dark(from.Strength));
        }

        var bag = Seen().Where(s => s.Mark.Part == GuiPart.Bag).Select(s => s.Alpha).DefaultIfEmpty(0).Max();
        if (bag > 0)
        {
            veil.DrawRect(new Rect2(Vector2.Zero, Size), GuiStyle.Dark(GuiStyle.BagVeil * Eased(bag)));
        }
    }

    // The bag has its veil instead.
    private static bool HasShadow(Shown it) => it.Mark.Shadow > 0 && it.Mark.Part != GuiPart.Bag;

    private void DrawShadow()
    {
        foreach (var over in shadowOver)
        {
            shadow.DrawTextureRectRegion(shape.GetTexture(), over, new Rect2(over.Position / 2, over.Size / 2));
        }
    }

    // The shape is drawn half as large as the window.
    private void DrawShape()
    {
        foreach (var over in shadowOver)
        {
            shaped.DrawRect(new Rect2(over.Position / 2, over.Size / 2), GuiStyle.ShadowOf(1));
        }
    }

    // A hollow key is dark inside too, so that its name is read on any ground.
    private void DrawMarksAlone()
    {
        var sizes = new GuiSizes(Size);
        foreach (var it in Seen().Where(HasShadow))
        {
            var colour = GuiStyle.ShadowOf(it.Mark.Shadow * Eased(it.Alpha));
            switch (it.Mark)
            {
                case WordsMark words:
                    marksLayer.DrawString(GuiStyle.Typeface(words.Text), Foot(words), words.Words, HorizontalAlignment.Left, -1, words.Pixels, colour);
                    break;
                case KeyMark key:
                    GuiStyle.DrawKeyShape(marksLayer, key.Box, colour);
                    if (key.Tone != GuiTone.Now)
                    {
                        // As much smaller as the shadow makes it larger.
                        GuiStyle.DrawKeyShape(marksLayer, key.Box.Grow(-sizes.Shadow.X), GuiStyle.ShadowOf(Eased(it.Alpha)));
                    }

                    break;
                case DotMark dot:
                    marksLayer.DrawCircle(dot.Box.GetCenter(), dot.Box.Size.X / 2, colour, true, -1, true);
                    break;
                case LineMark line:
                    marksLayer.DrawRect(line.Box, colour);
                    break;
                case ArrowMark arrow:
                    marksLayer.DrawColoredPolygon([arrow.From, arrow.Tip, arrow.To], colour);
                    break;
                case CornerMark corner:
                    marksLayer.DrawPolyline([corner.From, corner.Corner, corner.To], colour, sizes.Line, true);
                    break;
            }
        }
    }

    private void DrawInk()
    {
        var sizes = new GuiSizes(Size);

        // The words last: a key's name stands on the key. A question lies over all of it, on its own ground.
        foreach (var it in Seen().OrderBy(s => s.Mark.OnTop).ThenByDescending(s => s.Mark is VeilMark).ThenBy(s => s.Mark is WordsMark))
        {
            var alpha = Eased(it.Alpha) * (start?.Strength ?? 1);
            var colour = GuiStyle.Of(it.Mark.Tone, alpha);
            switch (it.Mark)
            {
                case WordsMark words when !WithoutWords:
                    ink.DrawString(GuiStyle.Typeface(words.Text), Foot(words), words.Words, HorizontalAlignment.Left, -1, words.Pixels, colour);
                    break;
                case KeyMark key:
                    GuiStyle.DrawKey(ink, key.Box, key.Tone, sizes.KeyLine, alpha);
                    break;
                case LineMark line:
                    ink.DrawRect(line.Box, colour);
                    break;
                case VeilMark ground:
                    ink.DrawRect(ground.Box, GuiStyle.Dark(GuiStyle.AsksVeil * alpha));
                    break;
                case DotMark dot:
                    var radius = dot.Box.Size.X / 2;
                    ink.DrawCircle(
                        dot.Box.GetCenter(), dot.Filled ? radius : radius - (sizes.KeyLine / 2), colour, dot.Filled, dot.Filled ? -1 : sizes.KeyLine, true);
                    break;
                case CornerMark corner:
                    ink.DrawPolyline([corner.From, corner.Corner, corner.To], colour, sizes.Line, true);
                    break;
                case ArrowMark arrow:
                    ink.DrawColoredPolygon([arrow.From, arrow.Tip, arrow.To], colour);
                    break;
            }
        }
    }

    private static Vector2 Foot(WordsMark words) =>
        new(words.Box.Position.X, words.Box.Position.Y + MathF.Round(words.Pixels * GuiStyle.CapShare));
}

using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// Draws what <see cref="GuiNow"/> says is on the screen, and nothing else. What is new comes and what is gone goes in
/// less than a fifth of a second; what only changes its words changes at once. It takes no clicks and no keys.
/// </summary>
public partial class GuiView : Control
{
    private readonly Dictionary<(GuiPart Part, string Name), Shown> shown = [];
    private readonly Dictionary<GuiPart, (BackBufferCopy World, ColorRect Shade)> shades = [];
    private readonly HashSet<GuiPart> hidden = [];

    private IReadOnlyList<GuiItem> items = [];
    private Rect2 target;
    private ColorRect veil = null!;
    private Control ink = null!;
    private bool moving;

    /// <summary>A mark on its way in or out.</summary>
    private sealed class Shown(GuiMark mark)
    {
        public GuiMark Mark { get; set; } = mark;

        public bool Wanted { get; set; } = true;

        public float Alpha { get; set; }
    }

    /// <summary>Where the target is seen, in the view's pixels.</summary>
    public Rect2 TargetAt
    {
        get => target;
        set
        {
            if (target != value)
            {
                target = value;
                Place();
            }
        }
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
            Redraw();
        }
    }

    /// <summary>Whether only the darkening is drawn, for the measuring.</summary>
    internal bool WithoutInk
    {
        get => !ink.Visible;
        set => ink.Visible = !value;
    }

    /// <summary>Whether the darkening is left out, for the measuring.</summary>
    internal bool WithoutShade
    {
        get;
        set
        {
            field = value;
            Redraw();
        }
    }

    /// <summary>The marks that are on the screen or on their way there.</summary>
    internal IEnumerable<GuiMark> Marks => shown.Values.Where(s => s.Wanted && !hidden.Contains(s.Mark.Part)).Select(s => s.Mark);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        veil = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(veil);
        var shader = new Shader { Code = GuiStyle.ShadeShader };
        foreach (var part in Enum.GetValues<GuiPart>())
        {
            var shade = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Visible = false, Material = new ShaderMaterial { Shader = shader } };
            var world = new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Rect, Visible = false };
            shades.Add(part, (world, shade));
            AddChild(world);
            AddChild(shade);
        }

        ink = new Control { MouseFilter = MouseFilterEnum.Ignore };
        ink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ink.Draw += DrawInk;
        AddChild(ink);
        Resized += Place;
        Place();
    }

    /// <summary>Shows these items from now on.</summary>
    /// <param name="now">The items, as <see cref="GuiNow.Of"/> gives them.</param>
    public void Show(IReadOnlyList<GuiItem> now)
    {
        ArgumentNullException.ThrowIfNull(now);
        items = now;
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

    private void Place()
    {
        if (ink is null || Size.X < 1 || Size.Y < 1)
        {
            return;
        }

        // The same items can be shown again every frame; that costs a layout and no drawing.
        var marks = GuiLayout.Of(items, Size, target);
        var names = marks.Select(m => (m.Part, m.Name)).ToHashSet();
        var changed = false;
        foreach (var (key, mark) in shown)
        {
            changed |= mark.Wanted && !names.Contains(key);
            mark.Wanted &= names.Contains(key);
        }

        foreach (var mark in marks)
        {
            if (!shown.TryGetValue((mark.Part, mark.Name), out var there))
            {
                there = new Shown(mark) { Wanted = false };
                shown.Add((mark.Part, mark.Name), there);
            }

            changed |= !there.Wanted || there.Mark != mark;
            there.Mark = mark;
            there.Wanted = true;
        }

        if (!changed)
        {
            return;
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

    private void Redraw()
    {
        if (ink is null)
        {
            return;
        }

        var bag = shown.Values.Where(s => s.Mark.Part == GuiPart.Bag && !hidden.Contains(GuiPart.Bag)).Select(s => s.Alpha).DefaultIfEmpty(0).Max();
        veil.Visible = bag > 0;
        veil.Color = GuiStyle.Dark(GuiStyle.BagVeil * Eased(bag));
        var shape = GuiStyle.ShadeQuiet.Towards(GuiStyle.ShadeFull, Eased(MoreToRead()));
        foreach (var (part, (world, shade)) in shades)
        {
            // The veil is the bag's darkening.
            Darken(world, shade, shape, WithoutShade || part == GuiPart.Bag || hidden.Contains(part)
                ? []
                : [.. shown.Values.Where(s => s.Mark.Part == part && s.Mark.Shade > 0 && s.Alpha > 0).Take(GuiStyle.ShadesMost)]);
        }

        ink.QueueRedraw();
    }

    // Whether the abilities are unfolded or two things have words at once; on its way there, how far.
    private float MoreToRead()
    {
        var unfolded = shown.Values.Where(s => s.Mark is WordsMark { Text: GuiText.Name or GuiText.QuietName }).Select(s => s.Alpha);
        var second = shown.Values
            .Where(s => s.Mark is WordsMark && s.Mark.Part is GuiPart.Doing or GuiPart.Notice or GuiPart.Target)
            .GroupBy(s => s.Mark.Part, s => s.Alpha)
            .Select(part => part.Max())
            .OrderDescending()
            .Skip(1);
        return unfolded.Concat(second.Take(1)).DefaultIfEmpty(0).Max();
    }

    private void Darken(BackBufferCopy world, ColorRect shade, GuiShade shape, List<Shown> marks)
    {
        shade.Visible = world.Visible = marks.Count > 0;
        if (marks.Count == 0)
        {
            return;
        }

        var sizes = new GuiSizes(Size);
        var around = marks.Select(m => m.Mark.Box).Aggregate((a, b) => a.Merge(b)).Grow(sizes.ShadeReach);
        shade.Position = around.Position;
        shade.Size = around.Size;

        // Only what the darkening looks at is copied for it.
        world.Rect = around.Grow(sizes.ShadeBlur);
        shade.Color = GuiStyle.Dark(1);
        var material = (ShaderMaterial)shade.Material;
        material.SetShaderParameter("tone", GuiStyle.Dark(1));
        material.SetShaderParameter("extent", around.Size);
        material.SetShaderParameter("boxes", marks.Select(m => Centred(m.Mark.Box, around.Position)).ToArray());
        material.SetShaderParameter("strengths", marks.Select(m => m.Mark.Shade * Eased(m.Alpha)).ToArray());
        material.SetShaderParameter("count", marks.Count);
        material.SetShaderParameter("half_way", shape.HalfWay * sizes.Scale);
        material.SetShaderParameter("softness", shape.Softness * sizes.Scale);
        material.SetShaderParameter("melt", shape.Melt * sizes.Scale);
        material.SetShaderParameter("lightest", GuiStyle.LightestBehindWords);
        material.SetShaderParameter("blur", sizes.ShadeBlur);
    }

    private static Vector4 Centred(Rect2 box, Vector2 origin)
    {
        var centre = box.GetCenter() - origin;
        return new Vector4(centre.X, centre.Y, box.Size.X / 2, box.Size.Y / 2);
    }

    private static float Eased(float share) => share * share * (3 - (2 * share));

    private void DrawInk()
    {
        var sizes = new GuiSizes(Size);
        // The words last: a key's name stands on the key.
        foreach (var it in shown.Values.Where(s => !hidden.Contains(s.Mark.Part)).OrderBy(s => s.Mark is WordsMark))
        {
            var alpha = Eased(it.Alpha);
            var colour = GuiStyle.Of(it.Mark.Tone, alpha);
            switch (it.Mark)
            {
                case WordsMark words when !WithoutWords:
                    var foot = new Vector2(words.Box.Position.X, words.Box.Position.Y + MathF.Round(words.Pixels * GuiLayout.CapShare));
                    ink.DrawString(GuiStyle.Typeface(words.Text), foot, words.Words, HorizontalAlignment.Left, -1, words.Pixels, colour);
                    break;
                case KeyMark key:
                    GuiStyle.DrawKey(ink, key.Box, key.Tone, sizes.KeyLine, alpha);
                    break;
                case LineMark line:
                    ink.DrawRect(line.Box, colour);
                    break;
                case DotMark dot:
                    var radius = dot.Box.Size.X / 2;
                    ink.DrawCircle(
                        dot.Box.GetCenter(), dot.Filled ? radius : radius - (sizes.KeyLine / 2), colour, dot.Filled, dot.Filled ? -1 : sizes.KeyLine, true);
                    break;
                case CornerMark corner:
                    ink.DrawPolyline([corner.From, corner.Corner, corner.To], colour, sizes.Line, true);
                    break;
            }
        }
    }
}

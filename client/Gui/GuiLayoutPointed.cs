using Godot;

namespace Gametest.Client.Gui;

/// <summary>What the pointer in the world is on: its words beside the pointer.</summary>
internal sealed partial class GuiLayout
{
    private static readonly bool[] Either = [true, false];

    // Under before over and right before left. First where no corner is in the way, next to the pointer or up to two lines off, past the corners round what is low; and then where one is.
    private static readonly (bool IsClear, int LinesOff, bool IsUnder, bool IsRight)[] BesidePointer =
    [
        .. from linesOff in new[] { 0, 1, 2 } from isUnder in Either from isRight in Either select (true, linesOff, isUnder, isRight),
        .. from isUnder in Either from isRight in Either select (false, 0, isUnder, isRight),
    ];

    /// <summary>
    /// The words beside the pointer: at its right, or where the window ends there at its left; under its tip, or over it; always inside the window, and never on other words, nor half under the question. Where they
    /// can stand nowhere so there are none: what stands there in their way is read first. Clear of the corners round what is marked where there is such a place.
    /// </summary>
    /// <param name="says">The words, in one line or two.</param>
    /// <param name="at">Where the tip of the pointer is.</param>
    /// <param name="window">The view's size.</param>
    /// <param name="others">All else that is on the screen.</param>
    public static IReadOnlyList<GuiMark> OfPointed(string says, Vector2 at, Vector2 window, IReadOnlyList<GuiMark> others)
    {
        var layout = new GuiLayout(window, default, false);
        var sizes = layout.sizes;
        var lines = says.Split('\n');
        var (wide, line) = (lines.Max(l => layout.Width(l, GuiText.Small)), sizes.LineOf(GuiText.Small));
        var size = new Vector2(wide, line * lines.Length);
        var inside = new Rect2(Vector2.Zero, window).Grow(-sizes.SmallGap);
        var corners = others.OfType<CornerMark>().Where(c => c.Part != GuiPart.Bag)
            .SelectMany(c => new[] { c.From, c.To }.Select(end => new Rect2(c.Corner, Vector2.Zero).Expand(end).Grow(sizes.SmallGap))).ToList();
        foreach (var (isClear, linesOff, isUnder, isRight) in BesidePointer.Where(p => p.LinesOff == 0 || corners.Count > 0))
        {
            var off = (sizes.Arrow.Y / 2) + (linesOff * line);
            var corner = new Vector2(
                isRight ? at.X + sizes.Arrow.X + sizes.SmallGap : at.X - sizes.SmallGap - size.X,
                isUnder ? at.Y + off : at.Y - off - size.Y);
            var box = new Rect2(corner.X, Math.Clamp(corner.Y, inside.Position.Y, Math.Max(inside.Position.Y, inside.End.Y - size.Y)), size);
            if (box.Position.X < inside.Position.X || box.End.X > inside.End.X || others.Any(o => o is WordsMark or KeyMark or VeilMark && o.Box.Grow(sizes.SmallGap).Intersects(box))
                || (isClear && corners.Exists(c => c.Intersects(box))))
            {
                continue;
            }

            for (var i = 0; i < lines.Length; i++)
            {
                layout.Words(GuiPart.Pointed, i == 0 ? "name" : $"line {i}", lines[i], box.Position.X, box.Position.Y + (line * (i + 0.5f)), GuiText.Small, GuiTone.White);
            }

            return layout.marks;
        }

        return [];
    }

    /// <summary>
    /// What hangs at the pointer, on a ground of its own beside the arrow and its dot, over whatever stands there: at its right, or where the window ends there at its left, and
    /// always inside the window.
    /// </summary>
    /// <param name="says">The words, in one line.</param>
    /// <param name="at">Where the tip of the pointer is.</param>
    /// <param name="window">The view's size.</param>
    public static IReadOnlyList<GuiMark> OfHanging(string says, Vector2 at, Vector2 window)
    {
        var layout = new GuiLayout(window, default, false);
        var sizes = layout.sizes;
        var inside = new Rect2(Vector2.Zero, window).Grow(-sizes.SmallGap);
        var size = new Vector2(layout.Width(says, GuiText.Small), sizes.LineOf(GuiText.Small)) + (2 * sizes.SmallGap * Vector2.One);
        var right = at.X + sizes.Arrow.X + sizes.Dot + sizes.SmallGap;
        var corner = new Vector2(right + size.X <= inside.End.X ? right : at.X - sizes.SmallGap - size.X, Math.Clamp(at.Y + (sizes.Arrow.Y / 2), inside.Position.Y, inside.End.Y - size.Y)).Round();
        layout.marks.Add(new VeilMark(GuiPart.Pointed, "hangs ground", new Rect2(corner, size)));
        layout.Words(GuiPart.Pointed, "hangs", says, corner.X + sizes.SmallGap, corner.Y + (size.Y / 2), GuiText.Small, GuiTone.White, 0);
        layout.ToTheTop(0);
        return layout.marks;
    }
}

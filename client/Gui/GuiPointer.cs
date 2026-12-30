using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The machine's own pointer in the interface's shape: the white arrow, and the arrow with a dot while it holds something. The machine draws
/// it, so there is one and not two, and it does not come after the hand when a picture takes long.
/// </summary>
internal static class GuiPointer
{
    private static Vector2 drawnFor;
    private static (Image Free, Image Holding)? drawn;
    private static bool holding;

    /// <summary>Gives the pointer its shape in a window of this size. It is drawn once for each size.</summary>
    /// <param name="window">The window's size.</param>
    public static void Shape(Vector2 window)
    {
        if (window == drawnFor || window.X < 1 || window.Y < 1)
        {
            return;
        }

        drawnFor = window;
        drawn = (Picture(window, false), Picture(window, true));
        Give();
    }

    /// <summary>Shows whether the pointer holds something.</summary>
    /// <param name="holds">Whether it does.</param>
    public static void Held(bool holds)
    {
        if (holds != holding)
        {
            holding = holds;
            Give();
        }
    }

    /// <summary>Where the arrow's tip is in the picture.</summary>
    /// <param name="window">The window's size.</param>
    internal static Vector2 Tip(Vector2 window) => Vector2.One * (new GuiSizes(window).PointerEdge + 1);

    /// <summary>
    /// The picture of one of the two shapes: the arrow as high as the words, and the dot beside its foot. Outside the bag it stands on snow and
    /// on night, so it has the dark edge that a name over a head has.
    /// </summary>
    /// <param name="window">The window's size.</param>
    /// <param name="holds">Whether it holds something.</param>
    internal static Image Picture(Vector2 window, bool holds)
    {
        var sizes = new GuiSizes(window);
        var (tip, radius) = (Tip(window), sizes.Dot / 2);
        Vector2[] arrow = [tip, tip + (Vector2.One * sizes.Arrow.X), tip + new Vector2(0, sizes.Arrow.Y)];
        var dot = tip + new Vector2(sizes.Arrow.X + radius, sizes.Arrow.Y);
        var size = (Vector2I)(dot + (Vector2.One * radius) + tip).Ceil();
        var picture = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgba8);
        for (var y = 0; y < size.Y; y++)
        {
            for (var x = 0; x < size.X; x++)
            {
                var at = new Vector2(x, y) + (Vector2.One / 2);
                var away = holds ? Math.Min(From(arrow, at), at.DistanceTo(dot) - radius) : From(arrow, at);
                var (ink, edge) = (Math.Clamp(0.5f - away, 0, 1), Math.Clamp(0.5f + sizes.PointerEdge - away, 0, 1));
                picture.SetPixel(x, y, GuiStyle.Dark(GuiStyle.BagVeil * edge).Blend(GuiStyle.Of(GuiTone.White, ink)));
            }
        }

        return picture;
    }

    // How far a place is outside a shape, or less than nothing inside it.
    private static float From(Vector2[] shape, Vector2 at)
    {
        var edge = Enumerable.Range(0, shape.Length).Min(i => at.DistanceTo(Geometry2D.GetClosestPointToSegment(at, shape[i], shape[(i + 1) % shape.Length])));
        return Geometry2D.IsPointInPolygon(at, shape) ? -edge : edge;
    }

    private static void Give()
    {
        if (drawn is var (free, withDot))
        {
            Input.SetCustomMouseCursor(holding ? withDot : free, Input.CursorShape.Arrow, Tip(drawnFor));
        }
    }
}

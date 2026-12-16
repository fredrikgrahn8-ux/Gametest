namespace Gametest.Rules;

/// <summary>A rectangle on the desktop in pixels: a window with its borders, or a screen's usable area.</summary>
public readonly record struct ScreenBox(int X, int Y, int Width, int Height);

/// <summary>Keeping a window on its screen.</summary>
public static class WindowFit
{
    /// <summary>
    /// <paramref name="window"/> moved, and if need be shrunk, so that it lies wholly inside
    /// <paramref name="area"/>; unchanged if it already does.
    /// </summary>
    public static ScreenBox Into(ScreenBox window, ScreenBox area)
    {
        var width = Math.Min(window.Width, area.Width);
        var height = Math.Min(window.Height, area.Height);
        var x = Math.Clamp(window.X, area.X, area.X + area.Width - width);
        var y = Math.Clamp(window.Y, area.Y, area.Y + area.Height - height);
        return new ScreenBox(x, y, width, height);
    }
}

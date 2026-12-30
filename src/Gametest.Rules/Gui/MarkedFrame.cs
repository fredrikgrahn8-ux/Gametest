namespace Gametest.Rules.Gui;

/// <summary>Where a frame is in the window: its four edges in pixels.</summary>
/// <param name="Left">Its left edge.</param>
/// <param name="Top">Its top edge.</param>
/// <param name="Right">Its right edge.</param>
/// <param name="Bottom">Its bottom edge.</param>
public readonly record struct FrameEdges(float Left, float Top, float Right, float Bottom);

/// <summary>
/// The frame round what is marked, where words take so many of its corners that it would not be seen. It is reckoned in the whole pixels that the corners are drawn in: what is
/// marked moves by parts of a pixel as the camera does, and frames that are drawn alike are to grow alike.
/// </summary>
public static class MarkedFrame
{
    private const int Sides = 4;

    /// <summary>Where words leave fewer than two corners one side goes out, the one with the shortest way, to where two corners at least are well clear of all that is read and beside the windows; the first of left, top, right and bottom where two are as near.</summary>
    /// <param name="frame">The frame round what is marked: where it begins, and how wide and high it is.</param>
    /// <param name="arm">How long a corner's two arms are, across and down, in whole pixels.</param>
    /// <param name="gap">How far past what is read the corners are to stand.</param>
    /// <param name="window">How wide and high the window is; no side goes out of it.</param>
    /// <param name="read">All that is read, each with the air that no corner is to stand in: where it begins, and how wide and high it is.</param>
    /// <param name="isOnWindow">Whether a place is on a window that is open, from the left and from the top.</param>
    /// <returns>The frame in whole pixels, as it was where two corners stand already, where no words are in the way, and where no one side is enough.</returns>
    public static FrameEdges PastWords(
        (float Left, float Top, float Wide, float High) frame, (float Across, float Down) arm, float gap, (float Wide, float High) window,
        IReadOnlyList<(float Left, float Top, float Wide, float High)> read, Func<float, float, bool> isOnWindow)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(isOnWindow);
        var words = read.Select(r => new FrameEdges(r.Left, r.Top, r.Left + r.Wide, r.Top + r.High)).ToList();
        var whole = Whole(new(frame.Left, frame.Top, frame.Left + frame.Wide, frame.Top + frame.High));
        var (clear, onWords) = CornersOf(whole, arm, words, isOnWindow);
        if (clear >= 2 || onWords == 0)
        {
            return whole;
        }

        // What each side grows is asked of the side itself, in whole pixels: a sum of its place and its length can come out a hair short of where it was.
        return words
            .SelectMany(r => new[]
            {
                whole with { Left = MathF.Floor(r.Left - arm.Across - gap) },
                whole with { Top = MathF.Floor(r.Top - arm.Down - gap) },
                whole with { Right = MathF.Ceiling(r.Right + arm.Across + gap) },
                whole with { Bottom = MathF.Ceiling(r.Bottom + arm.Down + gap) },
            })
            .Select((way, i) => (Way: way, Grows: whole.Left - way.Left + whole.Top - way.Top + way.Right - whole.Right + way.Bottom - whole.Bottom, Side: i % Sides))
            .Where(w => w.Grows > 0 && w.Way.Left >= 0 && w.Way.Top >= 0 && w.Way.Right <= window.Wide && w.Way.Bottom <= window.High && CornersOf(w.Way, arm, words, isOnWindow).Clear >= 2)
            .OrderBy(w => w.Grows).ThenBy(w => w.Side)
            .Select(w => w.Way)
            .FirstOrDefault(whole);
    }

    private static FrameEdges Whole(FrameEdges f) => new(MathF.Round(f.Left), MathF.Round(f.Top), MathF.Round(f.Right), MathF.Round(f.Bottom));

    // Of a frame's corners that are beside the windows, how many are clear of what is read and how many are on it.
    private static (int Clear, int OnWords) CornersOf(FrameEdges f, (float Across, float Down) arm, List<FrameEdges> words, Func<float, float, bool> isOnWindow)
    {
        var (clear, onWords) = (0, 0);
        foreach (var (x, inX) in new[] { (f.Left, f.Left + arm.Across), (f.Right, f.Right - arm.Across) })
        {
            foreach (var (y, inY) in new[] { (f.Top, f.Top + arm.Down), (f.Bottom, f.Bottom - arm.Down) })
            {
                var (left, top, right, bottom) = (Math.Min(x, inX), Math.Min(y, inY), Math.Max(x, inX), Math.Max(y, inY));
                var isRead = words.Exists(r => r.Left < right && left < r.Right && r.Top < bottom && top < r.Bottom);
                if (!isOnWindow(x, y) && !isOnWindow(inX, y) && !isOnWindow(x, inY))
                {
                    (clear, onWords) = isRead ? (clear, onWords + 1) : (clear + 1, onWords);
                }
            }
        }

        return (clear, onWords);
    }
}

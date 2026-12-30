namespace Gametest.Rules.Gui;

/// <summary>
/// Where the shadow behind the words is drawn. Each point of it looks many times at the words near it, so it is drawn only where they are: a name that
/// follows the pointer is drawn anew in every picture, and what lies between it and a notice in the corner is no part of either.
/// </summary>
public static class ShadowGroups
{
    /// <summary>The places the shadow is drawn in: one round each group of words whose shadows meet. No two lie over each other, so nothing is made dark twice.</summary>
    /// <param name="words">Where the words are: where each begins, and how wide and high it is.</param>
    /// <param name="reach">How far from the words a shadow goes.</param>
    /// <param name="window">How wide and high the window is; nothing is drawn outside it.</param>
    /// <returns>The places, in the order of the first words in each; none for no words.</returns>
    public static IReadOnlyList<FrameEdges> Of(
        IReadOnlyList<(float Left, float Top, float Wide, float High)> words, float reach, (float Wide, float High) window)
    {
        ArgumentNullException.ThrowIfNull(words);
        var groups = new List<FrameEdges>();
        foreach (var word in words)
        {
            // What two take together may reach a third that neither did, so it is asked again until it meets none.
            var (all, at) = (new FrameEdges(word.Left - reach, word.Top - reach, word.Left + word.Wide + reach, word.Top + word.High + reach), groups.Count);
            for (var met = groups.FindIndex(g => Meet(g, all)); met >= 0; met = groups.FindIndex(g => Meet(g, all)))
            {
                var with = groups[met];
                all = new(Math.Min(all.Left, with.Left), Math.Min(all.Top, with.Top), Math.Max(all.Right, with.Right), Math.Max(all.Bottom, with.Bottom));
                groups.RemoveAt(met);
                at = Math.Min(at, met);
            }

            groups.Insert(at, all);
        }

        return
        [
            .. groups
                .Select(g => new FrameEdges(Math.Max(g.Left, 0), Math.Max(g.Top, 0), Math.Min(g.Right, window.Wide), Math.Min(g.Bottom, window.High)))
                .Where(g => g.Left < g.Right && g.Top < g.Bottom),
        ];
    }

    // To touch is not to meet: then no point is in both.
    private static bool Meet(FrameEdges a, FrameEdges b) => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;
}

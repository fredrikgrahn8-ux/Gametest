using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

/// <summary>Where the frame round what is marked goes when words take its corners: see <see cref="MarkedFrame"/>.</summary>
public class MarkedFrameTests
{
    private const float Gap = 7;
    private static readonly (float Wide, float High) Window = (960, 1040);
    private static readonly (float Across, float Down) Arm = (8, 7);

    // What is read of the card "Pick up the cutting torch" in half a screen: E, the title, the weight, two lines of reasons, B and Alt. With its air round it.
    private static readonly FrameEdges[] Card =
    [
        .. new FrameEdges[]
        {
            new(491, 803, 528, 840), new(542, 808, 827, 838), new(542, 843, 591, 863), new(542, 876, 744, 895), new(542, 900, 762, 919), new(733, 898, 755, 920), new(873, 962, 912, 991),
        }.Select(Aired),
    ];

    // As the camera sways the frame moves by parts of a pixel, and by turns its two ends do not move alike. While the corners are drawn in the same pixels it goes out on the same side, and as far.
    [Fact]
    public void LessThanAPixelChangesNoSide()
    {
        var random = new Random(29);
        float Part() => (float)((random.NextDouble() * 0.98) - 0.49);
        var (grown, sides) = (0, new HashSet<string>());
        foreach (var (wide, high) in new[] { (36, 36), (70, 50), (110, 70) })
        {
            for (var x = 480; x <= 850; x += 7)
            {
                for (var y = 760; y <= 930; y += 5)
                {
                    var whole = new FrameEdges(x, y, x + wide, y + high);
                    var goes = Past(whole);
                    grown += goes == whole ? 0 : 1;
                    sides.Add(SideOf(whole, goes));
                    for (var i = 0; i < 20; i++)
                    {
                        // The length has finer parts than the place, as the engine's own.
                        var (left, top) = (x + Part(), y + Part());
                        var sways = (left, top, (float)(x + (double)wide + Part() - left), (float)(y + (double)high + Part() - top));
                        var swayed = MarkedFrame.PastWords(sways, Arm, Gap, Window, PlacesOf(Card), (_, _) => false);
                        Assert.True(goes == swayed, $"{sways} goes to {swayed}, and {whole} to {goes}");
                    }
                }
            }
        }

        // It is no test unless each side has its turn.
        Assert.True(grown > 1_000, $"{grown} grown");
        Assert.Superset(new HashSet<string> { "left", "top", "right", "bottom" }, sides);
    }

    // One block of words from 400 to 600 across and 500 to 560 down: from its air it is an arm and a gap out.
    [Theory]
    [InlineData(405, 515, "left", 400 - 7 - 8 - 7)]
    [InlineData(500, 505, "top", 500 - 7 - 7 - 7)]
    [InlineData(560, 515, "right", 600 + 7 + 8 + 7)]
    [InlineData(500, 530, "bottom", 560 + 7 + 7 + 7)]
    public void TheShortestWayIsTaken(float x, float y, string side, float edge)
    {
        var frame = new FrameEdges(x, y, x + 30, y + 24);
        var goes = Grown(frame, Arm, Gap, Window, [Aired(new(400, 500, 600, 560))], (_, _) => false);
        Assert.Equal(side, SideOf(frame, goes));
        Assert.Equal(edge, side switch { "left" => goes.Left, "top" => goes.Top, "right" => goes.Right, _ => goes.Bottom });
    }

    // Two corners beside the words are enough, and what a window takes is not the words' doing.
    [Fact]
    public void WhatStillHasTwoCornersStaysAsItIs()
    {
        var read = new[] { Aired(new(400, 500, 600, 560)) };
        var half = new FrameEdges(500, 470, 530, 530);
        Assert.Equal(half, Grown(half, Arm, Gap, Window, read, (_, _) => false));
        var beside = new FrameEdges(700, 470, 730, 530);
        Assert.Equal(beside, Grown(beside, Arm, Gap, Window, read, (_, y) => y > 480));
    }

    [Fact]
    public void OfTwoAsNearItIsAlwaysTheSame()
    {
        // As far up as down.
        var frame = new FrameEdges(500, 518, 530, 542);
        Assert.Equal("top", SideOf(frame, Grown(frame, Arm, Gap, Window, [Aired(new(400, 500, 600, 560))], (_, _) => false)));
    }

    [Fact]
    public void NoSideGoesOutOfTheWindowOrUnderAnother()
    {
        var frame = new FrameEdges(500, 5, 530, 29);
        var read = new[] { Aired(new(400, 10, 600, 60)) };
        Assert.Equal("bottom", SideOf(frame, Grown(frame, Arm, Gap, Window, read, (_, _) => false)));
        Assert.Equal("right", SideOf(frame, Grown(frame, Arm, Gap, Window, read, (_, y) => y > 60)));

        // Nowhere to go: as it was.
        Assert.Equal(frame, Grown(frame, Arm, Gap, Window, read, (_, _) => true));
    }

    private static FrameEdges Past(FrameEdges frame) => Grown(frame, Arm, Gap, Window, Card, (_, _) => false);

    private static FrameEdges Grown(FrameEdges f, (float Across, float Down) arm, float gap, (float Wide, float High) window, FrameEdges[] read, Func<float, float, bool> isOnWindow) =>
        MarkedFrame.PastWords((f.Left, f.Top, f.Right - f.Left, f.Bottom - f.Top), arm, gap, window, PlacesOf(read), isOnWindow);

    private static List<(float Left, float Top, float Wide, float High)> PlacesOf(FrameEdges[] read) => [.. read.Select(r => (r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top))];

    private static FrameEdges Aired(FrameEdges read) => new(read.Left - Gap, read.Top - Gap, read.Right + Gap, read.Bottom + Gap);

    private static string SideOf(FrameEdges was, FrameEdges now) =>
        now.Left < was.Left ? "left" : now.Top < was.Top ? "top" : now.Right > was.Right ? "right" : now.Bottom > was.Bottom ? "bottom" : "none";
}

using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

/// <summary>Where the shadow behind the words is drawn: see <see cref="ShadowGroups"/>.</summary>
public class ShadowGroupsTests
{
    private const float Reach = 10;
    private static readonly (float Wide, float High) Window = (960, 1040);

    [Fact]
    public void WordsFarApartHaveOneEachAndNothingBetweenThem()
    {
        // The name at the pointer, and a notice in the lower left corner, as in the town.
        var groups = Of(new(600, 540, 690, 566), new(48, 973, 398, 995));

        Assert.Equal([new(590, 530, 700, 576), new(38, 963, 408, 1005)], groups);
    }

    [Fact]
    public void ShadowsThatMeetAreOne()
    {
        // Twenty pixels between them is as far as both reach together: there they only touch, and nothing is drawn twice.
        Assert.Equal(2, Of(new(100, 100, 200, 120), new(100, 140, 200, 160)).Count);
        Assert.Equal([new(90, 90, 210, 169)], Of(new(100, 100, 200, 120), new(100, 139, 200, 159)));
    }

    // Two that are apart are one all the same when a third, or the room that two others take together, reaches both.
    [Fact]
    public void WhatTwoTakeTogetherIsJoinedWithAllItMeets()
    {
        Assert.Equal([new(90, 90, 310, 130)], Of(new(100, 100, 150, 120), new(250, 100, 300, 120), new(165, 100, 235, 120)));
        Assert.Equal(new(90, 90, 210, 210), Assert.Single(Of(new(180, 180, 200, 200), new(100, 100, 120, 110), new(100, 118, 200, 125), new(100, 130, 110, 200))));
    }

    [Fact]
    public void NothingIsDrawnOutsideTheWindow()
    {
        Assert.Equal([new(0, 0, 60, 30)], Of(new FrameEdges(5, 5, 50, 20)));
        Assert.Equal([new(940, 1020, 960, 1040)], Of(new FrameEdges(950, 1030, 990, 1060)));
        Assert.Empty(Of(new FrameEdges(-90, 10, -20, 30)));
        Assert.Empty(Of());
    }

    // What decides that the picture is the same as with one rectangle round all: every place that a shadow reaches is drawn, and only once.
    [Fact]
    public void EveryPlaceWithinReachIsDrawnOnce()
    {
        var random = new Random(30);
        for (var round = 0; round < 200; round++)
        {
            var words = Enumerable.Range(0, random.Next(1, 9)).Select(_ =>
            {
                var (left, top) = (random.Next(-20, 940), random.Next(-20, 1020));
                return new FrameEdges(left, top, left + random.Next(5, 200), top + random.Next(5, 40));
            }).ToArray();
            var groups = Of(words);
            for (var i = 0; i < 400; i++)
            {
                var (x, y) = (random.Next(0, 960) + 0.5f, random.Next(0, 1040) + 0.5f);
                var drawn = groups.Count(g => Has(g, x, y));
                Assert.InRange(drawn, words.Any(w => Has(new(w.Left - Reach, w.Top - Reach, w.Right + Reach, w.Bottom + Reach), x, y)) ? 1 : 0, 1);
            }
        }
    }

    private static bool Has(FrameEdges f, float x, float y) => f.Left <= x && x < f.Right && f.Top <= y && y < f.Bottom;

    private static IReadOnlyList<FrameEdges> Of(params FrameEdges[] words) => ShadowGroups.Of([.. words.Select(w => (w.Left, w.Top, w.Right - w.Left, w.Bottom - w.Top))], Reach, Window);
}

using Gametest.Logic.Fights;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests.Fights;

// One's own body stands between the camera and what strikes its chest, so what comes of it is seen at its side: more the harder it was.
public class OwnSparksTests
{
    private static readonly OwnSparks[] InOrder = [.. new[] { FightHeft.Graze, FightHeft.Hit, FightHeft.Bite }.Select(OwnSparks.Of)];

    [Fact]
    public void AGrazeIsLessThanAHitAndAHitLessThanABite()
    {
        Assert.Equal([(2, 0.20f), (6, 0.37f), (12, 0.60f)], InOrder.Select(s => (s.Sparks, s.ReachMetres)));
        foreach (var (less, more) in InOrder.Zip(InOrder.Skip(1)))
        {
            Assert.True(less.Sparks < more.Sparks && less.ReachMetres < more.ReachMetres && less.WideDegrees < more.WideDegrees && less.Points < more.Points && less.LastsMs < more.LastsMs);
        }
    }

    [Fact]
    public void TheyComeOutBesideTheBodyAndAreGoneWhenItsShotIs()
    {
        foreach (var (heft, sparks) in new[] { FightHeft.Graze, FightHeft.Hit, FightHeft.Bite }.Zip(InOrder))
        {
            Assert.InRange(sparks.WideDegrees, 1, 75);
            Assert.True(sparks.LastsMs <= ShotsShown.Lasts(new(1, 2, 0, false, heft, 1), _ => false));
        }
    }

    // Looked at on 29 December 2026: begun beside the arm they hung in the air. Seen from behind, the outline is about 0.13 m from the
    // middle of the chest on the left and 0.23 on the right. What is nearer than that the body itself hides, and so no gap shows.
    [Fact]
    public void TheyBeginInsideTheOutlineAndHoldOnToItForThePictureTheyAreFirstSeenIn()
    {
        Assert.InRange(OwnSparks.RootMetres, 0.05f, 0.12f);
        foreach (var sparks in InOrder)
        {
            // At twelve pictures a second the first is at most 83 ms after they began.
            foreach (var ageMs in new[] { 0f, 40, 83 })
            {
                foreach (var share in new[] { 0.65f, 1 })
                {
                    var (from, to) = sparks.Line(share, ageMs);
                    Assert.Equal(0, from);
                    Assert.True(OwnSparks.RootMetres + to >= 0.23f + (0.3f * sparks.ReachMetres), $"{to} m after {ageMs} ms");
                }
            }
        }
    }

    [Fact]
    public void ThenTheyLeaveItAndFlyOut()
    {
        foreach (var sparks in InOrder)
        {
            var (last, before) = (sparks.Line(1, sparks.LastsMs), sparks.Line(1, sparks.LastsMs - 10));
            Assert.True(last.From > before.From && last.To > before.To && last.From < last.To);
            Assert.Equal(0.23f + sparks.ReachMetres, OwnSparks.RootMetres + last.To, 3);
        }
    }

    // Seen from behind: 1 is to the right, and it is told by which way the shot goes, against the camera's right.
    [Theory]
    [InlineData(1.0, -1)] // it goes to the right, so it came from the left
    [InlineData(-1.0, 1)]
    [InlineData(0.3, -1)]
    [InlineData(-0.3, 1)]
    public void TheyAreOnTheSideItCameFrom(double goesRight, int side) => Assert.Equal(side, OwnSparks.SideOf((float)goesRight));

    // The words of one's own aim stand to the right of whom one marks. Looked at on 29 December 2026: a graze on that side was wholly behind them.
    [Theory]
    [InlineData(0.1)]
    [InlineData(-0.1)]
    [InlineData(null)]
    public void FromAheadOrFromNobodyKnowsWhereTheyAreOnTheLeftClearOfTheAimsWords(double? goesRight) => Assert.Equal(-1, OwnSparks.SideOf((float?)goesRight));

    // Wiring: it is for one's own body alone, and nothing of it goes towards the camera.
    [Fact]
    public void OnlyTheOwnBodyHasThem()
    {
        var view = ClientProject.RepoFile("client", "ShotView.cs").ReplaceLineEndings("\n");
        Assert.Contains("Beside(shot, chest, ahead, ownId)", view, StringComparison.Ordinal);
        Assert.Contains("shot.Target != ownId ? null", view, StringComparison.Ordinal);
        Assert.Contains("if (struck is { IsSpent: false, Beside: { } beside })\n            {\n                StrikeOwn(beside.At, beside.Out, heft, shot.Number, landed / 1_000f);\n            }\n            else\n            {\n                Strike(", view, StringComparison.Ordinal);
        Assert.Equal(3, view.Split("StrikeOwn(").Length); // where it is, and the one call
        Assert.Contains("chest + (OwnSparks.RootMetres * beside)", view, StringComparison.Ordinal);
        Assert.Contains("sparks.Line(", view, StringComparison.Ordinal);
        Assert.Contains("OwnSparks.SideOf(ahead?.Dot(right)) * right", view, StringComparison.Ordinal);
    }
}

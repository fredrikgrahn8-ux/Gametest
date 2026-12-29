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
        Assert.Equal([(2, 0.30f), (6, 0.55f), (12, 0.90f)], InOrder.Select(s => (s.Sparks, s.ReachMetres)));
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
            // The arm is 0.27 m from the middle of the chest, and one that leans is farther out.
            Assert.InRange(sparks.FromMetres, 0.28f, 0.35f);
            Assert.InRange(sparks.WideDegrees, 1, 75);
            Assert.True(sparks.LastsMs <= ShotsShown.Lasts(new(1, 2, 0, false, heft, 1), _ => false));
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
        Assert.Contains("OwnSparks.SideOf(ahead?.Dot(right)) * right", view, StringComparison.Ordinal);
    }
}

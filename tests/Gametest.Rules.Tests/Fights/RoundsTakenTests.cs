using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;

namespace Gametest.Rules.Tests.Fights;

// Each round is settled once, and for the picture and the ear alike, whichever of them asks first.
public class RoundsTakenTests
{
    private static readonly FightFigures Figures = FightFile.Parse(ClientProject.RepoFile("cluster", "fight.json"));

    private static readonly ShotSeenNow Shot = new(1, 2, 1_000, true, null, 7);

    [Fact]
    public void ARoundIsSettledWhenItIsFirstAskedAbout()
    {
        TakenBy? now = By(Covered.Solid);
        var asked = 0;
        var rounds = new RoundsTaken(Figures, _ =>
        {
            asked++;
            return now;
        });
        Assert.Equal(Covered.Solid, rounds.Of(Shot, 0)?.Stood.By);

        // What is told after that is for those that are left.
        now = By(Covered.Open);
        Assert.Equal(Covered.Solid, rounds.Of(Shot with { By = Covered.Open }, 0)?.Stood.By);
        Assert.Null(rounds.Of(Shot, 1));
        now = By(Covered.Hidden);
        Assert.Null(rounds.Of(Shot, 1));
        Assert.Equal(Covered.Hidden, rounds.Of(Shot, 2)?.Stood.By);
        Assert.Equal(3, asked);

        // Another shot is another matter.
        Assert.Equal(Covered.Hidden, rounds.Of(Shot with { Number = 8 }, 1)?.Stood.By);
    }

    [Fact]
    public void WhileTheTwoAreNotAtHandNothingIsSettled()
    {
        TakenBy? now = null;
        var rounds = new RoundsTaken(Figures, _ => now);
        Assert.Null(rounds.Of(Shot, 0));
        now = By(Covered.Solid);
        Assert.Equal(now, rounds.Of(Shot, 0));
    }

    [Fact]
    public void WhatIsOverIsForgottenAndNothingBefore()
    {
        TakenBy? now = By(Covered.Hidden);
        var rounds = new RoundsTaken(Figures, _ => now);
        Assert.NotNull(rounds.Of(Shot, 0));
        now = By(Covered.Open);
        Assert.Null(rounds.Of(Shot with { Number = 8, AtMs = Shot.AtMs + ShotsShown.ShownMs }, 0));
        Assert.NotNull(rounds.Of(Shot, 0));
        Assert.Null(rounds.Of(Shot with { Number = 9, AtMs = Shot.AtMs + (3 * ShotsShown.ShownMs) }, 0));
        Assert.Null(rounds.Of(Shot, 0));
    }

    private static TakenBy By(Covered by) => new(new Stood(by, 0, 0.5), (0, 0), (1_800, 0));
}

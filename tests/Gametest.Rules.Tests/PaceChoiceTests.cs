using Gametest.Logic;

namespace Gametest.Rules.Tests;

/// <summary>The one key between the jog and the calm walk.</summary>
public class PaceChoiceTests
{
    [Fact]
    public void WhoeverBeginsJogsAndTheKeyGoesOverAndStays()
    {
        var choice = new PaceChoice();
        Assert.Equal(Pace.Walk, choice.Of(false, false));

        choice.Change();
        Assert.Equal(Pace.Stroll, choice.Of(false, false));
        Assert.Equal(Pace.Stroll, choice.Of(false, false));

        choice.Change();
        Assert.Equal(Pace.Walk, choice.Of(false, false));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CreepAndRunHaveTheirWayWhileTheyAreHeldAndThenItIsAsBefore(bool strolls)
    {
        var choice = new PaceChoice();
        if (strolls)
        {
            choice.Change();
        }

        Assert.Equal(Pace.Creep, choice.Of(true, false));
        Assert.Equal(Pace.Run, choice.Of(false, true));
        Assert.Equal(Pace.Creep, choice.Of(true, true));
        Assert.Equal(strolls ? Pace.Stroll : Pace.Walk, choice.Of(false, false));
        Assert.Equal(strolls, choice.Strolls);
        Assert.Equal(strolls, choice.Says(false));
        Assert.False(choice.Says(true));
    }
}

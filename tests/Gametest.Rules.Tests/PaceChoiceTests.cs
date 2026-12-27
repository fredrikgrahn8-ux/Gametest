using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

/// <summary>The one key between the jog and the calm walk, and what the client tells of it.</summary>
public class PaceChoiceTests
{
    private static readonly PaceKeys Nothing = new(Plays: true);
    private static readonly PaceKeys Press = Nothing with { Changes = true };
    private static readonly State Here = new(1, 2, 3);

    [Fact]
    public void WhoeverBeginsJogsAndTheKeyGoesOverAndStays()
    {
        var choice = new PaceChoice();
        Assert.False(choice.Look(Nothing, 0));
        Assert.Equal((Pace.Walk, false), (choice.Now, choice.Strolls));

        Assert.True(choice.Look(Press, 100));
        Assert.Equal((Pace.Stroll, true), (choice.Now, choice.Strolls));
        Assert.False(choice.Look(Nothing, 200));
        Assert.Equal(Pace.Stroll, choice.Now);

        Assert.True(choice.Look(Press, 300));
        Assert.Equal(Pace.Walk, choice.Now);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CreepAndRunHaveTheirWayWhileTheyAreHeldAndThenItIsAsBefore(bool strolls)
    {
        var choice = new PaceChoice();
        choice.Look(Nothing with { Changes = strolls }, 0);

        Assert.Equal((Pace.Creep, false), Goes(Nothing with { Creeps = true }));
        Assert.Equal((Pace.Run, strolls), Goes(Nothing with { Runs = true }));
        Assert.Equal((Pace.Creep, false), Goes(Nothing with { Creeps = true, Runs = true }));
        Assert.Equal((strolls ? Pace.Stroll : Pace.Walk, strolls), Goes(Nothing));

        (Pace Pace, bool Strolls) Goes(PaceKeys keys)
        {
            choice.Look(keys, 1);
            return (choice.Now, choice.Strolls);
        }
    }

    // The eight ways of the keys: W, W+D, D, S+D, S, S+A, A and W+A. With S the key of the run gives the jog, whichever of the two was chosen.
    [Theory]
    [InlineData(0, Pace.Run)]
    [InlineData(45, Pace.Run)]
    [InlineData(90, Pace.Run)]
    [InlineData(135, Pace.Walk)]
    [InlineData(180, Pace.Walk)]
    [InlineData(-135, Pace.Walk)]
    [InlineData(-90, Pace.Run)]
    [InlineData(-45, Pace.Run)]
    public void NobodyRunsBackward(double way, Pace runs)
    {
        foreach (var strolls in new[] { false, true })
        {
            foreach (var before in new double?[] { null, 0, 90, 135, 180, -135, -90 })
            {
                var choice = new PaceChoice();
                choice.Look(Nothing with { Changes = strolls, Runs = true, Way = before }, 0);

                choice.Look(Nothing with { Runs = true, Way = way }, 1);
                Assert.Equal(runs, choice.Now);
                choice.Look(Nothing with { Runs = true, Creeps = true, Way = way }, 2);
                Assert.Equal(Pace.Creep, choice.Now);
                choice.Look(Nothing with { Way = way }, 3);
                Assert.Equal(strolls ? Pace.Stroll : Pace.Walk, choice.Now);
            }
        }
    }

    // A stick can be held anywhere, and its hand is not still.
    [Fact]
    public void AStickThatHoversAtTheLimitDoesNotGoToAndFro()
    {
        foreach (var from in new[] { 90.0, 135.0, -90.0, -135.0 })
        {
            var choice = new PaceChoice();
            choice.Look(Nothing with { Runs = true, Way = from }, 0);
            var pace = choice.Now;
            for (var i = 0; i < 200; i++)
            {
                choice.Look(Nothing with { Runs = true, Way = (Math.Sign(from) * BackwardWay.From) + (9 * Math.Sin(i * 0.7)) }, i);
                Assert.Equal(pace, choice.Now);
            }
        }
    }

    // One who lies there has no pace to choose, and a window without the keys has no key.
    [Fact]
    public void OneWhoIsDownAndAWindowWithoutTheKeysChooseNothing()
    {
        var choice = new PaceChoice();
        Assert.False(choice.Look(Press with { IsDowned = true }, 0));
        Assert.False(choice.Look(Press with { Plays = false }, 0));
        Assert.Equal(new PaceShown(false, null), choice.Shown);

        // What was chosen before is there again after, and is not said meanwhile by a window that only comes along.
        choice.Look(Press, 100);
        choice.Look(Nothing with { Plays = false }, 200);
        Assert.False(choice.Strolls);
        choice.Look(Nothing, 300);
        Assert.True(choice.Strolls);
    }

    [Fact]
    public void WhatIsChosenIsKnownToTheScreenAndWhen()
    {
        var choice = new PaceChoice();
        choice.Look(Press, 1_000);
        Assert.Equal(new PaceShown(true, 1_000), choice.Shown);

        // It is what is chosen, also while the creep is held.
        choice.Look(Nothing with { Creeps = true }, 1_100);
        Assert.Equal(new PaceShown(true, 1_000), choice.Shown);
        choice.Look(Press, 5_000);
        Assert.Equal(new PaceShown(false, 5_000), choice.Shown);
    }

    // The server believes the word alone, so a client that forgot it would creep.
    [Fact]
    public void EveryStateSaysWhetherThePlayerStrolls()
    {
        var choice = new PaceChoice();
        Assert.Equal(PlayerState.Of(5, Here, true, true, 2, 3), choice.Tell(5, Here, true, true, 2, 3));

        choice.Look(Press, 0);
        Assert.Equal(PlayerState.Of(6, Here, true, false, 1, 4, strolls: true), choice.Tell(6, Here, true, false, 1, 4));

        choice.Look(Nothing with { Creeps = true }, 0);
        Assert.False(choice.Tell(7, Here, false, false, 0, 0).Strolls);
    }
}

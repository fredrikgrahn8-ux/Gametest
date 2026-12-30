namespace Gametest.Rules.Tests;

// The shot of one who lets go of the work and presses in the same moment, in a world where the server does not wait for it.
public class ShotWaitsTests
{
    [Fact]
    public void AShotWaitsForTheStateThatSaysTheWorkIsLetGo()
    {
        var shot = new ShotWaits();
        Assert.False(shot.Told(works: false, 0));
        Assert.True(shot.Asks(5)); // the last that was told is no work
        Assert.False(shot.Told(works: true, 10));
        Assert.False(shot.Asks(20));
        Assert.True(shot.Told(works: false, 60)); // now, and once
        Assert.False(shot.Told(works: false, 120));
        Assert.True(shot.Asks(130));
    }

    // It shares the way of the shot then, and comes before it. What is sent the other way keeps no order with the shot, and may be lost.
    [Fact]
    public void TheFirstStateWithFreeHandsAfterWorkMustArrive()
    {
        var shot = new ShotWaits();
        shot.Told(works: false, 0);
        foreach (var (works, mustArrive) in new[] { (false, false), (true, false), (true, false), (false, true), (false, false), (true, false), (false, true) })
        {
            Assert.Equal(mustArrive, shot.MustArrive(works));
            Assert.Equal(mustArrive, shot.MustArrive(works)); // asking changes nothing
            shot.Told(works, 0);
        }
    }

    // A server that has just let one in has heard no state: the shot goes after the first, and does not wait for ever.
    [Fact]
    public void OnANewConnectionTheShotGoesAfterTheFirstState()
    {
        var shot = new ShotWaits();
        Assert.False(shot.Asks(0));
        Assert.True(shot.MustArrive(works: false));
        Assert.True(shot.Told(works: false, 60));
        Assert.False(shot.MustArrive(works: false));
        Assert.True(shot.Asks(70));

        var late = new ShotWaits();
        Assert.False(late.Asks(0));
        Assert.False(late.Told(works: false, ShotWaits.AtMostMs + 1));
        Assert.True(late.Asks(600));
    }

    // However often the key is pressed while it waits, it is one shot.
    [Fact]
    public void TwoPressesThatWaitAreOneShot()
    {
        var shot = new ShotWaits();
        shot.Told(works: true, 0);
        Assert.False(shot.Asks(10));
        Assert.False(shot.Asks(40));
        Assert.True(shot.Told(works: false, 60));
        Assert.False(shot.Told(works: false, 120));
    }

    // He lets go, presses 1 at one and clicks on another before the state that lets go is sent: nobody is hit whom one had not marked when one pressed.
    [Fact]
    public void AShotThatWaitsIsDroppedWhenTheMarkIsChangedOrLetGo()
    {
        var shot = new ShotWaits();
        shot.Told(works: true, 0);
        Assert.False(shot.Asks(10));
        shot.MarkChanges();
        Assert.True(shot.MustArrive(works: false)); // what lets go of the work is said as before
        Assert.False(shot.Told(works: false, 60));
        Assert.True(shot.Asks(70));

        // Pressed after the click it is a shot at the new one, and waits as any.
        shot.Told(works: true, 100);
        shot.MarkChanges();
        Assert.False(shot.Asks(110));
        Assert.True(shot.Told(works: false, 160));

        // With nothing that waits it changes nothing.
        shot.MarkChanges();
        Assert.True(shot.Asks(170));
    }

    [Fact]
    public void AShotThatWaitedTooLongOrMetNewWorkIsDropped()
    {
        ShotWaits Waiting()
        {
            var shot = new ShotWaits();
            shot.Told(works: true, 0);
            Assert.False(shot.Asks(20));
            return shot;
        }

        Assert.True(Waiting().Told(works: false, 520));
        var late = Waiting();
        Assert.False(late.Told(works: false, 521));
        Assert.False(late.Told(works: false, 522));

        var again = Waiting();
        Assert.False(again.Told(works: true, 60));
        Assert.False(again.Told(works: false, 120));
        Assert.True(again.Asks(130));
    }
}

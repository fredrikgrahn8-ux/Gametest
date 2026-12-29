namespace Gametest.Rules.Tests;

// The shot of one who lets go of the work and presses in the same moment, in a world where the server does not wait for it.
public class ShotWaitsTests
{
    [Fact]
    public void AShotWaitsForTheStateThatSaysTheWorkIsLetGo()
    {
        var shot = new ShotWaits();
        Assert.True(shot.Asks(0)); // no work has been told
        Assert.False(shot.Told(works: true, 10));
        Assert.False(shot.Asks(20));
        Assert.True(shot.Told(works: false, 60)); // now, and once
        Assert.False(shot.Told(works: false, 120));
        Assert.True(shot.Asks(130));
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

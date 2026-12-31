using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.People;

// One who comes back after the body went: at the same place, and for thirty seconds without work and shots, and with nothing else held back.
public class CellJustBackTests
{
    private const uint Waits = LogOut.BackSeconds * 10;

    private static LeavingScene Back(bool logOut = true, bool returns = true)
    {
        var scene = new LeavingScene(logOut);
        scene.Come(1, LeavingScene.AtSilo, returns);
        scene.Come(2, LeavingScene.Beside);
        return scene;
    }

    [Fact]
    public void NoStepForThirtySeconds()
    {
        var scene = Back();
        var ready = scene.Turn + Waits;
        Assert.Equal(new LeavingNow(30, 0, ready), scene.Cell.LeavingToTell().Single(t => t.PlayerId == 1).Now);
        scene[1].Works = true;
        scene[1].Press = 1;

        while (scene.Turn < ready - 1)
        {
            Assert.True(scene.Cell.IsJustBack(1));
            scene.RunTurn();
            Assert.Equal((false, JobPause.JustBack), (scene.Cell.JobOf(1)!.Working, (JobPause)scene.Cell.JobOf(1)!.Pause));
        }

        Assert.Equal(0, scene.Cell.JobOf(1)!.TurnsIntoStep);
        scene.RunTurn();
        Assert.Equal((true, 1), (scene.Cell.JobOf(1)!.Working, scene.Cell.JobOf(1)!.TurnsIntoStep));
        Assert.False(scene.Cell.IsJustBack(1) || scene.Cell.IsJustBack(2) || scene.Cell.IsJustBack(9));
        Assert.Empty(scene.Cell.LeavingToTell());
    }

    // His hands are free all the time, so that it is the wait alone that holds the shot: from hands at work nothing is fired anyway.
    [Fact]
    public void NoShotForThirtySeconds()
    {
        var scene = Back();
        var ready = scene.Turn + Waits;
        Assert.Equal(2, scene.Cell.Mark(1, scene.Cell.Turn));
        scene[1].Press = 1;

        while (scene.Turn < ready - 1)
        {
            // The shot is of the coming turn, as every shot is.
            Assert.Null(scene.Cell.Fire(1));
            Assert.Equal((true, false), (scene.Cell.IsJustBack(1), scene.Cell.HandsAreBusy(1)));
            scene.RunTurn();
        }

        Assert.False(scene.Cell.HandsAreBusy(1));
        Assert.NotNull(scene.Cell.Fire(1));
    }

    // Too far off is told before the wait, and a key that is up is told nothing.
    [Fact]
    public void TheWaitIsToldAtTheSiloAndToOneWhoPresses()
    {
        var scene = Back();
        scene.RunTurn();
        Assert.Equal(JobPause.None, (JobPause)scene.Cell.JobOf(1)!.Pause);

        scene[1].Works = true;
        scene[1].At = LeavingScene.AtSilo with { XCm = LeavingScene.AtSilo.XCm - 1_000 };
        scene.Run(5);

        Assert.Equal(JobPause.OutOfReach, (JobPause)scene.Cell.JobOf(1)!.Pause);
    }

    [Fact]
    public void ASafeRunDoesNotBeginEither()
    {
        var scene = new LeavingScene();
        scene.Come(1, LeavingScene.AtSilo, returns: true);
        scene.Cell.AskSafely(1, true);
        scene.Run(Waits + 1);
        Assert.Equal((0, (byte)SafelyReason.None), (scene.Cell.SafelyHand, scene.Cell.JobOf(1)!.SafelyWhy));

        scene.Cell.AskSafely(1, true);
        scene.RunTurn();

        Assert.Equal(1, scene.Cell.SafelyHand);
    }

    [Fact]
    public void AComradeWorksMeanwhile()
    {
        var scene = Back();
        scene[1].Works = true;
        scene.Run(10);
        scene[2].Works = true;
        scene.Run(50);

        Assert.Equal((true, 50), (scene.Cell.JobOf(2)!.Working, scene.Cell.JobOf(2)!.TurnsIntoStep));
        Assert.Equal(JobPause.JustBack, (JobPause)scene.Cell.JobOf(1)!.Pause);
    }

    [Fact]
    public void WalkingAndPickingUpWorkAtOnce()
    {
        var scene = Back();
        scene.Take(1, LeavingScene.Torch);
        Assert.Equal([LeavingScene.Torch], scene.Cell.CarriedBy(1));

        scene[1].At = LeavingScene.AtSilo with { XCm = LeavingScene.AtSilo.XCm - 40 };
        scene.RunTurn();

        Assert.Equal(scene[1].At, scene.Place(1));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void TheFirstTimeInThereIsNoWait(bool logOut, bool returns)
    {
        var scene = Back(logOut, returns);
        scene[1].Works = true;
        Assert.False(scene.Cell.IsJustBack(1));
        scene.Cell.Mark(1, scene.Cell.Turn);
        Assert.NotNull(scene.Cell.Fire(1));
        scene.RunTurn();

        Assert.True(scene.Cell.JobOf(1)!.Working);
    }

    // Whoever knocked before the cell server had begun comes in its first turn, when the cell has not been told the turn yet.
    [Fact]
    public void OneWhoComesInBeforeTheFirstTickWaitsAsLong()
    {
        var cell = new Cell { Outpost = true, Silo = true, LogOut = true };

        cell.Join(1, LeavingScene.AtSilo, "abc", returns: true, turn: 311_000_000);

        cell.Tick(311_000_000);
        Assert.Equal(new LeavingNow(30, 0, 311_000_000 + Waits), Assert.Single(cell.LeavingToTell()).Now);
        Assert.True(cell.IsJustBack(1));
    }

    [Fact]
    public void APlaceInsideAWallBecomesTheOutpost()
    {
        var inside = new State(Silo.XCm, Silo.ZCm, 4_500);
        var wakes = DistressSignal.WakesAt(1);
        var outpost = new State(wakes.XCm, wakes.ZCm, DistressSignal.HeadingCentiDegrees);

        Assert.Equal(outpost, new LeavingScene().Come(1, inside, returns: true).Place);
        Assert.Equal(inside, new LeavingScene().Come(1, inside).Place);
        Assert.Equal(inside, new LeavingScene(logOut: false).Come(1, inside, returns: true).Place);
        Assert.Equal(LeavingScene.AtSilo, new LeavingScene().Come(1, LeavingScene.AtSilo, returns: true).Place);
        var scene = new LeavingScene();
        scene.Come(1, inside, returns: true);
        Assert.Equal(outpost, scene.Place(1));

        // A world without an outpost has nowhere better.
        Assert.Equal(inside, new Cell { Silo = true, LogOut = true }.Join(1, inside, "abc", returns: true).Place);
    }

    // Ground that a newer build has made water of is no place to stand on either.
    [Fact]
    public void APlaceNoBodyCanStandOnBecomesTheOutpost()
    {
        var ground = Ground.SmallWorld;
        var wet = Enumerable.Range(-190, 380).SelectMany(x => Enumerable.Range(-190, 380).Select(z => new State(x * 1_000, z * 1_000, 0))).First(s => !ground.Passable(s.XCm, s.ZCm));
        var cell = new Cell(ground) { Outpost = true, LogOut = true };

        var place = cell.Join(1, wet, "abc", returns: true).Place;

        Assert.Equal(DistressSignal.WakesAt(1), (place.XCm, place.ZCm));
        Assert.True(ground.Passable(place.XCm, place.ZCm));
    }

    [Fact]
    public void TheWaitGoesOverTheBorder()
    {
        var (from, to) = (Back(), new LeavingScene());
        var ready = from.Turn + Waits;
        from.Run(100);
        to.RunTo(from.Turn);
        var saved = new SavedPlayer(from.Cell.SaveOf(1)!, 0, 0, 0, from.Turn);

        to.Cell.Adopt(from.Cell.Release(1)!);
        to.Open(1);
        to[1].Works = true;
        to.RunTo(ready - 1);
        Assert.Equal((true, JobPause.JustBack), (to.Cell.IsJustBack(1), (JobPause)to.Cell.JobOf(1)!.Pause));
        to.RunTurn();
        Assert.True(to.Cell.JobOf(1)!.Working);

        // And into the save, for the next cell server when this one falls.
        var next = new LeavingScene(turn: from.Turn + 5);
        next.Cell.TakeSave([saved]);
        next.Cell.Expect(1);
        Assert.Equal(UpdateResult.TakenUp, next.Cell.Update(1, new PlayerState(150, LeavingScene.AtSilo)));
        Assert.True(next.Cell.IsJustBack(1));
        Assert.Equal(ready, next.Cell.SaveOf(1)!.ReadyAt);
    }
}

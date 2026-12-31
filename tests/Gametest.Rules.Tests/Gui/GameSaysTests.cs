using Gametest.Logic.Fights;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

// Which moments are words, and when.
public class GameSaysTests
{
    private static readonly Link Plays = new(Up: true, Welcomed: true, GroundReady: true, Standing: true, Faulty: false, SilentMs: 0);
    private static readonly JobNow Refused = new(0, 0, false, 0, SafelyWhy: (byte)SafelyReason.Heard, Step: 0, DoneSteps: 0);

    // I5: a connection that was never made is not looked for: nothing in the client tries again.
    [Theory]
    [InlineData(true, false, false, false, false, 0, WordKind.Connecting)]
    [InlineData(false, false, false, false, false, 0, WordKind.Lost)]
    [InlineData(false, true, true, true, false, 9_000, WordKind.Lost)]
    [InlineData(true, true, false, false, false, 0, WordKind.MakingGround)]
    [InlineData(true, true, true, true, false, 2_000, WordKind.Silent)]
    [InlineData(true, true, true, true, false, 1_999, null)]
    [InlineData(true, true, true, false, false, 9_000, null)]
    [InlineData(true, true, false, false, true, 0, WordKind.Fault)]
    [InlineData(false, true, true, true, true, 0, WordKind.Fault)]
    public void HowTheGameStandsIsAWord(bool up, bool welcomed, bool ground, bool standing, bool faulty, long silent, WordKind? says)
    {
        var game = new GameSays();
        game.Look(new(up, welcomed, ground, standing, faulty, silent), 0);
        Assert.Equal(says, game.Now(0)?.Kind);
        game.Look(Plays, 10);
        Assert.Null(game.Now(10));
    }

    [Fact]
    public void AServerThatNeverAnsweredIsNotAConnectionLost()
    {
        var game = new GameSays();
        game.Look(default, 0);
        Assert.Equal(new Word(WordKind.Lost, GuiWords.NeverAnswered), game.Now(0));
        game.Look(Plays with { Up = false }, 0);
        Assert.Equal(new Word(WordKind.Lost), game.Now(0));
    }

    // The server tells of the coming back again and again: when one walks, from every cell, and once the time is over.
    [Fact]
    public void BackHereIsSaidOnceAndNotInTown()
    {
        var game = new GameSays();
        var back = new LeavingNow(LogOut.Seconds, 0, 1_300);
        game.Take(back, 1_000);
        game.Look(Plays with { GroundReady = false }, 0);
        Assert.Equal(WordKind.MakingGround, game.Now(0)!.Kind);
        game.Look(Plays, 20_000);
        Assert.Equal(new Word(WordKind.BackHere), game.Now(20_000));
        Assert.Equal("You are back where you were", GuiWords.Said(game.Now(20_000)!)!.Value.Title);
        game.Look(Plays, 40_000);
        Assert.Null(game.Now(40_000));
        game.Take(back with { LeavesAt = 1_400 }, 1_100);
        game.Look(Plays, 40_010);
        Assert.Null(game.Now(40_010));

        // Not to one who came in again in the town, also when they have walked out of it; nor to one who never left, whose time
        // is over, or who lies there.
        foreach (var (first, then) in new[]
        {
            (back with { SecondsHere = 0 }, back),
            (back with { ReadyAt = 0 }, back with { ReadyAt = 0 }),
            (back with { ReadyAt = 1_000 }, back with { ReadyAt = 1_000 }),
            (back with { SecondsHere = -1 }, back),
        })
        {
            game = new GameSays();
            game.Take(first, 1_000);
            game.Look(Plays, 0);
            game.Take(then, 1_010);
            game.Look(Plays, 10);
            Assert.Null(game.Now(10));
        }
    }

    // A window that has been in and gets no answer has lost its line: it can try again, and need not be started anew.
    [Fact]
    public void AWindowThatComesBackAndGetsNoAnswerHasLostItsConnection()
    {
        var game = new GameSays();
        game.Look(new Link(false, false, false, false, false, 0) { WasIn = true }, 0);
        Assert.Equal(new Word(WordKind.Lost), game.Now(0));
    }

    [Fact]
    public void TroubleWaitsForTheGroundAndIsSaidOnce()
    {
        var game = new GameSays();
        game.Trouble();
        game.Look(Plays with { GroundReady = false }, 0);
        Assert.Equal(WordKind.MakingGround, game.Now(0)!.Kind);
        game.Look(Plays, 20_000);
        Assert.Equal(WordKind.Trouble, game.Now(29_000)!.Kind);
        game.Look(Plays, 30_000);
        Assert.Null(game.Now(30_000));
    }

    // Hit while the screen that a match begins with still covers the land: it goes in that frame, and then the picture can stand
    // still for seconds. The word's time begins when it can be read.
    [Fact]
    public void AWordSaidBehindTheStartScreenStandsItsWholeTimeAfterwards()
    {
        var game = new GameSays();
        game.Look(Plays with { Covered = true }, 0);
        game.Say(new Word(WordKind.Hit, 26), 100);
        game.Look(Plays with { Covered = true }, 110);
        Assert.Equal(WordKind.Hit, game.Now(110)!.Kind);

        // The picture stood still for six seconds, and then goes on.
        game.Look(Plays with { Covered = true }, 6_100);
        Assert.Equal(WordKind.Hit, game.Now(6_100)!.Kind);
        game.Look(Plays, 6_150);
        Assert.Equal(WordKind.Hit, game.Now(8_000)!.Kind);
        game.Look(Plays, 8_101);
        Assert.Null(game.Now(8_101));
    }

    // I7: the server tells a job only when it changes, and a second refusal for the same reason changes nothing.
    [Fact]
    public void ASecondRefusalForTheSameReasonIsSaidAgain()
    {
        var game = new GameSays();
        game.AskedSafely(0);
        game.Told(Refused, 100);
        Assert.Equal(new Word(WordKind.NotByItself, (int)SafelyReason.Heard, Silo.Steps[0]), game.Now(100));
        Assert.Null(game.Now(7_000));
        game.AskedSafely(8_000);
        game.Look(Plays, 8_000 + GameSays.AnswersWithinMs - 1);
        Assert.Null(game.Now(8_000 + GameSays.AnswersWithinMs - 1));
        game.Look(Plays, 8_000 + GameSays.AnswersWithinMs);
        Assert.Equal(WordKind.NotByItself, game.Now(8_000 + GameSays.AnswersWithinMs)!.Kind);
    }

    // Whoever stops it is told nothing new. So nothing is said, and what is said next is seen: a run taken over by hand, and 1 pressed.
    [Theory]
    [InlineData(SafelyReason.Pressed)]
    [InlineData(SafelyReason.ByHand)]
    [InlineData(SafelyReason.Done)]
    public void AStopWithoutAWordHidesNoOther(SafelyReason why)
    {
        var game = new GameSays();
        game.Told(Refused with { Safely = true, SafelyWhy = 0, Working = true }, 0);
        game.Told(Refused with { SafelyWhy = (byte)why }, 1_000);
        Assert.Null(game.Now(1_000));

        var word = new Word(WordKind.NotFired, (int)FightRefusal.HandsBusy);
        game.Say(word, 1_100);
        Assert.Equal(word, game.Now(1_100));
    }

    [Fact]
    public void ARunThatBeginsOrAnotherReasonIsNotTheOldRefusal()
    {
        foreach (var (told, says) in new[]
        {
            (Refused with { Safely = true, SafelyWhy = 0, Working = true }, (int?)null),
            (Refused with { SafelyWhy = (byte)SafelyReason.Clock }, (int)SafelyReason.Clock),
        })
        {
            var game = new GameSays();
            game.Told(Refused, 0);
            game.AskedSafely(10_000);
            game.Told(told, 10_100);
            game.Look(Plays, 11_000);
            Assert.Equal(says, game.Now(11_000)?.Number);
        }

        // A job that is told again for another cause says nothing.
        var same = new GameSays();
        same.Told(Refused, 0);
        same.Told(Refused with { TurnsIntoStep = 5 }, 10_000);
        Assert.Null(same.Now(10_000));
    }

    [Fact]
    public void TheOreIsSaidWhenItIsTaken()
    {
        var game = new GameSays();
        var done = new JobNow(4, 0, false, 0, Step: 4, DoneSteps: 15) { Carried = 450 };
        game.Told(done, 0);
        Assert.Equal(new Word(WordKind.OreTaken, 450), game.Now(0));
        game.Told(done with { OthersOn = 1 }, 20_000);
        Assert.Null(game.Now(20_000));
        game.ForgetJob();
        game.Told(done, 40_000);
        Assert.NotNull(game.Now(40_000));
    }

    // What one holds grows by a fetch too, and that has a word of its own (Emptied).
    [Fact]
    public void AFetchIsSaidOnce()
    {
        var game = new GameSays();
        var lifts = new JobNow(3, 0, true, 0, Ore: 25, Step: 3, DoneSteps: 7) { Carried = 0 };
        var done = new JobNow(4, 0, false, 0, Ore: 25, Step: 4, DoneSteps: 15) { Carried = 475 };
        game.Told(lifts, 0);
        game.Told(done, 100);
        Assert.Equal(new Word(WordKind.OreTaken, 475) { Left = 25 }, game.Now(100));
        game.Told(done with { Carried = 500, Ore = 0 }, 20_000);
        Assert.Null(game.Now(20_000));
    }

    // The repair of a broken lock begins in the very turn of the lift. And what was carried before it is not counted as taken.
    [Fact]
    public void WhatTheLiftGaveIsSaidAlsoWhereTheLockIsLeftToMend()
    {
        var game = new GameSays();
        var lifts = new JobNow(3, 0, true, 0, Ore: 1_000, Step: 3, DoneSteps: 7) { Carried = 100 };
        var mend = new JobNow(0, 0, false, 0, Ore: 25, Step: 0, DoneSteps: 0) { Job = (byte)JobKind.Repair, Carried = 475 };
        game.Told(lifts, 0);
        game.Told(mend, 100);
        Assert.Equal(new Word(WordKind.OreTaken, 375) { Left = 25 }, game.Now(100));

        game.ForgetJob();
        game.Told(lifts, 20_000);
        game.Told(mend with { Ore = 0 }, 20_100);
        Assert.Equal(new Word(WordKind.OreTaken, 475), game.Now(20_100));

        // Who had room for none of it is told by the card.
        game.ForgetJob();
        game.Told(lifts, 40_000);
        game.Told(mend with { Carried = 100 }, 40_100);
        Assert.Null(game.Now(40_100));
    }
}

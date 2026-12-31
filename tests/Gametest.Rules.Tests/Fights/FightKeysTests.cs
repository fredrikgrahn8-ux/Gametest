using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// The client's own press in a fight: shown as it is pressed, answered, and taken back. Times are in milliseconds, and a turn is a hundred.
public class FightKeysTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private static readonly FightFigures Ours = FightFile.Parse(OurFight.Json); // a pause of 1 000, and a press is kept for 400

    private static PressShown Went(byte number) => new(number, Burst, true, FightRefusal.None);

    private static PressShown No(byte number, FightRefusal why = FightRefusal.None) => new(number, Burst, false, why);

    private static byte Sent(PressAbility? press)
    {
        Assert.NotNull(press);
        Assert.Equal((byte)Burst, press.Ability);
        return press.Number;
    }

    private static byte Press(FightKeys keys, long nowMs) => Sent(keys.Press(Burst, FightRefusal.None, nowMs));

    // One went and is answered: the pause is over at 1 000.
    private static FightKeys AfterAShot()
    {
        var keys = new FightKeys(Ours);
        keys.Answer(new(Press(keys, 0), 0, 10), 0);
        keys.Take(0);
        return keys;
    }

    [Fact]
    public void AReadyPressIsShownInTheSamePicture()
    {
        var keys = new FightKeys(Ours);
        Assert.Empty(keys.Take(5_000));
        Assert.Equal(0, keys.SecondsLeft(Burst, 5_000));
        var number = Press(keys, 5_000);
        Assert.Equal([Went(number)], keys.Take(5_000));
        Assert.Equal(1, keys.SecondsLeft(Burst, 5_000));
        Assert.Empty(keys.Take(5_016));
    }

    [Fact]
    public void AnEarlyPressIsSentAtOnceAndShownWhenItCanGo()
    {
        var keys = AfterAShot();

        // Earlier than it is kept: nothing goes, and nothing is said.
        Assert.Null(keys.Press(Burst, FightRefusal.None, 599));
        Assert.Empty(keys.Take(599));

        var number = Press(keys, 600);
        Assert.Empty(keys.Take(600));

        // While it waits no other does, and the key counts to where it goes.
        Assert.Null(keys.Press(Burst, FightRefusal.None, 700));
        Assert.Equal(0.3, keys.SecondsLeft(Burst, 700), 9);
        Assert.Empty(keys.Take(999));
        Assert.Equal([Went(number)], keys.Take(1_000));

        // And from there the pause begins anew.
        Assert.Equal(1, keys.SecondsLeft(Burst, 1_000));
        keys.Answer(new(number, 0, 10), 1_000);
        Assert.Null(keys.Press(Burst, FightRefusal.None, 1_599));
        number = Press(keys, 1_600);

        // A picture that comes late does not make it longer.
        Assert.Empty(keys.Take(1_990));
        Assert.Equal([Went(number)], keys.Take(2_060));
        Assert.Equal(0.94, keys.SecondsLeft(Burst, 2_060), 9);
    }

    // The answer comes before the picture that it would be shown in, in it, or after it.
    [Fact]
    public void AWentThatWasShownIsNotShownAgain()
    {
        var before = new FightKeys(Ours);
        var number = Press(before, 0);
        before.Answer(new(number, 0, 10), 5);
        Assert.Equal([Went(number)], before.Take(10));
        Assert.Empty(before.Take(20));

        var same = new FightKeys(Ours);
        number = Press(same, 0);
        Assert.Equal([Went(number)], same.Take(0));
        same.Answer(new(number, 0, 10), 0);
        Assert.Empty(same.Take(0));

        var after = new FightKeys(Ours);
        number = Press(after, 0);
        Assert.Equal([Went(number)], after.Take(0));
        after.Answer(new(number, 0, 10), 150);
        for (var ms = 150; ms < 5_000; ms += 50)
        {
            Assert.Empty(after.Take(ms));
        }

        // An early one that the server let go first is shown when it says so.
        var early = AfterAShot();
        number = Press(early, 700);
        early.Answer(new(number, 0, 10), 820);
        Assert.Equal([Went(number)], early.Take(830));
        Assert.Empty(early.Take(1_000));
        Assert.Equal(0.99, early.SecondsLeft(Burst, 830), 9);
    }

    [Fact]
    public void ARefusedPressIsTakenBackAndSaysWhy()
    {
        // After it was shown.
        var keys = new FightKeys(Ours);
        var number = Press(keys, 0);
        keys.Take(0);
        keys.Answer(new(number, (byte)FightRefusal.Runs, 0), 120);
        Assert.Equal(0, keys.SecondsLeft(Burst, 120));
        Assert.Equal([No(number, FightRefusal.Runs)], keys.Take(120));
        Assert.Empty(keys.Take(2_000));

        // Before it was shown: it never is.
        number = Press(keys, 3_000);
        keys.Answer(new(number, (byte)FightRefusal.NobodyMarked, 0), 3_000);
        Assert.Equal([No(number, FightRefusal.NobodyMarked)], keys.Take(3_000));
        Assert.Equal(0, keys.SecondsLeft(Burst, 3_000));
        Assert.Empty(keys.Take(3_100));

        // Lit as the answer says, sooner or later than was thought; with no turn left no wait is shown.
        number = Press(keys, 4_000);
        keys.Take(4_000);
        keys.Answer(new(number, (byte)FightRefusal.Pause, 23), 4_100);
        Assert.Equal(2.3, keys.SecondsLeft(Burst, 4_100), 9);
        number = Press(keys, 6_400);
        keys.Take(6_400);
        keys.Answer(new(number, (byte)FightRefusal.Pause, 0), 6_500);
        Assert.Equal(0, keys.SecondsLeft(Burst, 6_500));
        Press(keys, 6_501);
    }

    // Said at once, whatever the key waits for, since the rules ask it before the pause; and no number is used.
    [Fact]
    public void WhatTheClientKnowsIsNeitherSentNorShown()
    {
        var keys = new FightKeys(Ours);
        foreach (var why in new[] { FightRefusal.NobodyMarked, FightRefusal.Down, FightRefusal.Runs, FightRefusal.Pause })
        {
            Assert.Null(keys.Press(Burst, why, 100));
            Assert.Equal(0, keys.SecondsLeft(Burst, 100));
            Assert.Equal([No(0, why)], keys.Take(100));
            Assert.Empty(keys.Take(110));
        }

        Assert.Equal(1, Press(keys, 200));
        Assert.Equal([Went(1)], keys.Take(200));
        Assert.Null(keys.Press(Burst, FightRefusal.Runs, 300));
        Assert.Equal([No(0, FightRefusal.Runs)], keys.Take(300));
        Assert.Equal(0.9, keys.SecondsLeft(Burst, 300), 9);
    }

    [Fact]
    public void APressWithNoAnswerIsTakenBackAfterASecond()
    {
        // A pause longer than the second, so that it is the taking back that lights the key.
        var keys = new FightKeys(Ours with { PauseTurns = 30 });
        var number = Press(keys, 0);
        keys.Take(0);
        Assert.Empty(keys.Take(999));
        Assert.Equal(2, keys.SecondsLeft(Burst, 1_000), 9);
        Assert.Equal([No(number)], keys.Take(1_000));
        Assert.Equal(0, keys.SecondsLeft(Burst, 1_000));
        Assert.Empty(keys.Take(1_001));

        // It comes later: only the pause is changed, and nothing is shown or taken back a second time.
        keys.Answer(new(number, 0, 25), 1_300);
        Assert.Empty(keys.Take(1_300));
        Assert.Equal(2.5, keys.SecondsLeft(Burst, 1_300), 9);
        keys.Answer(new(number, (byte)FightRefusal.Runs, 0), 1_400);
        Assert.Empty(keys.Take(1_400));
        Assert.Equal(0, keys.SecondsLeft(Burst, 1_400));

        // Unless another has been pressed since: that one's pause is its own.
        var next = Press(keys, 2_000);
        keys.Take(2_000);
        keys.Answer(new(number, 0, 1), 2_100);
        Assert.Equal(2.9, keys.SecondsLeft(Burst, 2_100), 9);
        Assert.Empty(keys.Take(2_100));
        keys.Answer(new(next, 0, 30), 2_200);
        Assert.Equal(3, keys.SecondsLeft(Burst, 2_200), 9);
    }

    // To one who has just stopped running the server may answer as late as this: it waits for the states that show it, the press came
    // just after a turn, and the line takes its time. The key goes dark once and lights once, whatever the answer is.
    [Theory]
    [InlineData(FightRefusal.None)]
    [InlineData(FightRefusal.Runs)]
    public void AnAnswerThatWaitedForOneToStopMovesTheKeyOnce(FightRefusal why)
    {
        const long answered = ((Cell.StopsTurns + 1) * 100) + 150;
        var keys = new FightKeys(Ours with { PauseTurns = 12, PressKeptTurns = 5 });
        var number = Press(keys, 0);
        var (shown, turned, dark) = (new List<PressShown>(), new List<long>(), false);
        for (var ms = 0L; ms <= 4_000; ms += 10)
        {
            if (ms == answered)
            {
                keys.Answer(new(number, (byte)why, why == FightRefusal.None ? (ushort)12 : (ushort)0), ms);
            }

            shown.AddRange(keys.Take(ms));
            if (keys.SecondsLeft(Burst, ms) > 0 != dark)
            {
                dark = !dark;
                turned.Add(ms);
            }
        }

        var goes = why == FightRefusal.None;
        Assert.Equal(goes ? [Went(number)] : [Went(number), No(number, why)], shown);
        Assert.Equal([0, goes ? answered + 1_200 : answered], turned);
    }

    // The server answers one that it keeps when it goes, so the second is counted from there.
    [Fact]
    public void TheSecondIsCountedFromWhenThePressCouldGo()
    {
        var keys = AfterAShot();
        var number = Press(keys, 600);
        Assert.Equal([Went(number)], keys.Take(1_000));
        Assert.Empty(keys.Take(1_999));
        Assert.Equal([No(number)], keys.Take(2_000));
        Assert.Equal(0, keys.SecondsLeft(Burst, 2_000));
    }

    // Of two that are not answered each is taken back by itself, and the older one does not light the key of the newer.
    [Fact]
    public void TwoThatAreNotAnsweredAreTwo()
    {
        var keys = new FightKeys(Ours with { PauseTurns = 7 });
        var first = Press(keys, 0);
        keys.Take(0);
        var second = Press(keys, 700);
        Assert.NotEqual(first, second);
        Assert.Equal([Went(second)], keys.Take(700));
        Assert.Equal([No(first)], keys.Take(1_000));
        Assert.Equal(0.4, keys.SecondsLeft(Burst, 1_000), 9);
        keys.Answer(new(second, (byte)FightRefusal.NobodyMarked, 0), 1_050);
        Assert.Equal([No(second, FightRefusal.NobodyMarked)], keys.Take(1_050));
    }

    // From the key itself: held down through five seconds of pictures, in each of which it is read, and then touched again.
    [Fact]
    public void AHeldKeyFiresOnce()
    {
        var (taps, numbers, keys) = (new KeyTaps(), new NumberKeys(), new FightKeys(Ours));
        var (sent, went) = (0, 0);
        void Picture(long ms, bool down)
        {
            taps.NextFrame();
            if (numbers.Look(taps.Pressed("fire", down), false, false, false, [], ms, burst: true).Fires && keys.Press(Burst, FightRefusal.None, ms) is { } press)
            {
                sent++;
                keys.Answer(new(press.Number, 0, 10), ms);
            }

            went += keys.Take(ms).Count(s => s.Went);
        }

        for (var ms = 0L; ms < 5_000; ms += 16)
        {
            Picture(ms, down: true);
        }

        Assert.Equal((1, 1), (sent, went));
        Picture(5_000, down: false);
        Picture(5_016, down: true);
        Assert.Equal((2, 2), (sent, went));
    }

    // Every other press is answered, half of those too late: no answer is taken for another's, and no two that wait have one number.
    [Fact]
    public void TheNumberGoesRoundAt255()
    {
        var keys = new FightKeys(Ours);
        var numbers = new List<byte>();
        for (var i = 0; i < 600; i++)
        {
            var at = 10_000L * i;
            var number = Press(keys, at);
            numbers.Add(number);
            Assert.Equal([Went(number)], keys.Take(at));
            if (i % 2 == 0)
            {
                // Of the one before this, which was taken back long ago.
                if (i > 0)
                {
                    keys.Answer(new(numbers[i - 1], (byte)FightRefusal.Runs, 0), at + 50);
                    Assert.Empty(keys.Take(at + 50));
                    Assert.Equal(0.95, keys.SecondsLeft(Burst, at + 50), 9);
                }

                keys.Answer(new(number, 0, 10), at + 100);
                Assert.Empty(keys.Take(at + 5_000));
            }
            else
            {
                Assert.Equal([No(number)], keys.Take(at + 5_000));
            }
        }

        Assert.Equal((byte)255, numbers[254]);
        Assert.DoesNotContain((byte)0, numbers); // what was never sent has that one
        Assert.Equal(numbers[..255], numbers[255..510]);
    }

    [Theory]
    [InlineData(7, 0, 700)]
    [InlineData(23, 0, 2_300)]
    [InlineData(7, 12, 1_200)] // its own recovery, where that is longer
    public void ThePauseIsTheFiles(int pauseTurns, int recoveryTurns, long lit)
    {
        var abilities = Ours.Abilities.ToDictionary(a => a.Key, a => a.Value);
        abilities[Burst] = abilities[Burst] with { RecoveryTurns = recoveryTurns };
        var keys = new FightKeys(Ours with { PauseTurns = pauseTurns, PressKeptTurns = 0, Abilities = abilities });
        Press(keys, 0);
        keys.Take(0);
        Assert.Equal(lit / 1_000.0, keys.SecondsLeft(Burst, 0), 9);
        Assert.Null(keys.Press(Burst, FightRefusal.None, lit - 1));
        Assert.Equal(0, keys.SecondsLeft(Burst, lit));
        Press(keys, lit);
    }

    // The answer to the first comes when the next is pressed already: what it says of the pause is not of the one that waits.
    [Fact]
    public void AnAnswerFromBeforeTheOneThatWaitsMovesNoPause()
    {
        var keys = new FightKeys(Ours);
        var first = Press(keys, 0);
        keys.Take(0);
        var next = Press(keys, 700);
        keys.Answer(new(first, 0, 10), 800);
        Assert.Equal(0.2, keys.SecondsLeft(Burst, 800), 9);
        Assert.Empty(keys.Take(999));
        Assert.Equal([Went(next)], keys.Take(1_000));
    }

    // The first is lost, and the server, which knows of no pause, lets the next go at once. What it says of that one's pause holds, both
    // before and after the first is taken back, and a touch in the middle of it is not sent.
    [Theory]
    [InlineData(850)]
    [InlineData(950)]
    [InlineData(1_050)] // the first is taken back already
    public void ALostPressDoesNotLightTheKeyOfTheNext(long answered)
    {
        var keys = new FightKeys(Ours with { PauseTurns = 12, PressKeptTurns = 5 });
        var first = Press(keys, 0);
        keys.Take(0);
        var next = Press(keys, 700);
        var (lit, shown) = (answered + 1_200, new List<PressShown>());
        for (var ms = 700L; ms <= lit; ms += 10)
        {
            if (ms == answered)
            {
                keys.Answer(new(next, 0, 12), ms);
            }

            shown.AddRange(keys.Take(ms));

            // While the next one waits, the key is dark to where it goes: also as the first is taken back.
            Assert.Equal((ms < answered ? 1_200 - ms : lit - ms) / 1_000.0, keys.SecondsLeft(Burst, ms), 9);
            if (ms >= answered && ms < lit - 500)
            {
                Assert.Null(keys.Press(Burst, FightRefusal.None, ms));
            }
        }

        Assert.Equal(answered < 1_000 ? [Went(next), No(first)] : [No(first), Went(next)], shown);
        Press(keys, lit);
    }

    // The answers come in the wrong order: what is said of the older one moves nothing, whether it went or not, and whether it is taken back by then.
    [Theory]
    [InlineData(FightRefusal.None, 900)]
    [InlineData(FightRefusal.None, 1_300)]
    [InlineData(FightRefusal.Runs, 900)]
    [InlineData(FightRefusal.Runs, 1_300)]
    public void AnAnswerThatComesAfterTheNextOnesMovesNoPause(FightRefusal why, long late)
    {
        foreach (byte turnsLeft in new byte[] { 0, 30 })
        {
            var keys = new FightKeys(Ours with { PauseTurns = 12, PressKeptTurns = 5 });
            var first = Press(keys, 0);
            keys.Take(0);
            var next = Press(keys, 700);
            keys.Answer(new(next, 0, 12), 850);
            Assert.Equal([Went(next)], keys.Take(850));
            Assert.Equal(late > 1_000 ? [No(first)] : [], keys.Take(late - 10));
            keys.Answer(new(first, (byte)why, turnsLeft), late);
            Assert.Equal((2_050 - late) / 1_000.0, keys.SecondsLeft(Burst, late), 9);
            Assert.Equal(why != FightRefusal.None && late < 1_000 ? [No(first, why)] : [], keys.Take(late));
            Assert.Empty(keys.Take(1_500));
            Assert.Equal(0.55, keys.SecondsLeft(Burst, 1_500), 9);
        }
    }

    // The next is refused while the first is still not answered: the key is dark as that answer says, and stays so when the first is taken back.
    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void ARefusedPressSetsThePauseThoughAnOlderIsNotAnswered(byte turnsLeft)
    {
        var keys = new FightKeys(Ours with { PauseTurns = 12, PressKeptTurns = 5 });
        var first = Press(keys, 0);
        keys.Take(0);
        var next = Press(keys, 700);
        keys.Answer(new(next, (byte)FightRefusal.NobodyMarked, turnsLeft), 800);
        Assert.Equal([No(next, FightRefusal.NobodyMarked)], keys.Take(800));
        Assert.Equal(turnsLeft / 10.0, keys.SecondsLeft(Burst, 800), 9);
        Assert.Equal([No(first)], keys.Take(1_000));
        Assert.Equal(Math.Max(0, turnsLeft - 2) / 10.0, keys.SecondsLeft(Burst, 1_000), 9);
    }

    // A number that was never sent, and one that the server made up.
    [Fact]
    public void AnAnswerToNothingChangesNothing()
    {
        var keys = new FightKeys(Ours);
        keys.Answer(new(0, (byte)FightRefusal.Pause, 50), 0);
        keys.Answer(new(9, 0, 50), 0);
        Assert.Equal(0, keys.SecondsLeft(Burst, 0));
        Assert.Empty(keys.Take(0));
        Assert.Throws<ArgumentNullException>(() => keys.Answer(null!, 0));
    }

    // The heavy shot. In these figures it takes aim for 600 and recovers for 5 500 from the press.
    private const FightAbility Heavy = FightAbility.CoveringFire;

    private static PressShown Aims(byte number) => new(number, Heavy, true, FightRefusal.None);

    // The number 0 is the aim's: it ended. Every other is a press that did not go, and ends the aim that was shown for it, if any was.
    private static PressShown NoAim(byte number, FightRefusal why = FightRefusal.None) => new(number, Heavy, false, why) { EndsAim = number == 0 };

    private static byte PressHeavy(FightKeys keys, long nowMs)
    {
        var press = keys.Press(Heavy, FightRefusal.None, nowMs);
        Assert.NotNull(press);
        Assert.Equal((byte)Heavy, press.Ability);
        return press.Number;
    }

    private static (double One, double Two) Dark(FightKeys keys, long nowMs) =>
        (Math.Round(keys.SecondsLeft(Burst, nowMs), 9), Math.Round(keys.SecondsLeft(Heavy, nowMs), 9));

    // 2 is pressed at 0 by one who stands, and the server says that it goes.
    private static FightKeys Aiming()
    {
        var keys = new FightKeys(Ours);
        var number = PressHeavy(keys, 0);
        keys.Take(0);
        keys.Feet(true, 0);
        keys.Answer(new(number, 0, 55), 0);
        return keys;
    }

    [Fact]
    public void TwoShowsAnAimAtOnceAndNoShot()
    {
        var keys = new FightKeys(Ours);
        Assert.Null(keys.Aim);
        var number = PressHeavy(keys, 0);
        Assert.Equal([Aims(number)], keys.Take(0));
        Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);

        // By this the match knows it from a shot.
        Assert.True(keys.IsHeavy(Heavy));
        Assert.False(keys.IsHeavy(Burst));

        // It is told once, and stands till the server says that the burst went, also a little after its time.
        keys.Answer(new(number, 0, 55), 150);
        Assert.Empty(keys.Take(150));
        Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);
        Assert.Empty(keys.Take(750));
        Assert.NotNull(keys.Aim);
        keys.Fired();
        Assert.Null(keys.Aim);
        Assert.Empty(keys.Take(5_000));

        // One that the server let go before the client did begins when it is shown.
        var early = AfterAShot();
        number = PressHeavy(early, 700);
        Assert.Null(early.Aim);
        early.Answer(new(number, 0, 55), 900);
        Assert.Equal([Aims(number)], early.Take(910));
        Assert.Equal(new OwnAim(Heavy, 900, 1_500), early.Aim);
    }

    [Fact]
    public void BothKeysAreDarkFromThePress()
    {
        var keys = new FightKeys(Ours);
        var number = PressHeavy(keys, 0);
        keys.Take(0);
        Assert.Equal((1.6, 5.5), Dark(keys, 0));
        Assert.Null(keys.Press(Burst, FightRefusal.None, 1_199));
        Assert.Null(keys.Press(Heavy, FightRefusal.None, 1_199));
        Assert.Empty(keys.Take(1_199));

        // The answer comes a little later, and the whole of it is counted from there.
        keys.Answer(new(number, 0, 55), 100);
        Assert.Equal((1.6, 5.5), Dark(keys, 100));

        // 1 waits for the pause alone, and is kept as ever.
        var one = Press(keys, 1_300);
        Assert.Equal([Went(one)], keys.Take(1_700));
        Assert.Equal((1, 3.9), Dark(keys, 1_700));

        // What is said of 1 is said of the pause: 2 recovers as before.
        keys.Answer(new(one, 0, 10), 1_800);
        Assert.Equal((1, 3.8), Dark(keys, 1_800));
    }

    [Fact]
    public void AfterOneTwoWaitsForTheSamePause()
    {
        var keys = new FightKeys(Ours);
        Press(keys, 0);
        keys.Take(0);
        Assert.Equal((1, 1), Dark(keys, 0));
        Assert.Null(keys.Press(Heavy, FightRefusal.None, 599));
        var number = PressHeavy(keys, 600);
        Assert.Empty(keys.Take(999));
        Assert.Null(keys.Aim);
        Assert.Equal([No(1), Aims(number)], keys.Take(1_000));
        Assert.Equal(new OwnAim(Heavy, 1_000, 1_600), keys.Aim);
        Assert.Equal((1.6, 5.5), Dark(keys, 1_000));

        // A reply has a clock of its own.
        Assert.Equal(0, keys.SecondsLeft(FightAbility.CoolingPulse, 1_000));
    }

    [Fact]
    public void MyOwnStepEndsWhatIsShownAtOnce()
    {
        var keys = new FightKeys(Ours);
        PressHeavy(keys, 0);
        keys.Take(0);
        keys.Feet(true, 50);
        Assert.NotNull(keys.Aim);
        keys.Feet(false, 300);
        Assert.Null(keys.Aim);
        Assert.Empty(keys.Take(300));

        // The keys wait for the answer, and to stand still again begins nothing.
        Assert.Equal((1.3, 5.2), Dark(keys, 300));
        keys.Feet(true, 350);
        Assert.Null(keys.Aim);

        // The server says it later, and why is said then.
        keys.Answer(new(1, 0, 55), 350);
        keys.Answer(new(0, (byte)FightRefusal.Broke, 33), 450);
        Assert.Equal([NoAim(0, FightRefusal.Broke)], keys.Take(450));
        Assert.Equal(3.3, keys.SecondsLeft(Heavy, 450), 9);
    }

    // His last step is still in his feet as he presses, and it is the server that waits for it to be over.
    [Theory]
    [InlineData(400)] // a jog
    [InlineData(900)] // a run
    public void WhoStopsAsHePressesKeepsHisAim(int cmPerSecond)
    {
        var keys = new FightKeys(Ours);
        void Feet(int speed, long nowMs) => keys.Feet(Signature.MovementFromSpeed(speed) == Movement.Still, nowMs);
        Feet(cmPerSecond, 0);
        PressHeavy(keys, 0);
        keys.Take(0);
        Feet(cmPerSecond, 0);
        Feet(cmPerSecond, 16);
        Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);
        for (var ms = 33L; ms <= 600; ms += 16)
        {
            Feet(0, ms);
            keys.Take(ms);
            Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);
        }

        // From when he has stood, his step counts.
        Feet(cmPerSecond, 610);
        Assert.Null(keys.Aim);
    }

    [Fact]
    public void ABurstAfterMyOwnStepIsShownAsTold()
    {
        var keys = Aiming();
        keys.Feet(false, 300);
        keys.Fired();
        keys.Feet(true, 700);
        for (var ms = 700L; ms < 6_000; ms += 50)
        {
            Assert.Empty(keys.Take(ms));
            Assert.Null(keys.Aim);
        }

        // It cost all that it costs.
        Assert.Equal((0.9, 4.8), Dark(keys, 700));

        // And the burst is shown as it is told, wherever his feet are.
        var match = ClientProject.RepoFile("client", "Match.cs").ReplaceLineEndings("\n");
        Assert.Contains("shots.Take(told, OwnId, (long)Time.GetTicksMsec());\n                TakeOwnBurst(told);", match, StringComparison.Ordinal);
    }

    [Fact]
    public void ABrokenAimLightsTheKeysAsTheServerSays()
    {
        var keys = Aiming();
        keys.Answer(new(0, (byte)FightRefusal.Broke, 33), 400);
        Assert.Null(keys.Aim);
        Assert.Equal([NoAim(0, FightRefusal.Broke)], keys.Take(400));
        Assert.Equal((0.6, 3.3), Dark(keys, 400));
        Assert.Equal(0, keys.SecondsLeft(Burst, 1_000));

        // Said twice it is the same.
        keys.Answer(new(0, (byte)FightRefusal.Broke, 33), 400);
        Assert.Empty(keys.Take(400));
        Assert.Equal((0.6, 3.3), Dark(keys, 400));
    }

    [Fact]
    public void AStoppedAimSaysWhy()
    {
        var keys = Aiming();
        keys.Answer(new(0, (byte)FightRefusal.Stopped, 33), 700);
        Assert.Equal([NoAim(0, FightRefusal.Stopped)], keys.Take(700));
        Assert.Empty(keys.Take(701));
        Assert.Null(keys.Aim);

        // He stood his time out, so the pause is counted from there.
        Assert.Equal((0.9, 3.3), Dark(keys, 700));
    }

    [Fact]
    public void AnAimThatIsNotHeardOfAgainEnds()
    {
        const long over = 600 + FightKeys.AnswerMs;
        var keys = Aiming();
        Assert.Empty(keys.Take(over - 1));
        Assert.NotNull(keys.Aim);
        Assert.Empty(keys.Take(over));
        Assert.Null(keys.Aim);
        Assert.Equal((0, 3.9), Dark(keys, over));

        // What the server says after that moves the key, and nothing is said.
        keys.Answer(new(0, (byte)FightRefusal.Stopped, 20), over + 100);
        Assert.Empty(keys.Take(over + 100));
        Assert.Equal((0, 2), Dark(keys, over + 100));

        // Nor of a press that was never answered; that one costs nothing.
        keys = new FightKeys(Ours);
        PressHeavy(keys, 0);
        keys.Take(0);
        Assert.Empty(keys.Take(over - 1));
        Assert.NotNull(keys.Aim);
        Assert.Equal([NoAim(1)], keys.Take(over));
        Assert.Null(keys.Aim);
        Assert.Equal((0, 0), Dark(keys, over));
    }

    [Fact]
    public void ARefusedAimIsTakenBack()
    {
        var keys = new FightKeys(Ours);
        var number = PressHeavy(keys, 0);
        keys.Take(0);
        keys.Answer(new(number, (byte)FightRefusal.Moves, 0), 300);
        Assert.Null(keys.Aim);
        Assert.Equal([NoAim(number, FightRefusal.Moves) with { EndsAim = true }], keys.Take(300));
        Assert.Equal((0, 0), Dark(keys, 300));

        // One that waits for the pause after 1 leaves that pause as it was.
        keys = AfterAShot();
        number = PressHeavy(keys, 600);
        keys.Answer(new(number, (byte)FightRefusal.Moves, 1), 900);
        Assert.Equal([NoAim(number, FightRefusal.Moves)], keys.Take(900));
        Assert.Equal((0.1, 0.1), Dark(keys, 900));
        Assert.Null(keys.Aim);
        Assert.Empty(keys.Take(5_000));

        // What is said of 2 when it is not ready is of 2 alone.
        number = PressHeavy(keys, 6_000);
        keys.Take(6_000);
        keys.Answer(new(number, (byte)FightRefusal.Recovers, 30), 6_100);
        Assert.Equal((0, 3), Dark(keys, 6_100));
    }

    [Fact]
    public void AFallEndsIt()
    {
        var keys = Aiming();
        keys.Falls();
        Assert.Null(keys.Aim);
        for (var ms = 100L; ms < 3_000; ms += 50)
        {
            Assert.Empty(keys.Take(ms));
        }

        // Also one that is not answered yet.
        keys = new FightKeys(Ours);
        var number = PressHeavy(keys, 0);
        keys.Take(0);
        keys.Falls();
        keys.Answer(new(number, 0, 55), 100);
        Assert.Empty(keys.Take(100));
        Assert.Null(keys.Aim);
    }

    // He stood as he pressed, a little before it could go, and went on before it did.
    [Fact]
    public void WhoHasGoneOnBeforeItCouldGoIsShownNoAim()
    {
        foreach (var stands in new[] { true, false })
        {
            var keys = AfterAShot();
            keys.Feet(true, 600); // before the press, which says nothing
            PressHeavy(keys, 700);
            keys.Feet(stands, 700);
            keys.Feet(false, 900);
            keys.Take(1_000);
            keys.Feet(false, 1_000);

            // One who has not stood since the press may have stopped just now.
            Assert.Equal(stands, keys.Aim is null);
            keys.Feet(true, 1_016);
            Assert.Equal(stands, keys.Aim is null);
        }

        // The same where the server lets it go first.
        var early = AfterAShot();
        var number = PressHeavy(early, 700);
        early.Feet(true, 700);
        early.Answer(new(number, 0, 55), 900);
        early.Take(910);
        early.Feet(false, 910);
        Assert.Null(early.Aim);
    }

    // The press is taken back by then: only the keys follow what the server says, and it is the later word that holds.
    [Fact]
    public void WhatIsSaidOfAHeavyTooLateMovesTheKeysAlone()
    {
        FightKeys TakenBack()
        {
            var keys = new FightKeys(Ours);
            PressHeavy(keys, 0);
            keys.Take(0);
            Assert.Equal([NoAim(1)], keys.Take(1_600));
            return keys;
        }

        var went = TakenBack();
        went.Answer(new(1, 0, 55), 1_700);
        Assert.Empty(went.Take(1_700));
        Assert.Null(went.Aim);
        Assert.Equal((1.6, 5.5), Dark(went, 1_700));
        went.Answer(new(0, (byte)FightRefusal.Broke, 33), 1_800);
        Assert.Empty(went.Take(1_800));
        Assert.Equal((0.9, 3.3), Dark(went, 1_800));

        var refused = TakenBack();
        refused.Answer(new(1, (byte)FightRefusal.Recovers, 20), 1_700);
        Assert.Empty(refused.Take(1_700));
        Assert.Equal((0, 2), Dark(refused, 1_700));
    }

    // All that the server has judged is over. What it has not answered yet it judges after that, and it is as ever.
    [Fact]
    public void WhenAllAreMadeWholeNothingWaits()
    {
        var keys = Aiming();
        keys.MadeWhole();
        Assert.Null(keys.Aim);
        Assert.Equal((0, 0), Dark(keys, 300));
        Assert.Empty(keys.Take(300));
        var number = PressHeavy(keys, 300);
        Assert.Equal([Aims(number)], keys.Take(300));

        keys.MadeWhole();
        Assert.Equal(new OwnAim(Heavy, 300, 900), keys.Aim);
        Assert.Equal((1.6, 5.5), Dark(keys, 300));
        keys.Answer(new(number, 0, 55), 400);
        Assert.Equal((1.6, 5.5), Dark(keys, 400));
        Assert.NotNull(keys.Aim);

        // 2 has recovered when it is so, though 1 is not answered yet.
        keys = Aiming();
        var one = Press(keys, 1_600);
        keys.Take(1_600);
        keys.MadeWhole();
        Assert.Equal((1, 1), Dark(keys, 1_600));
        keys.Answer(new(one, 0, 10), 1_700);
        Assert.Equal((1, 1), Dark(keys, 1_700));

        // The match tells of it once, when it becomes so: another cell server says the same to all who come there.
        var trial = ClientProject.RepoFile("client", "Match.Trial.cs").ReplaceLineEndings("\n");
        Assert.Contains("var wasWhole = trial.State == TrialState.Whole;\n        says.Take(told, trial,", trial, StringComparison.Ordinal);
        Assert.Contains("if (!wasWhole && trial.State == TrialState.Whole)\n        {\n            fight?.MadeWhole();", trial, StringComparison.Ordinal);
    }

    // He has let go of it himself. What he waits for stands.
    [Fact]
    public void WhoAsksToLogOutTakesAimNoMore()
    {
        var keys = Aiming();
        keys.Falls();
        Assert.Null(keys.Aim);
        Assert.Equal((1.3, 5.2), Dark(keys, 300));
        var leaving = ClientProject.RepoFile("client", "Match.Leaving.cs").ReplaceLineEndings("\n");
        Assert.Contains("SendReliable(new LogOutAsk(on));\n        if (on)\n        {\n            fight?.Falls();\n        }", leaving, StringComparison.Ordinal);
    }

    // Hands that are put to work end it here at once, as a step does, and the server says why. He ends it himself: what he waits for stands, longer than after a step.
    [Fact]
    public void MyOwnHandsAtWorkEndIt()
    {
        var keys = Aiming();
        keys.Hands(false);
        Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);
        keys.Hands(true);
        Assert.Null(keys.Aim);
        Assert.Empty(keys.Take(300));
        Assert.Equal((1.3, 5.2), Dark(keys, 300));

        // To take them away again begins nothing.
        keys.Hands(false);
        keys.Feet(true, 350);
        Assert.Null(keys.Aim);

        keys.Answer(new(0, (byte)FightRefusal.HandsBusy, 51), 400);
        Assert.Equal([NoAim(0, FightRefusal.HandsBusy)], keys.Take(400));
        Assert.Equal((1.2, 5.1), Dark(keys, 400));
        Assert.Empty(keys.Take(5_000));
        Assert.Null(keys.Aim);

        // It is said as why every aim ended is said, for its time: he has let go again before the answer is here, and 2 is dark for seconds.
        var says = new GameSays();
        says.LookAtHands(true, 390);
        says.LookAtHands(false, 395);
        says.Take(NoAim(0, FightRefusal.HandsBusy), 400);
        foreach (var (areBusy, ms) in new[] { (false, 410L), (true, 1_000L), (false, 1_100L), (false, 3_300L) })
        {
            says.LookAtHands(areBusy, ms);
            Assert.Equal(new Word(WordKind.NotFired, (int)FightRefusal.HandsBusy), says.Now(ms));
        }

        var moved = new GameSays();
        moved.Take(NoAim(0, FightRefusal.Broke), 400);
        foreach (var ms in new[] { 3_300L, 3_400L, 3_500L, 5_000L })
        {
            Assert.Equal(moved.Now(ms) is null, says.Now(ms) is null);
        }

        // Of a press that did not go it is said at the work and no longer, also after such an end.
        says.Take(NoAim(9, FightRefusal.HandsBusy), 6_000);
        says.LookAtHands(true, 6_010);
        Assert.NotNull(says.Now(6_010));
        says.LookAtHands(false, 6_020);
        Assert.Null(says.Now(6_020));
    }

    // The hands were put to work before the server had begun the aim, and it says that the press does not go. An aim was shown and is no more, so why stands its
    // time; and both keys can be pressed at once.
    [Fact]
    public void AnAimThatNeverBeganIsSaidToBeOverToo()
    {
        var (keys, says) = (new FightKeys(Ours), new GameSays());
        var number = PressHeavy(keys, 0);
        Assert.Equal([Aims(number)], keys.Take(0));
        keys.Hands(true);
        keys.Hands(false);
        Assert.Null(keys.Aim);
        keys.Answer(new(number, (byte)FightRefusal.HandsBusy, 0), 150);
        var shown = Assert.Single(keys.Take(150));
        Assert.Equal(NoAim(number, FightRefusal.HandsBusy) with { EndsAim = true }, shown);
        Assert.Equal((0, 0), Dark(keys, 150));
        says.Take(shown, 150);
        says.LookAtHands(false, 160);
        Assert.Equal(new Word(WordKind.NotFired, (int)FightRefusal.HandsBusy), says.Now(160));
        Assert.Empty(keys.Take(5_000));

        // One that waited for the pause was shown no aim yet.
        keys = AfterAShot();
        number = PressHeavy(keys, 700);
        keys.Answer(new(number, (byte)FightRefusal.HandsBusy, 2), 800);
        Assert.Equal([NoAim(number, FightRefusal.HandsBusy)], keys.Take(800));
    }

    // The server may have had the shot away before it heard of the hands, or never hear of them: then it is shown as it is told.
    [Fact]
    public void WhatComesAllTheSameAfterMyHandsIsAsTold()
    {
        var keys = Aiming();
        keys.Hands(true);
        keys.Fired();
        Assert.Empty(keys.Take(700));
        Assert.Equal((0.9, 4.8), Dark(keys, 700));

        // And of one that nothing more is heard of nothing is said.
        keys = Aiming();
        keys.Hands(true);
        Assert.Empty(keys.Take(600 + FightKeys.AnswerMs));
        keys.Answer(new(0, (byte)FightRefusal.HandsBusy, 40), 1_700);
        Assert.Empty(keys.Take(1_700));
        Assert.Equal((0, 4), Dark(keys, 1_700));

        // One that waits for the pause when the hands are put to work is shown no aim for longer than a picture.
        keys = AfterAShot();
        PressHeavy(keys, 700);
        keys.Hands(true);
        keys.Take(1_000);
        keys.Hands(true);
        Assert.Null(keys.Aim);
    }

    // By the question that the keys, the body and the word ask too, and with each state that says so: the server hears of it when the aim ends here.
    [Fact]
    public void TheMatchTellsOfTheHandsWithTheStateThatIsSent()
    {
        var match = ClientProject.RepoFile("client", "Match.cs").ReplaceLineEndings("\n");
        Assert.Contains("workHold.Presses), shotWaits.MustArrive(busy));\n            fight?.Hands(busy);\n", match, StringComparison.Ordinal);
        Assert.Single(ClientProject.Code().SelectMany(c => c.Text.Split('\n')), l => l.Contains(".Hands(busy)", StringComparison.Ordinal) || l.Contains(".Hands(HandsAreBusy)", StringComparison.Ordinal));
    }

    // Esc lets go of the mark and not of the aim: nobody is there when it is done, and the server says so then. The window ends nothing of itself.
    [Fact]
    public void ToLetGoOfTheMarkEndsItWhenItIsDone()
    {
        var (keys, mark, says) = (Aiming(), new MarkHeld(), new GameSays());
        mark.Take([new(7, new State(0, 0, 0), Marked: true)], 0);
        Assert.Equal(EscDoes.Unmarks, GuiKeys.Esc(false, false, false, false, false, false, mark.Holds(200)));
        Assert.NotNull(mark.LetGo(200));
        for (var ms = 200L; ms <= 700; ms += 50)
        {
            says.LookAtMark(mark.Target is not null, ms);
            Assert.Empty(keys.Take(ms));
            Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);
        }

        keys.Answer(new(0, (byte)FightRefusal.Stopped, 33), 750);
        Assert.Equal([NoAim(0, FightRefusal.Stopped)], keys.Take(750));
        says.Take(NoAim(0, FightRefusal.Stopped), 750);
        says.LookAtMark(false, 760);
        Assert.Equal(new Word(WordKind.NotFired, (int)FightRefusal.Stopped), says.Now(760));
        Assert.Null(keys.Aim);
    }

    // A click on another ends no aim, and begins none over before the server has: at its answer the whole of it is left again. The burst is shown as told, and it
    // alone knows at whom it goes.
    [Fact]
    public void AClickOnAnotherLeavesTheAimAndTheServerSaysAtWhom()
    {
        var (keys, mark) = (Aiming(), new MarkHeld());
        mark.Take([new(7, new State(0, 0, 0), Marked: true)], 0);
        Assert.Equal(new Mark(8), mark.Click(8, 500));
        Assert.Equal((true, 0), (mark.Holds(500), mark.FiredAt(500)));
        Assert.Empty(keys.Take(550));
        Assert.Equal(new OwnAim(Heavy, 0, 600), keys.Aim);

        // It goes for the whole time from there, the pause is counted from its new end, and 2 waits as after a press that goes now.
        keys.Answer(new(0, 0, 55), 590);
        Assert.Equal(new OwnAim(Heavy, 590, 1_190), keys.Aim);
        Assert.Equal((1.6, 5.5), Dark(keys, 590));
        foreach (var ms in new[] { 600L, 1_190, 600 + FightKeys.AnswerMs, 1_189 + FightKeys.AnswerMs })
        {
            Assert.Empty(keys.Take(ms));
            Assert.Equal(new OwnAim(Heavy, 590, 1_190), keys.Aim);
        }

        // It was fired at 8 before a state had shown that 8 is marked.
        ShotsShown shots = new();
        shots.Take(new ShotsTold(12, [new(1, 8, (byte)Heavy, 2, 6)]), 1, 1_250);
        keys.Fired();
        Assert.Null(keys.Aim);
        Assert.Equal(7, mark.Target?.PlayerId);
        Assert.NotEmpty(shots.Now(1_250));
        Assert.All(shots.Now(1_250), s => Assert.Equal((1, 8), (s.Shooter, s.Target)));
        Assert.Equal(8, shots.FiresLongAt(1, 1_250));

        // And 2 may be pressed as soon as another is asked for: the server has the click first.
        var fight = ClientProject.RepoFile("client", "Match.Fight.cs").ReplaceLineEndings("\n");
        var known = fight[fight.IndexOf("private FightRefusal WhyNotAim(long now) =>", StringComparison.Ordinal)..];
        Assert.Contains("!markHeld.Holds(now) ? FightRefusal.NobodyMarked", known[..known.IndexOf(';', StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    // What ends it afterwards ends the one that is taken now: after a step the pause is counted from when it began over, as the server counts it.
    [Fact]
    public void AnAimThatIsBegunOverEndsAsAnyOther()
    {
        var keys = Aiming();
        keys.Answer(new(0, 0, 55), 300);
        keys.Feet(true, 350);
        keys.Feet(false, 500);
        Assert.Null(keys.Aim);
        keys.Answer(new(0, (byte)FightRefusal.Broke, 33), 600);
        Assert.Equal([NoAim(0, FightRefusal.Broke)], keys.Take(600));
        Assert.Equal((0.7, 3.3), Dark(keys, 600));

        // One that is shown no more is not shown again, and without an aim it says nothing. The end of it comes all the same.
        keys = Aiming();
        keys.Hands(true);
        keys.Answer(new(0, 0, 55), 200);
        Assert.Null(keys.Aim);
        Assert.Equal((1.6, 5.5), Dark(keys, 200));
        Assert.Empty(keys.Take(600 + FightKeys.AnswerMs));
        keys.Answer(new(0, (byte)FightRefusal.HandsBusy, 45), 600 + FightKeys.AnswerMs);
        Assert.Equal([NoAim(0, FightRefusal.HandsBusy)], keys.Take(600 + FightKeys.AnswerMs));

        keys = new(Ours);
        keys.Answer(new(0, 0, 55), 0);
        Assert.Null(keys.Aim);
        Assert.Equal((0, 0), Dark(keys, 0));
    }

    // The match: an aim is no shot, a step is asked for by how fast he goes, and a way that is asked for stops the press here.
    [Fact]
    public void TheMatchTellsAnAimFromAShot()
    {
        var fight = ClientProject.RepoFile("client", "Match.Fight.cs").ReplaceLineEndings("\n");
        Assert.Contains("if (!fight.IsHeavy(shown.Ability))\n            {\n                shotsShown += shown.Went ? 1 : 0;\n                shots.Own(", fight, StringComparison.Ordinal);
        Assert.Contains("fight.Feet(Signature.MovementFromSpeed((int)Math.Round(OwnSpeed() * 100)) == Movement.Still, now);", fight, StringComparison.Ordinal);
        Assert.Contains("fight.Falls();", fight, StringComparison.Ordinal);
        var known = fight[fight.IndexOf("private FightRefusal WhyNotAim(long now) =>", StringComparison.Ordinal)..];
        known = known[..known.IndexOf(';', StringComparison.Ordinal)];
        Assert.Contains("Asked() != Vector2.Zero ? FightRefusal.Moves", known, StringComparison.Ordinal);
        Assert.DoesNotContain("OwnSpeed", known, StringComparison.Ordinal);
        Assert.DoesNotContain("FightRefusal.Runs", known, StringComparison.Ordinal);
    }
}

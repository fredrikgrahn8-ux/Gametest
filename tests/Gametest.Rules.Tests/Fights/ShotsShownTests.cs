using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;

namespace Gametest.Rules.Tests.Fights;

// The shots that a client shows: its own at the press, and all that it is told of, each once. Times are in milliseconds.
public class ShotsShownTests
{
    private const FightAbility Burst = FightAbility.ControlledBurst;
    private const FightAbility Long = FightAbility.CoveringFire;
    private const int Me = 1;
    private const int Him = 2;

    private static PressShown Went(byte number) => new(number, Burst, true, FightRefusal.None);

    private static PressShown No(byte number, FightRefusal why = FightRefusal.Runs) => new(number, Burst, false, why);

    private static ToldShot Shot(int shooter, int target, FightHeft heft = FightHeft.Hit, byte ago = 0, FightAbility ability = Burst) => new(shooter, target, (byte)ability, (byte)heft, ago);

    private static ShotsTold Told(uint turn, params ToldShot[] shots) => new(turn, shots);

    // Without the number, which says only which is which.
    private static (int Shooter, int Target, long AtMs, bool Fires, FightHeft? Heft)[] Seen(ShotsShown shots, long nowMs) =>
        [.. shots.Now(nowMs).Select(s => (s.Shooter, s.Target, s.AtMs, s.Fires, s.Heft))];

    [Fact]
    public void TheOwnShotFiresAtThePressAndNotAgainWhenTold()
    {
        var shots = new ShotsShown();
        shots.Own(Went(7), Me, Him, 1_000);
        Assert.Equal([(Me, Him, 1_000, true, null)], Seen(shots, 1_000));

        shots.Take(Told(50, Shot(Me, Him, FightHeft.Bite)), Me, 1_300);
        var seen = Seen(shots, 1_300);
        Assert.Equal([(Me, Him, 1_000, true, null), (Me, Him, 1_300, false, FightHeft.Bite)], seen);
        Assert.Single(seen, s => s.Fires);
    }

    [Fact]
    public void TheHeftComesOnlyWhenItIsTold()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 0);
        for (var ms = 0; ms < 2_000; ms += 10)
        {
            Assert.DoesNotContain(shots.Now(ms), s => s.Heft is not null);
        }

        // One that did nothing says no more than the press did.
        shots.Own(Went(2), Me, Him, 2_000);
        shots.Take(Told(9, Shot(Me, Him, FightHeft.None)), Me, 2_100);
        Assert.Equal([(Me, Him, 2_000, true, null)], Seen(shots, 2_400));

        // Another's is seen fired all the same, and has none to show.
        shots.Take(Told(12, Shot(Him, Me, FightHeft.None)), Me, 4_000);
        Assert.Equal([(Him, Me, 4_000, true, null)], Seen(shots, 4_000));
    }

    // Whom it was fired at is told after it began, and what took of it with that. When it is only heard of that it did harm, nothing is said of the cover.
    [Fact]
    public void WhatTookOfItIsToldWithWhomItWasFiredAt()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 0, FightHeft.None) with { By = (byte)Covered.Solid }), Me, 1_000);
        Assert.Null(Assert.Single(shots.Now(1_000)).By);
        shots.Take(Told(101, Shot(Him, 3, FightHeft.Graze, ago: 1) with { By = (byte)Covered.Solid }), Me, 1_050);
        Assert.Equal((3, Covered.Solid, true), Assert.Single(shots.Now(1_050).Select(s => (s.Target, s.By, s.Fires))));

        // Nobody has said yet whether it did harm: nothing of the cover either. One that did, and that nothing covered from, is told to be open.
        shots.Take(Told(120, Shot(Him, 3, FightHeft.None), Shot(4, 3, FightHeft.Graze), Shot(5, 3, FightHeft.None) with { By = (byte)Covered.Hidden }, Shot(6, 3) with { By = 200 }), Me, 3_000);
        Assert.Equal([null, Covered.Open, Covered.Hidden, null], shots.Now(3_000).Select(s => s.By));

        // Of one that nobody saw fired it is not said.
        shots.Take(Told(140, Shot(0, 3) with { By = (byte)Covered.Thin }), Me, 5_000);
        Assert.Null(Assert.Single(shots.Now(5_000)).By);
    }

    // The last round may strike the thing, and that spark is seen for as long as it is.
    [Fact]
    public void AShotIsDrawnUntilTheLastRoundHasSparkedOnTheThing()
    {
        foreach (var by in new[] { Covered.Thin, Covered.Solid, Covered.Hidden })
        {
            Assert.Equal(ShotsShown.LandsMs + ShotsShown.StruckMs, ShotsShown.Lasts(new(Him, 3, 0, true, null, 1, By: by), _ => false));
            Assert.Equal(640 + ShotsShown.StruckMs, ShotsShown.Lasts(new(Him, 3, 0, true, null, 1, Long, by), _ => false));
        }

        Assert.Equal(ShotsShown.LandsMs, ShotsShown.Lasts(new(Him, 3, 0, true, null, 1, By: Covered.Open), _ => false));

        // An own one that is only pressed may be taken by the window's own rule, and is still drawn then.
        ShotSeenNow own = new(Me, 3, 0, true, null, 1);
        const int still = ShotsShown.LandsMs + ShotsShown.StruckMs - 1;
        Assert.Single(ShotsShown.Drawn([own], still, Me, _ => 5, _ => 5, _ => false));
        Assert.Empty(ShotsShown.Drawn([own], still + 1, Me, _ => 5, _ => 5, _ => false));
        Assert.Empty(ShotsShown.Drawn([own], still, Him, _ => 5, _ => 5, _ => false));
    }

    // The server can answer before the own three rounds have got there.
    [Fact]
    public void TheOwnHeftWaitsForTheLastRound()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 1_000);
        shots.Take(Told(5, Shot(Me, Him, FightHeft.Graze)), Me, 1_050);
        Assert.Equal([(Me, Him, 1_000, true, null)], Seen(shots, 1_000 + ShotsShown.LandsMs - 1));
        Assert.Contains((Me, Him, 1_000 + ShotsShown.LandsMs, false, FightHeft.Graze), Seen(shots, 1_000 + ShotsShown.LandsMs));

        // Not for one at somebody else.
        shots.Take(Told(6, Shot(Me, 3, FightHeft.Graze)), Me, 1_060);
        Assert.Contains((Me, 3, 1_060, false, FightHeft.Graze), Seen(shots, 1_060));
    }

    [Fact]
    public void AShotToldByTwoServersIsShownOnce()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 3)), Me, 0);
        shots.Take(Told(102, Shot(Him, 3, ago: 2)), Me, 210);
        Assert.Single(shots.Now(210));

        // The same turn told twice in one message, and a turn that comes twice.
        shots.Take(Told(102, Shot(Him, 3, ago: 2), Shot(Him, 3, ago: 2)), Me, 220);
        Assert.Single(shots.Now(220));

        // Another turn and another shooter are other shots. Nobody fires twice in a turn, so another target is none.
        shots.Take(Told(102, Shot(Him, 3, ago: 1), Shot(Him, 4, ago: 2), Shot(5, 3, ago: 2)), Me, 230);
        Assert.Equal([(Him, 3), (Him, 3), (5, 3)], shots.Now(230).Select(s => (s.Shooter, s.Target)));

        // The own is told twice as well, and its heft is shown once.
        shots.Take(Told(110, Shot(Me, Him)), Me, 1_500);
        shots.Take(Told(111, Shot(Me, Him, ago: 1)), Me, 1_600);
        Assert.Single(shots.Now(1_600));
    }

    // Told by one who names the target and by one who does not. What the first has begun goes on, and what it lacked it gets.
    [Fact]
    public void TheSameShotFromTwoServersIsShownOnce()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 3)), Me, 1_000);
        shots.Take(Told(101, Shot(Him, 0, FightHeft.None, ago: 1)), Me, 1_100);
        Assert.Equal([(Him, 3, 1_000, true, FightHeft.Hit)], Seen(shots, 1_100));

        // The poorer first: the rounds that are left have somebody to go to, and what it did is seen as the third lands.
        shots.Take(Told(120, Shot(Him, 0, FightHeft.None)), Me, 3_000);
        var number = Assert.Single(shots.Now(3_000)).Number;
        shots.Take(Told(121, Shot(Him, 3, FightHeft.Graze, ago: 1)), Me, 3_100);
        Assert.Equal([(Him, 3, 3_000, true, null)], Seen(shots, 3_000 + ShotsShown.LandsMs - 1));
        Assert.Equal(number, shots.Now(3_100)[0].Number);
        Assert.Equal([(Him, 3, 3_000, true, null), (Him, 3, 3_000 + ShotsShown.LandsMs, false, FightHeft.Graze)], Seen(shots, 3_000 + ShotsShown.LandsMs));

        // And no more of it, however often it is told again.
        shots.Take(Told(122, Shot(Him, 3, FightHeft.Graze, ago: 2), Shot(Him, 0, FightHeft.None, ago: 2)), Me, 3_230);
        Assert.Equal(2, shots.Now(3_230).Count);

        // When the third has landed already, it is seen at once.
        shots.Take(Told(140, Shot(Him, 0, FightHeft.None, ability: Long)), Me, 5_000);
        shots.Take(Told(143, Shot(Him, Me, FightHeft.Bite, ago: 3, ability: Long)), Me, 5_300);
        Assert.Equal([(Him, Me, 5_000, true, null), (Him, Me, 5_300, false, FightHeft.Bite)], Seen(shots, 5_300));
        Assert.Equal(Me, shots.FiresLongAt(Him, 5_300));

        // One that did nothing gets its target and no more.
        shots.Take(Told(160, Shot(Him, 0, FightHeft.None)), Me, 7_000);
        shots.Take(Told(161, Shot(Him, 3, FightHeft.None, ago: 1)), Me, 7_050);
        Assert.Equal([(Him, 3, 7_000, true, null)], Seen(shots, 7_500));
    }

    // Whom it was fired at this client does not see: no line, and nothing of what it did, whatever is said.
    [Fact]
    public void AShotWithNoTargetIsAFlashAndNoLine()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 0, FightHeft.None), Shot(4, 0), Shot(5, 0, FightHeft.None, ability: Long)), Me, 500);
        Assert.Equal([(Him, 0, 500, true, null), (4, 0, 500, true, null), (5, 0, 500, true, null)], Seen(shots, 500));

        // It is drawn as near as the one who fires is, and he who fires a long one stands as he aimed, at nobody that is known.
        var drawn = ShotsShown.Drawn(shots.Now(500), 500, Me, id => 10 - id, id => id == 0 ? null : 1, _ => false);
        Assert.Equal([5, 4, Him], drawn.Select(s => s.Shooter));
        Assert.Equal((true, false), ShotWay.Round(20, hasMuzzle: true, hasTarget: false));
        Assert.Equal(0, shots.FiresLongAt(5, 500));

        // Neither of the two is nothing at all.
        shots.Take(Told(101, Shot(0, 0)), Me, 600);
        Assert.Equal(3, shots.Now(600).Count);

        // The picture asks each round anew whom it goes to, and draws no line to nobody.
        var view = ClientProject.RepoFile("client", "ShotView.cs");
        Assert.Contains("if (stage.Chest(shot.Target) is not { } chest)\n        {\n            return new(from, null, null);", view, StringComparison.Ordinal);
        Assert.Contains("ShotWay.Round(since, hasMuzzle: true, way.To is not null)", view, StringComparison.Ordinal);
    }

    // Told so late that nothing of it would be seen any more, had it been told in time.
    [Theory]
    [InlineData(10, 1)]
    [InlineData(11, 0)]
    [InlineData(255, 0)]
    public void AShotOlderThanItsPictureIsNotShown(byte ago, int shown)
    {
        Assert.Equal(10 * TurnClock.TurnMilliseconds, ShotsShown.ShownMs);
        var shots = new ShotsShown();
        shots.Take(Told(300, Shot(Him, 3, FightHeft.Bite, ago), Shot(4, 3, FightHeft.None, ago, Long), Shot(5, 0, FightHeft.None, ago)), Me, 1_000);
        Assert.Equal(3 * shown, shots.Now(1_000).Count);

        // Nor what it did, to one who does not see who fired it, or who fired it himself.
        shots.Take(Told(300, Shot(0, Me, FightHeft.Bite, ago)), Me, 3_000);
        Assert.Equal(shown, shots.Now(3_000).Count);
        shots.Take(Told(300, Shot(Me, Him, FightHeft.Bite, ago)), Me, 5_000);
        Assert.Equal(shown, shots.Now(5_000 + ShotsShown.WaitMs).Count);

        // It is not taken for what came of the next.
        shots.Own(Went(1), Me, Him, 7_000);
        shots.Take(Told(299, Shot(Me, Him, FightHeft.Bite, ago)), Me, 7_100);
        Assert.Equal(1 + shown, shots.Now(7_000 + ShotsShown.LandsMs).Count);

        // Nor does the other server's word make it new.
        shots.Take(Told(400, Shot(Him, 0, FightHeft.None, 9)), Me, 9_000);
        shots.Take(Told(391 + (uint)ago, Shot(Him, 3, FightHeft.Hit, ago)), Me, 9_300);
        Assert.Equal(1 + shown, shots.Now(9_300).Count);
    }

    // They cannot be told apart, so each is one of its own.
    [Fact]
    public void TwoUnseenAtTheSameTargetAreTwo()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(0, 3), Shot(0, 3)), Me, 0);
        shots.Take(Told(101, Shot(0, 3, ago: 1)), Me, 100);
        var seen = shots.Now(100);
        Assert.Equal(3, seen.Count);
        Assert.Equal(3, seen.Select(s => s.Number).Distinct().Count());
    }

    [Fact]
    public void ATakenBackShotIsNotFired()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 0);
        shots.Own(No(1), Me, Him, 0);
        shots.Own(No(0, FightRefusal.NobodyMarked), Me, 0, 0);
        Assert.Empty(shots.Now(0));

        // One that has been seen is not unseen by it, and another's number takes nothing.
        shots.Own(Went(2), Me, Him, 2_000);
        shots.Own(No(1), Me, Him, 2_000);
        Assert.Single(shots.Now(2_000));
        shots.Own(No(2), Me, Him, 2_050);
        Assert.Single(shots.Now(2_050));

        // A press that was never sent has the number 0, and takes nothing that is told of with it.
        shots.Take(Told(9, Shot(Him, Me)), Me, 2_060);
        shots.Own(No(0, FightRefusal.NobodyMarked), Me, 0, 2_060);
        Assert.Contains((Him, Me, 2_060, true, FightHeft.Hit), Seen(shots, 2_060));

        // The numbers go round: an old one with the same number is another.
        shots.Own(Went(2), Me, Him, 2_100);
        shots.Own(No(2), Me, Him, 2_100);
        Assert.Single(Seen(shots, 2_100), s => s.Shooter == Me);
    }

    [Fact]
    public void AnUnseenShooterGivesASparkAndNoFlash()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(0, 3, FightHeft.Graze), Shot(0, Me, FightHeft.Bite)), Me, 500);
        Assert.Equal([(0, 3, 500, false, FightHeft.Graze), (0, Me, 500, false, FightHeft.Bite)], Seen(shots, 500));

        // And without a heft there is nothing of it to be seen.
        shots.Take(Told(101, Shot(0, 3, FightHeft.None), Shot(0, 3, (FightHeft)9)), Me, 600);
        Assert.Equal(2, shots.Now(600).Count);
    }

    [Fact]
    public void AShotIsReadByAllWhoAskAndIsGoneAfterASecond()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, Shot(Him, 3)), Me, 500);
        Assert.Equal(shots.Now(516), shots.Now(516));
        Assert.Single(shots.Now(500 + ShotsShown.ShownMs - 1));
        Assert.Empty(shots.Now(500 + ShotsShown.ShownMs));

        // It is known all the same, when the other server tells of it late.
        shots.Take(Told(115, Shot(Him, 3, ago: 15)), Me, 2_000);
        Assert.Empty(shots.Now(2_000));
        Assert.Throws<ArgumentNullException>(() => shots.Take(null!, Me, 0));
    }

    [Fact]
    public void ManyShotsAreHeldToTheNearest24()
    {
        var shots = new ShotsShown();
        shots.Take(Told(100, [.. Enumerable.Range(10, 40).Select(i => Shot(i, 3))]), Me, 0);
        Assert.Equal(40, shots.Now(0).Count);

        // The farther ones are told first.
        var nearest = ShotsShown.Nearest(shots.Now(0), s => 100 - s.Shooter);
        Assert.Equal(24, ShotsShown.MostAtATime);
        Assert.Equal(Enumerable.Range(26, 24).Reverse(), nearest.Select(s => s.Shooter));

        // Few are all of them, the nearest first.
        Assert.Equal([3, 2, 1], ShotsShown.Nearest([new(1, 9, 0, true, null, 1), new(2, 9, 0, true, null, 2), new(3, 9, 0, true, null, 3)], s => 10 - s.Shooter).Select(s => s.Shooter));
    }

    // A press that came a little early is answered in the turn that the shot is told in: then what came of it is heard of before it has been shown to go.
    [Fact]
    public void AHeftToldBeforeTheShotWaitsForIt()
    {
        var shots = new ShotsShown();
        shots.Take(Told(5, Shot(Me, Him, FightHeft.Bite)), Me, 1_000);
        Assert.Empty(shots.Now(1_000));
        shots.Own(Went(1), Me, Him, 1_016);
        Assert.Equal([(Me, Him, 1_016, true, null)], Seen(shots, 1_016 + ShotsShown.LandsMs - 1));
        Assert.Equal([(Me, Him, 1_016, true, null), (Me, Him, 1_016 + ShotsShown.LandsMs, false, FightHeft.Bite)], Seen(shots, 1_016 + ShotsShown.LandsMs));

        // The next one has a heft of its own to wait for.
        shots.Own(Went(2), Me, Him, 2_300);
        Assert.Equal([(Me, Him, 2_300, true, null)], Seen(shots, 2_900));

        // If it is never shown to go, the heft is shown all the same, once.
        shots.Take(Told(40, Shot(Me, Him, FightHeft.Hit)), Me, 2_900);
        shots.Take(Told(60, Shot(Me, Him, FightHeft.Graze)), Me, 5_000);
        Assert.Empty(shots.Now(5_000 + ShotsShown.WaitMs - 1));
        Assert.Equal([(Me, Him, 5_000 + ShotsShown.WaitMs, false, FightHeft.Graze)], Seen(shots, 5_000 + ShotsShown.WaitMs));
        shots.Own(Went(3), Me, Him, 5_200);
        Assert.Single(shots.Now(5_900), s => s.Heft is not null);

        // And one that did nothing is not waited for, and leaves nothing behind.
        shots.Take(Told(90, Shot(Me, Him, FightHeft.None)), Me, 8_000);
        Assert.Empty(shots.Now(8_500));

        // One whose heft was told before it is not waiting for another: the next is of the next.
        shots.Take(Told(100, Shot(Me, Him, FightHeft.None)), Me, 9_000);
        shots.Own(Went(4), Me, Him, 9_000);
        shots.Take(Told(109, Shot(Me, Him)), Me, 9_900);
        shots.Own(Went(5), Me, Him, 9_916);
        Assert.DoesNotContain(shots.Now(9_916 + ShotsShown.LandsMs - 1), s => s.Heft is not null);
        Assert.Contains((Me, Him, 9_916 + ShotsShown.LandsMs, false, FightHeft.Hit), Seen(shots, 9_916 + ShotsShown.LandsMs));
    }

    // One that was refused when it had been seen is not the one that is told of next.
    [Fact]
    public void AHeftIsNotOfAShotThatWasRefused()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 1_000);
        Assert.Single(shots.Now(1_000));
        shots.Own(No(1), Me, Him, 1_100);
        shots.Take(Told(9, Shot(Me, Him)), Me, 1_500);
        shots.Own(Went(2), Me, Him, 1_510);
        Assert.Contains((Me, Him, 1_510 + ShotsShown.LandsMs, false, FightHeft.Hit), Seen(shots, 1_510 + ShotsShown.LandsMs));
        Assert.DoesNotContain(Seen(shots, 1_510 + ShotsShown.LandsMs - 1), s => s.Heft is not null);
    }

    // Whoever marks somebody and fires at once does not know whom before the server has said it.
    [Fact]
    public void AnOwnShotGetsItsTargetFromWhatIsTold()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, 0, 1_000);
        Assert.Equal([(Me, 0, 1_000, true, null)], Seen(shots, 1_000));
        var number = shots.Now(1_000)[0].Number;
        shots.Take(Told(9, Shot(Me, Him, FightHeft.None)), Me, 1_050);
        Assert.Equal([(Me, Him, 1_000, true, null)], Seen(shots, 1_050));
        Assert.Equal(number, shots.Now(1_050)[0].Number);

        // The mark can be gone when the one that felled him is shown.
        shots.Take(Told(30, Shot(Me, Him)), Me, 3_000);
        shots.Own(Went(2), Me, 0, 3_000);
        Assert.Equal([(Me, Him, 3_000, true, null)], Seen(shots, 3_000));
    }

    // The flash is where the muzzle is, whomever it is fired at; only the line needs somewhere to go.
    [Theory]
    [InlineData(0, true, true, true, false)]
    [InlineData(20, true, true, true, true)]
    [InlineData(20, true, false, true, false)]
    [InlineData(50, true, true, false, true)]
    [InlineData(80, true, true, false, false)]
    [InlineData(20, false, true, false, false)]
    [InlineData(-1, true, true, false, false)]
    public void AFlashNeedsNoTarget(long sinceMs, bool muzzle, bool target, bool flash, bool tracer) =>
        Assert.Equal((flash, tracer), ShotWay.Round(sinceMs, muzzle, target));

    [Fact]
    public void TheOwnShotIsDrawnAndTheNearestToEitherEnd()
    {
        // Mine at one far off, 30 shots at people some way off, and one fired beside me at one who is far off.
        ShotSeenNow[] all = [.. Enumerable.Range(10, 30).Select(i => Fired(i, 100 + i)), Fired(5, 200), Fired(Me, 201)];
        double Metres(int id) => id switch { Me => 80, 5 => 2, >= 200 => 90, >= 100 => id - 90, _ => 95 };
        var drawn = Drawn(all, 100, Metres);
        Assert.Equal(ShotsShown.MostAtATime, drawn.Count);
        Assert.Equal([Me, 5, 10, 11], drawn.Take(4).Select(s => s.Shooter));

        // What is not there is no nearer for it.
        Assert.Equal([11, 10], ShotsShown.Drawn([Fired(10, 0), Fired(11, 12)], 0, Me, _ => null, id => id == 0 ? null : 50, _ => false).Select(s => s.Shooter));
    }

    [Fact]
    public void WhatIsOverTakesNoPlace()
    {
        // Thirty near that did nothing, and one farther off that has just begun.
        ShotSeenNow[] all = [.. Enumerable.Range(10, 30).Select(i => Fired(i, 100)), new(50, 51, 300, true, null, 99)];
        Assert.DoesNotContain(Drawn(all, ShotsShown.LandsMs - 1, id => id), s => s.Shooter == 50);
        Assert.Equal([50], Drawn(all, 300, id => id).Select(s => s.Shooter));

        // What came of it is seen for so long after it has landed, or from the start of one that is not seen fired.
        foreach (var (heft, spent, lasts) in new[]
                 {
                     (FightHeft.Graze, false, ShotsShown.GrazeMs), (FightHeft.Hit, false, ShotsShown.HitMs), (FightHeft.Bite, false, ShotsShown.BiteMs),
                     (FightHeft.Graze, true, ShotsShown.PuffMs), (FightHeft.Bite, true, ShotsShown.PuffMs),
                 })
        {
            foreach (var fires in new[] { true, false })
            {
                var ends = lasts + (fires ? ShotsShown.LandsMs : 0);
                Assert.True(ends < ShotsShown.ShownMs);
                Assert.Single(ShotsShown.Drawn([new(Him, 3, 0, fires, heft, 1)], ends - 1, Me, _ => 1, _ => 1, _ => spent));
                Assert.Empty(ShotsShown.Drawn([new(Him, 3, 0, fires, heft, 1)], ends, Me, _ => 1, _ => 1, _ => spent));
            }
        }
    }

    private static ShotSeenNow Fired(int shooter, int target) => new(shooter, target, 0, true, null, shooter);

    private static IReadOnlyList<ShotSeenNow> Drawn(ShotSeenNow[] all, long nowMs, Func<int, double> metres) =>
        ShotsShown.Drawn(all, nowMs, Me, id => metres(id), id => metres(id), _ => false);

    [Fact]
    public void ABurstIsThreeRounds()
    {
        Assert.Equal((3, 70, 80, 50), (ShotsShown.Rounds, ShotsShown.RoundMs, ShotsShown.FlightMs, ShotsShown.FlashMs));
        Assert.Equal(220, ShotsShown.LandsMs);
        Assert.Equal((3, 220), (ShotsShown.RoundsOf(Burst), ShotsShown.FiresMs(Burst)));
    }

    [Fact]
    public void ALongBurstIsNineRounds()
    {
        Assert.Equal((9, 9), (ShotsShown.RoundsOf(Long), ShotsShown.MostRounds));
        Assert.All(Enum.GetValues<FightAbility>(), a => Assert.InRange(ShotsShown.RoundsOf(a), 1, ShotsShown.MostRounds));
        Assert.Equal(640, ShotsShown.FiresMs(Long));
        Assert.Equal((false, true), ShotWay.Round(ShotsShown.FiresMs(Long) - 1 - (8 * ShotsShown.RoundMs), hasMuzzle: true, hasTarget: true));
        Assert.Equal((false, false), ShotWay.Round(ShotsShown.FiresMs(Long) - (8 * ShotsShown.RoundMs), hasMuzzle: true, hasTarget: true));

        Assert.Equal(640, Lasts(null));
        Assert.Equal(820, Lasts(FightHeft.Bite));

        // The rounds go on when the short sparks are out.
        Assert.Equal(640, Lasts(FightHeft.Hit));
        Assert.True(Lasts(FightHeft.Bite) < ShotsShown.ShownMs);
        Assert.Equal([Him], ShotsShown.Drawn([Of(Long, null)], 639, Me, _ => 1, _ => 1, _ => false).Select(s => s.Shooter));

        static int Lasts(FightHeft? heft) => ShotsShown.Lasts(Of(Long, heft), _ => false);
        static ShotSeenNow Of(FightAbility ability, FightHeft? heft) => new(Him, 3, 0, true, heft, 1, ability);
    }

    [Fact]
    public void WhatItDidIsSeenAsTheThirdRoundLands()
    {
        Assert.Equal(ShotsShown.LandsMs, (2 * ShotsShown.RoundMs) + ShotsShown.FlightMs);
        Assert.Equal(ShotsShown.LandsMs + ShotsShown.BiteMs, ShotsShown.Lasts(new(Him, 3, 0, true, FightHeft.Bite, 1), _ => false));
        Assert.Equal(ShotsShown.LandsMs + ShotsShown.BiteMs, ShotsShown.Lasts(new(Him, 3, 0, true, FightHeft.Bite, 1, Long), _ => false));

        // The picture asks for that, and not for the last round.
        var view = ClientProject.RepoFile("client", "ShotView.cs");
        Assert.Contains("round < ShotsShown.RoundsOf(shot.Ability)", view, StringComparison.Ordinal);
        Assert.Contains("var landed = ageMs - (shot.Fires ? ShotsShown.LandsMs : 0);", view, StringComparison.Ordinal);
        Assert.Contains("place.Ways[ShotsShown.Rounds - 1].From", view, StringComparison.Ordinal);
        Assert.Contains("new Way[ShotsShown.MostRounds]", view, StringComparison.Ordinal);
    }

    // None is seen that never went: nothing is shown of it at the press.
    [Fact]
    public void TheOwnLongBurstIsShownWhenItIsTold()
    {
        var shots = new ShotsShown();
        shots.Own(Went(1), Me, Him, 1_000);
        shots.Take(Told(50, Shot(Me, Him, FightHeft.Hit, ability: Long)), Me, 1_050);
        var now = Assert.Single(shots.Now(1_050), s => s.Ability == Long);
        Assert.Equal((Me, Him, 1_050, true, FightHeft.Hit), (now.Shooter, now.Target, now.AtMs, now.Fires, now.Heft));

        // The light one before it waits for its own.
        shots.Take(Told(51, Shot(Me, Him, FightHeft.Graze)), Me, 1_060);
        Assert.Contains((Me, Him, 1_000 + ShotsShown.LandsMs, false, FightHeft.Graze), Seen(shots, 1_000 + ShotsShown.LandsMs));

        // And once, whoever tells of it again.
        shots.Take(Told(52, Shot(Me, Him, FightHeft.Hit, ago: 2, ability: Long)), Me, 1_250);
        Assert.Equal(3, shots.Now(1_250).Count);

        // Another's is as long; one that did nothing is seen all the same.
        shots.Take(Told(90, Shot(Him, Me, FightHeft.None, ability: Long), Shot(Me, Him, FightHeft.None, ability: Long)), Me, 5_000);
        Assert.Equal([(Him, true, null, Long), (Me, true, null, Long)], shots.Now(5_000).Select(s => (s.Shooter, s.Fires, s.Heft, s.Ability)));
    }

    // Whoever fires it stands as he aimed until the last round is out: the aim itself is over when it goes.
    [Fact]
    public void WhoFiresALongBurstFiresUntilTheLastRound()
    {
        var shots = new ShotsShown();
        shots.Take(Told(50, Shot(Him, 3, FightHeft.None, ability: Long), Shot(4, 3)), Me, 1_000);
        Assert.Equal([3, 3, null], new long[] { 1_000, 1_000 + (8 * ShotsShown.RoundMs), 1_000 + (8 * ShotsShown.RoundMs) + ShotsShown.FlashMs }.Select(ms => shots.FiresLongAt(Him, ms)));
        Assert.Null(shots.FiresLongAt(4, 1_000));
        Assert.Null(shots.FiresLongAt(3, 1_000));
    }

    // Whoever fires, a short burst too and at whomever, is seen to until the last round is there.
    [Fact]
    public void WhoFiresIsFiringUntilTheLastRoundIsThere()
    {
        var shots = new ShotsShown();
        shots.Take(Told(50, Shot(Him, 3, FightHeft.None, ability: Long), Shot(4, 3), Shot(5, 0), Shot(0, 6)), Me, 1_000);

        Assert.All(new[] { Him, 4, 5 }, id => Assert.True(shots.IsFiring(id, 1_000)));
        Assert.All(new[] { 0, 3, 6, Me }, id => Assert.False(shots.IsFiring(id, 1_000)));
        Assert.False(shots.IsFiring(4, 999));
        Assert.True(shots.IsFiring(4, 1_000 + ShotsShown.LandsMs - 1));
        Assert.False(shots.IsFiring(4, 1_000 + ShotsShown.LandsMs));
        Assert.True(shots.IsFiring(Him, 1_000 + ShotsShown.FiresMs(Long) - 1));
        Assert.False(shots.IsFiring(Him, 1_000 + ShotsShown.FiresMs(Long)));

        // By then all of him has come to where he faces.
        Assert.True(ShotsShown.LandsMs >= 1_000 * HeadLeads.LetsGoSeconds);
    }

    // Wiring: the match says so of each of the others in every picture, and the figure lets the body go for it as for a raised weapon.
    [Fact]
    public void WhoFiresIsDrawnWhereHeFaces()
    {
        Assert.Contains("(person.LeadsWithHead, person.Fires) = (true, shots.IsFiring(id, (long)now));", ClientProject.RepoFile("client", "Match.cs"), StringComparison.Ordinal);
        Assert.Contains("now.Ready || now.Aims || now.TakesAim || Fires, step)", ClientProject.RepoFile("client", "PersonFigure.cs"), StringComparison.Ordinal);
    }

    // The first of what stands between is where it ends, as a share of the straight line.
    [Fact]
    public void ALineEndsWhereTheFirstSolidBegins()
    {
        var world = SolidWorld.Of(false, false, true);
        var half = TheCar.Place.Things.Single(t => t.Name == "K1").Solid.On;
        var (z, west, east) = ((half.MinZCm + half.MaxZCm) / 2, half.MinXCm - 1_000, half.MaxXCm + 1_000);
        double length = east - west;
        Assert.Equal(1_000 / length, world.StopsAt(null, west, z, east, z)!.Value, 6);
        Assert.Equal(1_000 / length, world.StopsAt(null, east, z, west, z)!.Value, 6);

        // Over the brake shoe one shoots, and beside all of it.
        var shoe = TheCar.Place.Things.Single(t => t.Name == "M").Solid.On;
        var middle = (shoe.MinZCm + shoe.MaxZCm) / 2;
        Assert.Null(world.StopsAt(null, shoe.MinXCm - 300, middle, shoe.MaxXCm + 300, middle));
        Assert.Null(world.StopsAt(null, west, z, half.MinXCm - 10, z));
        Assert.Null(SolidWorld.Of(false, false).StopsAt(null, west, z, east, z));

        // Through both halves: the nearer one.
        var other = TheCar.Place.Things.Single(t => t.Name == "K2").Solid.On;
        var (from, to) = (Middle(half), Middle(other));
        var (dx, dz) = (to.X - from.X, to.Z - from.Z);
        var (a, b) = ((from.X - dx, from.Z - dz), (to.X + dx, to.Z + dz));
        Assert.Equal(half.Crossed(a.Item1, a.Item2, b.Item1, b.Item2)!.Value.Enter, world.StopsAt(null, a.Item1, a.Item2, b.Item1, b.Item2)!.Value, 6);
        Assert.Equal(other.Crossed(b.Item1, b.Item2, a.Item1, a.Item2)!.Value.Enter, world.StopsAt(null, b.Item1, b.Item2, a.Item1, a.Item2)!.Value, 6);

        // Over the brake shoe and into a half: the shoe is nearer and lets it by, so the half is where it ends.
        var low = Middle(shoe);
        var (sx, sz) = (from.X - low.X, from.Z - low.Z);
        var (start, end) = ((X: low.X - (sx / 2), Z: low.Z - (sz / 2)), (X: from.X + sx, Z: from.Z + sz));
        var enters = half.Crossed(start.X, start.Z, end.X, end.Z)!.Value.Enter;
        Assert.True(shoe.Crossed(start.X, start.Z, end.X, end.Z)!.Value.Enter < enters);
        Assert.Equal(enters, world.StopsAt(null, start.X, start.Z, end.X, end.Z)!.Value, 6);

        static (int X, int Z) Middle(Obstacle on) => ((on.MinXCm + on.MaxXCm) / 2, (on.MinZCm + on.MaxZCm) / 2);
    }

    // The tracer goes from the muzzle, which is before the shooter: a solid ten metres from him of twenty is nine from it of nineteen.
    [Theory]
    [InlineData(null, 0, 100, 1)]
    [InlineData(0.5, 0, 0, 0.5)]
    [InlineData(0.5, 0, 100, 900.0 / 1_900)]
    [InlineData(0.5, 40, 100, 900.0 / 1_900)]
    [InlineData(0.04, 0, 100, 0)]
    public void ATracerEndsAtTheSolid(double? stopsAt, int aside, int ahead, double share) =>
        Assert.Equal(share, ShotWay.Share(stopsAt, (0, 0), (2_000, 0), (ahead, aside), (2_000, 0)), 6);

    [Fact]
    public void AShotAtOneWhoStandsInTheShooterHasNoWay() =>
        Assert.Equal(1, ShotWay.Share(0.5, (10, 10), (10, 10), (10, 10), (10, 10)));

    // Found on 29 December 2026: the number that decided the side was the same for every shot, so all came out on one side.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void FromShotToShotTheyComeOutOnEitherSideAboutAsOften(int apart)
    {
        var sides = Enumerable.Range(0, 100).Select(i => ShotsShown.SideOf(1 + ((long)i * apart))).ToArray();
        Assert.All(sides, side => Assert.Equal(1, Math.Abs(side)));
        Assert.InRange(sides.Count(side => side == 1), 40, 60);
    }

    // Wiring: a graze's sparks and a spent suit's smoke, on whomever it is.
    [Fact]
    public void AGrazeAndASpentSuitsSmokeTakeThatSide()
    {
        var view = ClientProject.RepoFile("client", "ShotView.cs");
        Assert.Contains("var side = Side(past) * ShotsShown.SideOf(number);", view, StringComparison.Ordinal);
        Assert.Contains("var side = Side(ahead) * ShotsShown.SideOf(number);", view, StringComparison.Ordinal);
        Assert.DoesNotContain("Chance(number, 1)", view, StringComparison.Ordinal);
    }
}

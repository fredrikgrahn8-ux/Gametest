using System.Collections;
using System.Reflection;
using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Fights.Opponent;
using Gametest.Logic.Things;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Fights;

// What the one who keeps watch makes of the messages that a cell makes for his number. They are made by hand here, one a turn. Another's
// client sends fifteen states a second, and a message has the newest that has come: one or two more than the last.
public class WatchEyesTests
{
    private const uint Start = 1_000;
    private const int Late = 12;

    [Fact]
    public void HeSeesWhatWasTrueAWhileAgo()
    {
        var eyes = new WatchEyes(Late);
        for (var turn = Start; turn < Start + 100; turn++)
        {
            eyes.Take(turn < Start + 20 ? Told(turn) : Told(turn, At(turn)));
            var others = eyes.Now(turn, Him()).Others;
            if (turn < Start + 20 + Late)
            {
                Assert.Empty(others);
                continue;
            }

            var other = Assert.Single(others);
            var was = At(turn - Late).State;
            Assert.Equal((1, true, was.XCm, was.ZCm), (other.Id, other.IsSeen, other.XCm, other.ZCm));
        }

        // He is told of nobody any more, and sees it as late.
        for (var turn = Start + 100; turn < Start + 100 + Late; turn++)
        {
            eyes.Take(Told(turn));
            Assert.Single(eyes.Now(turn, Him()).Others);
        }

        Assert.Empty(eyes.Now(Start + 100 + Late, Him()).Others);

        static Other At(uint turn) => Seen(1, 2_000, (int)(turn - Start) * 50);
    }

    [Fact]
    public void AtFirstHeSeesNothing()
    {
        var eyes = new WatchEyes(Late);
        Assert.Empty(eyes.Now(Start, Him()).Others);
        eyes.Take(Told(Start, Seen(1, 500, 0)));
        for (var turn = Start; turn < Start + Late; turn++)
        {
            var sees = eyes.Now(turn, Him());
            Assert.Equal((turn, Him(), false), (sees.Turn, sees.Self, sees.IsHit));
            Assert.Empty(sees.Others);
        }

        Assert.Single(eyes.Now(Start + Late, Him()).Others);
    }

    // One who only is heard is the same to him at 40 m and at 20 m, the same way from him.
    [Fact]
    public void OfOneHeHearsHeHasTheDirectionAlone()
    {
        var self = Him(700, -300);
        foreach (var (x, z) in new[] { (3, 4), (-4, 3), (0, -5), (5, 0) })
        {
            Assert.Equal(Heard(x * 800, z * 800, 1), Heard(x * 400, z * 400, 2) with { Id = 1 });
            Assert.Equal(new(1, IsSeen: false, 700 + (x * 200), -300 + (z * 200), Pace.Still, GoesFromHim: false, IsDown: false, LocksHim: false, TakesAimAtHim: false), Heard(x * 800, z * 800, 1));
        }

        // Also when that one is nearer than the ten metres of the point, or where he is himself.
        Assert.Equal((1_700, -300), (Heard(200, 0, 1).XCm, Heard(200, 0, 1).ZCm));
        Assert.Equal((700, -300), (Heard(0, 0, 1).XCm, Heard(0, 0, 1).ZCm));

        // And how that one goes, but not whether it goes from him: that is a distance.
        var (far, near) = (Jogs(8), Jogs(4));
        Assert.Equal(far, near);
        Assert.Equal((Pace.Walk, false), (far.Pace, far.GoesFromHim));

        OpponentOther Heard(int xCm, int zCm, int id)
        {
            var eyes = new WatchEyes(0);
            eyes.Take(Told(Start, Seen(id, self.XCm + xCm, self.ZCm + zCm) with { Hands = (byte)HandsHold.NotTold, Body = (byte)BodyState.Downed }));
            return Assert.Single(eyes.Now(Start, self).Others);
        }

        // Straight away from him, from so many times five metres.
        OpponentOther Jogs(int times)
        {
            var eyes = new WatchEyes(0);
            for (var i = 0; i <= 10; i++)
            {
                eyes.Take(Told(Start + (uint)i, Seen(1, self.XCm + (times * 300) + (i * 30), self.ZCm + (times * 400) + (i * 40)) with { Hands = (byte)HandsHold.NotTold }));
            }

            return Assert.Single(eyes.Now(Start + 10, self).Others);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACreepIsAlwaysACreep(bool isUneven)
    {
        var paces = PacesOf(new Client(FootSpeeds.CreepCmPerSecond, isUneven), 300);
        Assert.All(paces, p => Assert.True(p is Pace.Creep or Pace.Still));
        Assert.All(paces[10..], p => Assert.Equal(Pace.Creep, p));
        Assert.All(paces[..10], p => Assert.Equal(Pace.Still, p));
    }

    // For two turns now and then nothing comes, and then all at once: over a second that ends there the way is that of more than a second, and
    // faster than anybody creeps.
    [Fact]
    public void ACreepIsACreepWhenItsStatesComeAtOnce()
    {
        var client = new Client(FootSpeeds.CreepCmPerSecond, isUneven: false);
        Assert.True(client.CmAt(34) - client.CmAt(22) > Paces.CreepAtMostCmPerSecond);
        var paces = PacesOf(i => client.CmAt(i % 25 is 23 or 24 ? (i / 25 * 25) + 22 : i), 300);
        Assert.All(paces[10..], p => Assert.Equal(Pace.Creep, p));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCalmWalkIsHeardForWhatItIs(bool isUneven)
    {
        var paces = PacesOf(new Client(FootSpeeds.StrollCmPerSecond, isUneven), 300, strolls: true);
        Assert.All(paces[10..], p => Assert.Equal(Pace.Stroll, p));

        // And the jog and the run, whatever they say of themselves.
        Assert.All(PacesOf(new Client(FootSpeeds.WalkCmPerSecond, isUneven), 300, strolls: true)[10..], p => Assert.Equal(Pace.Walk, p));
        Assert.All(PacesOf(new Client(FootSpeeds.RunCmPerSecond, isUneven), 300)[10..], p => Assert.Equal(Pace.Run, p));
        Assert.All(PacesOf(new Client(0, isUneven), 300, strolls: true), p => Assert.Equal(Pace.Still, p));
    }

    // He is looked at from 5 m behind him, and now and then from the side.
    [Fact]
    public void WhoGoesFromHimGoesAlsoWhenAStateIsLate()
    {
        var eyes = new WatchEyes(Late);
        var goes = new Client(FootSpeeds.WalkCmPerSecond, isUneven: false);
        var comes = new Client(-FootSpeeds.WalkCmPerSecond, isUneven: false);
        for (var i = 0; i < 100; i++)
        {
            var turn = Start + (uint)i;

            // In the 30th turn none of their states has come.
            var at = i == 30 ? i - 1 : i;
            eyes.Take(Told(turn, Seen(1, goes.CmAt(at), 500), Seen(2, 60_000 + comes.CmAt(at), 500), Seen(3, 1_000, 0)));
            var others = eyes.Now(turn, Him()).Others;
            if (i >= 10 + Late)
            {
                Assert.Equal([true, false, false], others.Select(o => o.GoesFromHim));
            }
            else
            {
                Assert.All(others, o => Assert.False(o.GoesFromHim));
            }
        }
    }

    [Fact]
    public void HisOwnStepsDoNotMakeAnybodyGo()
    {
        var eyes = new WatchEyes(0);
        for (var i = 0; i < 60; i++)
        {
            eyes.Take(Told(Start + (uint)i, Seen(1, 0, 0)));
            var other = Assert.Single(eyes.Now(Start + (uint)i, Him(i * 80, 0)).Others);
            Assert.Equal((false, Pace.Still), (other.GoesFromHim, other.Pace));
        }
    }

    // Half a metre in a second is to go; a centimetre less is not.
    [Fact]
    public void WhoGoesGoesHalfAMetreASecond()
    {
        Assert.True(Goes(50));
        Assert.False(Goes(49));

        static bool Goes(int cm)
        {
            var eyes = new WatchEyes(0);
            for (var i = 0; i <= 10; i++)
            {
                eyes.Take(Told(Start + (uint)i, Seen(1, 3_000 + (cm * i / 10), 0)));
            }

            return Assert.Single(eyes.Now(Start + 10, Him()).Others).GoesFromHim;
        }
    }

    // What one did before the last second is no longer in it: who has come towards him and turns, goes from him a second later and no later.
    [Fact]
    public void OnlyTheLastSecondCounts()
    {
        const int Turns = 30;
        var eyes = new WatchEyes(0);
        for (var i = 0; i <= Turns + 10; i++)
        {
            eyes.Take(Told(Start + (uint)i, Seen(1, 3_000 + (i < Turns ? (Turns - i) * 50 : (i - Turns) * 5), 0)));
            Assert.Equal((i, i == Turns + 10), (i, Assert.Single(eyes.Now(Start + (uint)i, Him()).Others).GoesFromHim));
        }
    }

    [Fact]
    public void AHitIsNotLostWhenTurnsAre()
    {
        var eyes = new WatchEyes(Late);
        for (var turn = Start; turn <= Start + 40; turn++)
        {
            eyes.Take(Told(turn) with { You = new(100, 0, turn == Start + 5 ? (byte)3 : (byte)0) });
        }

        Assert.False(eyes.Now(Start + 4 + Late, Him()).IsHit);

        // Ten turns are left out, and that of the hit is among them. It is said once.
        Assert.True(eyes.Now(Start + 14 + Late, Him()).IsHit);
        Assert.False(eyes.Now(Start + 14 + Late, Him()).IsHit);
        Assert.False(eyes.Now(Start + 15 + Late, Him()).IsHit);
    }

    // A second must have been seen of one before it is said how it goes: anew when it was gone for a moment, and when it lay there.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoComesAnewIsStillForASecond(bool isGone)
    {
        var eyes = new WatchEyes(0);
        for (var i = 0; i < 60; i++)
        {
            var other = Seen(1, 1_000 + (i * 50), 0);
            var turn = Start + (uint)i;
            eyes.Take(i is < 20 or > 22 ? Told(turn, other) : isGone ? Told(turn) : Told(turn, other with { Body = (byte)BodyState.Downed }));
            var pace = eyes.Now(turn, Him()).Others.Select(o => o.Pace).DefaultIfEmpty(Pace.Still).Single();
            Assert.Equal(i is >= 10 and < 20 or >= 33 ? Pace.Walk : Pace.Still, pace);
        }
    }

    // When turns are left out, no message has come of them. How one went is read over the longer time.
    [Fact]
    public void SkippedTurnsMakeNobodyRun()
    {
        var eyes = new WatchEyes(0);
        for (var i = 0; i < 120; i = i == 40 ? 80 : i + 1)
        {
            eyes.Take(Told(Start + (uint)i, Seen(1, i * 50, 0)));
            Assert.Equal(i < 10 ? Pace.Still : Pace.Walk, Assert.Single(eyes.Now(Start + (uint)i, Him()).Others).Pace);
        }
    }

    // What the helmet warns him of, and an aim at him, he is told of whether he sees who it is or not.
    [Theory]
    [InlineData(HandsHold.Carbine, true)]
    [InlineData(HandsHold.Nothing, true)]
    [InlineData(HandsHold.NotTold, false)]
    public void WhatHeIsToldOfHimselfHeKnows(HandsHold hands, bool isSeen)
    {
        var eyes = new WatchEyes(0);
        var other = Seen(1, 3_000, 0) with { Hands = (byte)hands };
        eyes.Take(Told(Start, other with { WarnPercent = 50 }, other with { PlayerId = 2, AimsAtYou = true, AimGoesAt = Start + 9 }, other with { PlayerId = 3, AimGoesAt = Start + 9 }));
        var others = eyes.Now(Start, Him()).Others;
        Assert.Equal([(isSeen, true, false), (isSeen, false, true), (isSeen, false, false)], others.Select(o => (o.IsSeen, o.LocksHim, o.TakesAimAtHim)));

        eyes.Take(Told(Start + 1, other with { Body = (byte)BodyState.Downed }));
        Assert.Equal(isSeen, Assert.Single(eyes.Now(Start + 1, Him()).Others).IsDown);
    }

    // Who fired and who hit him he is told with the picture of the same turn, as late as it, and once.
    [Fact]
    public void HeSeesAShotAsLateAsAllElse()
    {
        var eyes = new WatchEyes(Late);
        for (var turn = Start; turn <= Start + 40; turn++)
        {
            ToldShot[] shots = turn == Start + 5 ? [Shot(1, Watch.Id)] : turn == Start + 9 ? [Shot(2, 1)] : [];
            eyes.Take(Told(turn, Seen(1, 3_000, 0), Seen(2, 0, 3_000)), shots.Length == 0 ? null : new(turn, shots));
            var sees = eyes.Now(turn, Him());
            int[] haveFired = turn == Start + 5 + Late ? [1] : turn == Start + 9 + Late ? [2] : [];
            Assert.Equal((turn, turn == Start + 5 + Late ? 1 : 0), (turn, sees.HitBy));
            Assert.Equal(haveFired, sees.Others.Where(o => o.HasFired).Select(o => o.Id));
        }
    }

    [Fact]
    public void AShotIsNotLostWhenTurnsAre()
    {
        var eyes = new WatchEyes(0);
        eyes.Take(Told(Start, Seen(1, 3_000, 0)), new(Start, [Shot(1, Watch.Id)]));
        eyes.Take(Told(Start + 1, Seen(1, 3_000, 0)));
        var sees = eyes.Now(Start + 8, Him());
        Assert.Equal((1, true), (sees.HitBy, Assert.Single(sees.Others).HasFired));
        sees = eyes.Now(Start + 9, Him());
        Assert.Equal((0, false), (sees.HitBy, Assert.Single(sees.Others).HasFired));
    }

    // He is told of one. It is the one he has marked, whoever came first; and of others the last.
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(0, 3)]
    [InlineData(4, 3)]
    public void OfThreeWhoHitHimItIsTheOneHeHasMarked(int marked, int hitBy)
    {
        var eyes = new WatchEyes(0);
        eyes.Take(Told(Start, Seen(1, 3_000, 0), Seen(2, 0, 3_000), Seen(3, 0, 2_000)), new(Start, [Shot(1, Watch.Id), Shot(2, Watch.Id), Shot(3, Watch.Id), Shot(4, 1)]));
        Assert.Equal(hitBy, eyes.Now(Start, Him() with { Marked = marked }).HitBy);
    }

    // One that went past him has hit nobody, one at another has not hit him, and of one whose shooter he is not told he knows no shooter.
    [Fact]
    public void OnlyAHitOfAShooterHeIsToldOfHitsHim()
    {
        var eyes = new WatchEyes(0);
        eyes.Take(Told(Start, Seen(1, 3_000, 0), Seen(2, 0, 3_000)), new(Start, [Shot(1, Watch.Id) with { Heft = 0 }, Shot(2, 1), Shot(0, Watch.Id)]));
        var sees = eyes.Now(Start, Him());
        Assert.Equal(0, sees.HitBy);
        Assert.Equal([true, true], sees.Others.Select(o => o.HasFired));
    }

    // A server stands for weeks, and many come by. Of those he no longer sees nothing is kept, whoever comes after them: a few at a time are in what he
    // is told here, and a thousand have been. He still reads how the ones he sees go.
    [Fact]
    public void OfWhoHasGoneHisEyesKeepNothing()
    {
        const int Turns = 3_000;
        var eyes = new WatchEyes(Late);
        var most = 0;
        for (var i = 0; i < Turns; i++)
        {
            // Each is there for thirty turns, and in every third turn one goes and one comes: a second has been seen of six or seven.
            var there = Enumerable.Range(i / 3, 10).Select(n => Seen(n + 1, 50 * i, 100 * (n % 20)));
            eyes.Take(Told(Start + (uint)i, [.. there]));
            var others = eyes.Now(Start + (uint)i, Him()).Others;
            most = Math.Max(most, Held());
            if (i >= 30 + Late)
            {
                Assert.InRange(others.Count(o => o.Pace != Pace.Still), 6, 7);
            }
        }

        // The ten he sees, and what waits to be seen.
        Assert.InRange(most, 10, 40);

        int Held() => typeof(WatchEyes).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Select(f => f.GetValue(eyes)).OfType<IEnumerable>().Max(held => held.Cast<object>().Count());
    }

    private static ToldShot Shot(int from, int at) => new(from, at, (byte)FightAbility.ControlledBurst, (byte)FightHeft.Hit, 0);

    // The same message again, and one that is older than what he has, change nothing.
    [Fact]
    public void AnOlderMessageIsNotTaken()
    {
        var eyes = new WatchEyes(0);
        eyes.Take(Told(Start + 1, Seen(1, 100, 0)));
        eyes.Take(Told(Start + 1, Seen(1, 200, 0)) with { You = new(90, 0, 10) });
        eyes.Take(Told(Start, Seen(1, 300, 0)));
        var sees = eyes.Now(Start + 5, Him());
        Assert.Equal((100, false), (Assert.Single(sees.Others).XCm, sees.IsHit));
    }

    private static List<Pace> PacesOf(Client client, int turns, bool strolls = false) => PacesOf(client.CmAt, turns, strolls);

    private static List<Pace> PacesOf(Func<int, int> cmAt, int turns, bool strolls = false)
    {
        var eyes = new WatchEyes(0);
        List<Pace> paces = [];
        for (var i = 0; i < turns; i++)
        {
            eyes.Take(Told(Start + (uint)i, Seen(1, cmAt(i), 700) with { Strolls = strolls }));
            paces.Add(Assert.Single(eyes.Now(Start + (uint)i, Him()).Others).Pace);
        }

        return paces;
    }

    private static WorldState Told(uint turn, params Other[] others) => new(turn, others, new You(100, 0, 0));

    private static Other Seen(int id, int xCm, int zCm) => new(id, new(xCm, zCm, 0), Hands: (byte)HandsHold.Carbine);

    private static OpponentSelf Him(int xCm = 0, int zCm = 0) => new(xCm, zCm, 0, IsDown: false, OnlyWalks: false, LockPercent: 0, Marked: 0);

    // One whose client counts fifteen turns a second, and sends each. When they come unevenly every tenth is a server turn late.
    private sealed class Client(int cmPerSecond, bool isUneven)
    {
        // How far it is by the newest state that has come in this server turn.
        public int CmAt(int turn)
        {
            var newest = Enumerable.Range(0, (turn * 3 / 2) + 1).Last(n => ((n + 1) * 2 / 3) + (isUneven && n % 10 == 0 && n > 0 ? 1 : 0) <= turn);
            return (int)Math.Round(newest * cmPerSecond / 15.0);
        }
    }
}

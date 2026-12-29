using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class TurnMeasureTests
{
    // The waist not wrung, the hands on their points and the eye on the sight.
    private static readonly TurnSample Good = new(0, 0, 0, 10, 0, 0, 0, 9, 4, 0.9, 0, new Vector3(0, 200, 90), 150);

    [Fact]
    public void TheWaistIsMeasuredTheShortWay() =>
        Assert.Equal(10, TurnMeasure.Of([Good with { Hips = -175, Chest = 175 }]).Wrung, 1e-9);

    [Fact]
    public void TheSwingIsFromEndToEnd() =>
        Assert.Equal(0.2, TurnMeasure.Of([Good with { Barrel = 0.1 }, Good with { Barrel = -0.1 }, Good with { Barrel = 0.05 }]).BarrelSwing, 1e-9);

    // One who has turned round points at 179 and then at -179.
    [Fact]
    public void TheSwingIsMeasuredTheShortWayToo() =>
        Assert.Equal(2, TurnMeasure.Of([Good with { Barrel = 179 }, Good with { Barrel = -179 }]).BarrelSwing, 1e-9);

    [Fact]
    public void EachIsTheMostOfAllThePictures()
    {
        var most = TurnMeasure.Of([
            Good with { Head = -3, BarrelUp = -0.1, RightPalmMm = 11, EyeMm = 1 },
            Good with { Head = 2, Pitch = 12.5, Chest = -1.5, BarrelUp = 0.2, LeftPalmMm = 4.5, LeftArm = 0.95 },
            Good with { Pitch = 11.5, Roll = -3.5 }]);

        Assert.Equal((3, 2.5, 11, 4.5, 0.95, 1), (most.HeadAside, most.PitchStep, most.RightPalmMm, most.LeftPalmMm, most.LeftArm, most.EyeMm));
        Assert.Equal(0.3, most.BarrelUpSwing, 1e-9);
        Assert.Equal(1.5, most.ChestStep, 1e-9);
        Assert.Equal(3.5, most.RollStep, 1e-9);
    }

    [Fact]
    public void OnlyWhoAimsMustHaveTheEyeOnTheSight()
    {
        var off = TurnMeasure.Of([Good with { EyeMm = 200 }]);

        Assert.True(off.Holds(aims: false));
        Assert.False(off.Holds(aims: true));
    }

    [Fact]
    public void AHandThatSlipsDoesNotHold()
    {
        Assert.True(TurnMeasure.Of([Good]).Holds(aims: false));
        Assert.False(TurnMeasure.Of([Good with { LeftPalmMm = 5.1 }]).Holds(aims: false));
    }

    [Fact]
    public void WithAToolOnlyTheWaistAndTheHeadAreAsked()
    {
        var tool = Good with { Barrel = 30, EyeMm = 200, RightPalmMm = 90, LeftPalmMm = 90 };

        Assert.True(TurnMeasure.Of([tool]).Holds(aims: false, hasTool: true));
        Assert.False(TurnMeasure.Of([tool with { Head = 7 }]).Holds(aims: false, hasTool: true));
    }

    [Fact]
    public void AJerkDoesNotHold() =>
        Assert.False(TurnMeasure.Of([Good, Good with { Pitch = 10 + TurnMeasure.MostPitchStep + 0.1 }]).Holds(aims: false));

    // To the side as forward, and with a tool too.
    [Fact]
    public void AJerkToTheSideDoesNotHoldEither()
    {
        var jerks = TurnMeasure.Of([Good, Good with { Roll = TurnMeasure.MostRollStep + 0.1 }]);

        Assert.False(jerks.Holds(aims: false));
        Assert.False(jerks.Holds(aims: true));
        Assert.False(jerks.Holds(aims: false, hasTool: true));
        Assert.True(TurnMeasure.Of([Good, Good with { Roll = -TurnMeasure.MostRollStep }]).Holds(aims: false));
    }

    // Whoever taps D and A in turn, however fast he taps and goes. As drawn with the weapon let down it is about 1.7 times as large, for each bone of the spine takes some of the lean of the one below it once more, and the steps have the chest go 0.4 to a side beside it.
    [Fact]
    public void TheRulesOwnLeanToTheSideIsWithinTheLimit()
    {
        var most = 0.0;
        foreach (var (speed, pictures) in from s in new double[] { 1.5, 5, 8 } from p in Enumerable.Range(1, 90) select (s, p))
        {
            var lean = new BodyLean();
            for (var i = 0; i < 360; i++)
            {
                var was = lean.Right;
                lean.Go(speed, i / pictures % 2 == 0 ? 90 : -90, 0, 1.0 / 60);
                most = Math.Max(most, Math.Abs(lean.Right - was));
            }
        }

        Assert.InRange(most, 1.5, (TurnMeasure.MostRollStep - 0.4) / 1.7);
        // A trunk that leaned at once would be caught when he only starts to the side.
        Assert.True(1.7 * BodyLean.Most > 2 * TurnMeasure.MostRollStep);
    }

    // It is nearly straight when it is all used, and the elbow then snaps. With a tool in the hands nothing is asked of it.
    [Fact]
    public void AnArmThatIsStretchedDoesNotHold()
    {
        var stretched = TurnMeasure.Of([Good with { LeftArm = TurnMeasure.MostLeftArm + 0.01 }]);

        Assert.False(stretched.Holds(aims: false));
        Assert.False(stretched.Holds(aims: true));
        Assert.True(stretched.Holds(aims: false, hasTool: true));
        Assert.True(TurnMeasure.Of([Good with { LeftArm = 0.96 }]).Holds(aims: true));
    }

    // The chest that turns at once has not followed: neither for who aims nor for who has the weapon let down, nor with a tool.
    [Fact]
    public void AChestThatSnapsDoesNotHold()
    {
        var snaps = TurnMeasure.Of([Good, Good with { Chest = TurnMeasure.MostChestStep + 0.1 }]);

        Assert.False(snaps.Holds(aims: false));
        Assert.False(snaps.Holds(aims: true));
        Assert.False(snaps.Holds(aims: false, hasTool: true));
        Assert.True(TurnMeasure.Of([Good, Good with { Chest = TurnMeasure.MostChestStep }]).Holds(aims: false));
    }

    [Fact]
    public void TheChestsStepIsMeasuredTheShortWay() =>
        Assert.Equal(2, TurnMeasure.Of([Good with { Chest = 179 }, Good with { Chest = -179 }]).ChestStep, 1e-9);

    // Of all the pictures the most, the short way; it is said and not judged.
    [Fact]
    public void TheNeckIsMeasuredFromTheChestToTheHead()
    {
        var most = TurnMeasure.Of([Good with { Chest = 40, Head = -2 }, Good with { Chest = 41, Head = 5 }]);

        Assert.Equal(42, most.Neck, 1e-9);
        Assert.Equal(10, TurnMeasure.Of([Good with { Chest = 175, Head = -175 }]).Neck, 1e-9);
        Assert.True((most with { Neck = 170 }).Holds(aims: false));
    }

    // From any way to any other, with the weapon anywhere: what the rule itself gives is within the limit, with room for the 1.4 degrees that the steps add while the weapon is in the hands.
    [Fact]
    public void TheRulesOwnChestIsWithinTheLimit()
    {
        (bool Aims, bool IsShouldered, double Turned)[] holds = [(false, false, 0), (false, false, 38), (false, true, 44), (true, true, 29)];
        var ways = Enumerable.Range(-12, 24).Select(i => 15.0 * i).ToList();
        var most = 0.0;
        foreach (var (from, to, one, other) in from a in ways from b in ways from c in holds from d in holds select (a, b, c, d))
        {
            var turn = new LegsTurn();
            for (var i = 0; i < 120; i++)
            {
                var (way, hold, was) = (i < 60 ? from : to, i < 60 ? one : other, turn.Chest);
                turn.Go(5, way, 1.0 / 60, hold.IsShouldered, hold.Turned, hold.Aims);
                most = Math.Max(most, Math.Abs(turn.Chest - was));
            }
        }

        Assert.InRange(most, 4, TurnMeasure.MostChestStep - 1.4);
    }

    // Whoever changes from one side to the other is caught if the chest does not glide.
    [Fact]
    public void AChestThatFollowedAtOnceWouldBePastTheLimit()
    {
        var turn = new LegsTurn();
        double Share() => Math.Clamp(turn.Legs * ChestShare.AtRest.Of, -ChestShare.AtRest.Most, ChestShare.AtRest.Most);
        var most = 0.0;
        for (var i = 0; i < 120; i++)
        {
            var was = Share();
            turn.Go(5, i < 60 ? 90 : -90, 1.0 / 60);
            most = Math.Max(most, i < 60 ? 0 : Math.Abs(Share() - was));
        }

        Assert.True(most > TurnMeasure.MostChestStep, $"{most}");
    }

    [Fact]
    public void WhoAimsMayBeWrungLess()
    {
        var wrung = TurnMeasure.Of([Good with { Chest = TurnMeasure.MostWrungAiming + 0.1 }]);

        Assert.True(wrung.Holds(aims: false));
        Assert.False(wrung.Holds(aims: true));
        Assert.False(TurnMeasure.Of([Good with { Chest = TurnMeasure.MostWrungDrawn + 0.1 }]).Holds(aims: false));
    }

    [Fact]
    public void OnlyTheBarrelOfWhoAimsMustBeStill()
    {
        var swings = TurnMeasure.Of([Good, Good with { Barrel = TurnMeasure.MostSwing + 0.01 }]);

        Assert.False(swings.Holds(aims: true));
        Assert.True(swings.Holds(aims: false));
        Assert.True(TurnMeasure.Of([Good, Good with { Barrel = TurnMeasure.MostSwing }]).Holds(aims: true));
    }

    [Fact]
    public void TheRightHandMayNotSlipEither() =>
        Assert.False(TurnMeasure.Of([Good with { RightPalmMm = TurnMeasure.MostRightPalmMm + 0.1 }]).Holds(aims: false));

    // He has it at the sight.
    [Fact]
    public void TheHeadOfWhoAimsIsNotAsked()
    {
        var bent = TurnMeasure.Of([Good with { Head = 16 }]);

        Assert.True(bent.Holds(aims: true));
        Assert.False(bent.Holds(aims: false));
    }

    // One broken picture among whole ones, whatever is broken in it and whether that is asked or not.
    [Fact]
    public void AReadingThatIsNoNumberDoesNotHold()
    {
        TurnSample[] broken =
        [
            Good with { Hips = double.NaN }, Good with { Chest = double.NaN }, Good with { Head = double.NaN }, Good with { Pitch = double.NaN }, Good with { Roll = double.NaN }, Good with { Barrel = double.NaN },
            Good with { BarrelUp = double.NaN }, Good with { RightPalmMm = double.NaN }, Good with { LeftPalmMm = double.NaN }, Good with { LeftArm = double.NaN }, Good with { EyeMm = double.PositiveInfinity },
            Good with { HeadMm = new Vector3(0, float.NaN, 0) }, Good with { BehindSightMm = double.NaN },
        ];

        Assert.All(broken, one =>
        {
            var most = TurnMeasure.Of([Good, one, Good]);
            Assert.True(double.IsNaN(most.Neck));
            Assert.False(most.Holds(aims: false));
            Assert.False(most.Holds(aims: true));
            Assert.False((most with { HeadAside = 0 }).Holds(aims: false, hasTool: true));
        });
    }

    // Whoever aims or not, and with a tool too: the head has leaped.
    [Fact]
    public void AHeadThatLeapsOnTheChestDoesNotHold()
    {
        TurnMeasure Goes(double millimetres) => TurnMeasure.Of([Good, Good with { HeadMm = Good.HeadMm + ((float)millimetres * Vector3.Normalize(new Vector3(1, -2, 3))) }]);
        var leaps = Goes(TurnMeasure.MostHeadStepMm + 0.1);

        Assert.Equal(TurnMeasure.MostHeadStepMm + 0.1, leaps.HeadStepMm, 1e-3);
        Assert.False(leaps.Holds(aims: true));
        Assert.False(leaps.Holds(aims: false));
        Assert.False(leaps.Holds(aims: false, hasTool: true));
        Assert.True(Goes(TurnMeasure.MostHeadStepMm - 0.1).Holds(aims: true));
    }

    // While the weapon comes up too, from when it is nearly there.
    [Fact]
    public void AnEyeThatLeapsBehindTheSightDoesNotHold()
    {
        var leaps = TurnMeasure.Of([Good with { BehindSightMm = null }, Good, Good with { BehindSightMm = 150 - TurnMeasure.MostSightStepMm - 0.1 }]);

        Assert.Equal(TurnMeasure.MostSightStepMm + 0.1, leaps.SightStepMm, 1e-9);
        Assert.False(leaps.Holds(aims: false));
        Assert.True(leaps.Holds(aims: false, hasTool: true));
        // Before that, nothing is known of it, and that is no leap.
        Assert.Equal((0, 0), (TurnMeasure.Of([Good with { BehindSightMm = null }, Good]).SightStepMm, TurnMeasure.Of([Good with { BehindSightMm = null }]).SightStrokeMm));
    }

    // A little in each picture, but all the way there and back in a step.
    [Fact]
    public void AHeadThatPumpsBehindTheSightDoesNotHoldForWhoAims()
    {
        TurnMeasure Pumps(double millimetres) => TurnMeasure.Of([.. Enumerable.Range(0, 60).Select(i => Good with { BehindSightMm = 150 + (millimetres / 2 * Math.Cos(Math.PI * i / 10)) })]);
        var pumps = Pumps(TurnMeasure.MostSightStrokeMm + 0.1);

        Assert.Equal(TurnMeasure.MostSightStrokeMm + 0.1, pumps.SightStrokeMm, 1e-9);
        Assert.True(pumps.SightStepMm < 3);
        Assert.False(pumps.Holds(aims: true));
        Assert.True(pumps.Holds(aims: false));
        Assert.True(Pumps(TurnMeasure.MostSightStrokeMm - 0.1).Holds(aims: true));
    }

    // A check that measured nothing has not passed.
    [Fact]
    public void NoPictureIsNoMeasure() => Assert.Throws<ArgumentException>(() => TurnMeasure.Of([]));
}

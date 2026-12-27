using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class TurnMeasureTests
{
    // The waist not wrung, the hands on their points and the eye on the sight.
    private static readonly TurnSample Good = new(0, 0, 0, 10, 0, 0, 0, 9, 4, 0.9, 0);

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
            Good with { Head = 2, Pitch = 12.5, BarrelUp = 0.2, LeftPalmMm = 4.5, LeftArm = 0.95 },
            Good with { Pitch = 11.5 }]);

        Assert.Equal((3, 2.5, 11, 4.5, 0.95, 1), (most.HeadAside, most.PitchStep, most.RightPalmMm, most.LeftPalmMm, most.LeftArm, most.EyeMm));
        Assert.Equal(0.3, most.BarrelUpSwing, 1e-9);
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
        ];

        Assert.All(broken, one =>
        {
            var most = TurnMeasure.Of([Good, one, Good]);
            Assert.False(most.Holds(aims: false));
            Assert.False(most.Holds(aims: true));
            Assert.False((most with { HeadAside = 0 }).Holds(aims: false, hasTool: true));
        });
    }

    // A check that measured nothing has not passed.
    [Fact]
    public void NoPictureIsNoMeasure() => Assert.Throws<ArgumentException>(() => TurnMeasure.Of([]));
}

using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>Where the hips and the legs go when one goes another way than one faces.</summary>
public class LegsTurnTests
{
    private const double Frame = 1.0 / 60;
    private const double Jog = 5;

    // W, W+D, D, S+D, S, S+A, A and W+A: the legs, whether the steps go backward, and the hips, which take two thirds.
    [Theory]
    [InlineData(0, 0, false, 0)]
    [InlineData(45, 45, false, 30)]
    [InlineData(90, 90, false, 60)]
    [InlineData(135, -45, true, -30)]
    [InlineData(180, 0, true, 0)]
    [InlineData(-135, 45, true, 30)]
    [InlineData(-90, -90, false, -60)]
    [InlineData(-45, -45, false, -30)]
    public void TheLegsGoWhereOneGoesAndBackwardWhereTheyCannot(double way, double legs, bool backward, double hips)
    {
        var turn = After(new LegsTurn(), way, 1);

        Assert.Equal(legs, turn.Legs, 1e-3);
        Assert.Equal(hips, turn.Hips, 1e-3);
        Assert.Equal(backward, turn.IsBackward);
        Assert.Equal(backward ? -1 : 1, turn.Along, 1e-6);
    }

    // The chest goes some of the way after the hips: with the weapon let down two fifths of the legs' turn.
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(45, 45, 30, 18)]
    [InlineData(90, 90, 60, 36)]
    [InlineData(135, -45, -30, -18)]
    [InlineData(-135, 45, 30, 18)]
    [InlineData(-90, -90, -60, -36)]
    [InlineData(-45, -45, -30, -18)]
    public void TheChestFollowsSomeOfTheWay(double way, double legs, double hips, double chest)
    {
        var turn = After(new LegsTurn(), way, 2);

        Assert.Equal(legs, turn.Legs, 0.01);
        Assert.Equal(hips, turn.Hips, 0.01);
        Assert.Equal(chest, turn.Chest, 0.01);
    }

    // The sight is before the eye and the left arm nearly straight: whoever aims turns the chest little. The weapon has it 29 degrees to the right.
    [Theory]
    [InlineData(90, 10, 60)]
    [InlineData(-45, -5.4, -21.4)]
    public void WhoAimsTurnsTheChestLittle(double way, double chest, double hips)
    {
        var turn = After(new LegsTurn(), way, 2, isShouldered: true, chestTurned: 29, aims: true);

        Assert.Equal(chest, turn.Chest, 0.01);
        Assert.Equal(hips, turn.Hips, 0.01);
    }

    [Theory]
    [InlineData(false, false, 0.4, 36)]
    [InlineData(false, true, 0.2, 15)]
    [InlineData(true, true, 0.12, 10)]
    [InlineData(true, false, 0.12, 10)]
    public void TheChestFollowsLessTheNearerTheWeaponIsToTheEye(bool aims, bool isShouldered, double of, double most) =>
        Assert.Equal(new ChestShare(of, most), ChestShare.For(aims, isShouldered));

    [Fact]
    public void TheHipsLeadAndTheChestComesAfter()
    {
        var turn = After(After(new LegsTurn(), 0, 1), 90, 0.1);

        Assert.True(turn.Hips / 60 >= (turn.Chest / 36) + 0.1, $"hips {turn.Hips}, chest {turn.Chest}");
        After(turn, 90, 0.6);
        Assert.Equal(60, turn.Hips, 1.0);
        Assert.Equal(36, turn.Chest, 1.0);
    }

    // One taps D and A in turn, faster than the body can follow. The farthest there is, from one side where one has gone for long, is held by TurnMeasureTests.
    [Fact]
    public void TheChestDoesNotSnapWhenOneGoesToAndFro()
    {
        var turn = new LegsTurn();
        var (chest, most) = (turn.Chest, 0.0);
        for (var i = 0; i < 180; i++)
        {
            turn.Go(Jog, i / 9 % 2 == 0 ? 90 : -90, Frame);
            most = Math.Max(most, Math.Abs(turn.Chest - chest));
            chest = turn.Chest;
            Assert.InRange(chest, -36, 36);
        }

        // It does move.
        Assert.InRange(most, 1, 4);
    }

    // The weapon goes to the eye and away again while one goes to the side: how much the chest follows changes at once, and the chest does not.
    [Fact]
    public void TheChestDoesNotSnapWhenTheWeaponComesToTheEye()
    {
        var turn = After(new LegsTurn(), 90, 2);
        var chest = turn.Chest;
        for (var i = 0; i < 240; i++)
        {
            var aims = i < 120;
            turn.Go(Jog, 90, Frame, isShouldered: aims, aims: aims);
            Assert.InRange(Math.Abs(turn.Chest - chest), 0, 4);
            chest = turn.Chest;
        }

        Assert.Equal(36, chest, 0.01);
    }

    // With the butt in the right shoulder the chest faces to the right: straight to the left the hips are turned under it and the steps go backward, and all other ways are as before.
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(45, 45, false)]
    [InlineData(90, 90, false)]
    [InlineData(135, -45, true)]
    [InlineData(180, 0, true)]
    [InlineData(-135, 45, true)]
    [InlineData(-90, 90, true)]
    [InlineData(-45, -45, false)]
    public void WithTheButtInTheShoulderOneStepsBackwardToTheLeft(double way, double legs, bool backward)
    {
        var turn = After(new LegsTurn(), way, 2, isShouldered: true, chestTurned: 44);

        Assert.Equal(legs, turn.Legs, 0.01);
        Assert.Equal(backward, turn.IsBackward);
        // The weapon has the chest 44 degrees to the right at the most, and the waist is not wrung farther than it may be.
        Assert.InRange(44 + turn.Chest - turn.Hips, -20, 45.01);
        for (var i = 0; i < 240; i++)
        {
            turn.Go(Jog, way + (12 * Math.Sin(i * 0.7)), Frame, isShouldered: true, chestTurned: 44);
            Assert.Equal(backward, turn.IsBackward);
            Assert.InRange(44 + turn.Chest - turn.Hips, -20, 45.01);
        }
    }

    // Who carries a weapon in one of the ways to let it down has the chest turned 38 degrees to the right. The legs go where they went, the chest does not follow them past the hips, and the hips are not farther from it than a waist can be wrung.
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(45, 45, 30, 0)]
    [InlineData(90, 90, 60, 12)]
    [InlineData(135, -45, -25, -18)]
    [InlineData(-135, 45, 30, 0)]
    [InlineData(-90, -90, -43, -36)]
    [InlineData(-45, -45, -25, -18)]
    public void TheWaistIsNotWrungUnderAChestThatIsTurned(double way, double legs, double hips, double chest)
    {
        var turn = After(new LegsTurn(), way, 2, chestTurned: 38);

        Assert.Equal(legs, turn.Legs, 0.01);
        Assert.Equal(hips, turn.Hips, 0.01);
        Assert.Equal(chest, turn.Chest, 0.01);
        Assert.InRange(38 + turn.Chest - turn.Hips, -45.01, 45.01);
    }

    // The neck turns back again all that the chest is turned: the share takes it no farther than 50 degrees from ahead, to either side. What the weapon alone has turned farther is left as it is, and never turned back.
    [Theory]
    [InlineData(38, 90, 12)]
    [InlineData(-38, -90, -12)]
    [InlineData(55, 90, 0)]
    [InlineData(-55, -90, 0)]
    [InlineData(55, -90, -36)]
    [InlineData(-55, 90, 36)]
    [InlineData(10, 90, 36)]
    public void TheChestIsNotTakenFartherThanTheNeckTurnsBack(double turned, double way, double chest)
    {
        var turn = After(new LegsTurn(), way, 2, chestTurned: turned);

        Assert.Equal(50, LegsTurn.MostFromAhead);
        Assert.Equal(chest, turn.Chest, 0.01);
    }

    [Fact]
    public void WithTheButtInTheShoulderTheNeckIsSparedToo() =>
        Assert.Equal(6, After(new LegsTurn(), 90, 2, isShouldered: true, chestTurned: 44).Chest, 0.01);

    // Nor to the left is the chest taken past the hips. No weapon turns it there today.
    [Fact]
    public void AChestThatIsTurnedToTheLeftDoesNotGoPastTheHipsEither()
    {
        var turn = After(new LegsTurn(), -45, 2, chestTurned: -20);

        Assert.Equal(-10, turn.Chest, 0.01);
        Assert.Equal(-30, turn.Hips, 0.01);
    }

    // A chest that is turned farther than that by itself does not turn the hips.
    [Fact]
    public void AChestAloneDoesNotTurnTheHips()
    {
        var turn = new LegsTurn();
        turn.Go(0, 0, Frame, chestTurned: 90);

        Assert.Equal(0, turn.Hips);
    }

    [Fact]
    public void WhoAimsAndGoesFromSideToSideDoesNotSwingTheLegs()
    {
        var turn = After(new LegsTurn(), 90, 1, isShouldered: true);
        turn.Go(Jog, -90, Frame, isShouldered: true);

        Assert.Equal(90, turn.Legs, 1e-3);
        Assert.Equal(-1, turn.Along, 1e-6);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void TheButtIsInTheShoulderOfWhoAimsOrIsReadyTo(bool ready, bool aims, bool shouldered) =>
        Assert.Equal(shouldered, new PersonSeen { Speed = 2, Ready = ready, Aims = aims }.Goes.IsShouldered);

    [Fact]
    public void WhoGoesStraightAheadIsNotTouched()
    {
        var turn = After(new LegsTurn(), 0, 2);

        Assert.Equal((0, 0, 0, 1), (turn.Legs, turn.Hips, turn.Chest, turn.Along));
    }

    // Somebody else's way is read from whole centimetres: at any of the keys' eight ways it may waver, and the legs do not change.
    [Theory]
    [InlineData(90)]
    [InlineData(-90)]
    [InlineData(135)]
    [InlineData(-135)]
    [InlineData(180)]
    public void AWayThatWaversDoesNotHaveTheLegsGoToAndFro(double way)
    {
        var turn = After(new LegsTurn(), way, 1);
        var (backward, most) = (turn.IsBackward, 0.0);
        for (var i = 0; i < 240; i++)
        {
            turn.Go(Jog, way + (12 * Math.Sin(i * 0.7)), Frame);
            Assert.Equal(backward, turn.IsBackward);
            most = Math.Max(most, Math.Abs(Math.Abs(turn.Legs) - (backward ? 180 - Math.Abs(way) : Math.Abs(way))));
        }

        Assert.InRange(most, 0, 13);
    }

    // Nor do his shoulders tremble.
    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    [InlineData(90)]
    [InlineData(135)]
    [InlineData(180)]
    [InlineData(-135)]
    [InlineData(-90)]
    [InlineData(-45)]
    public void AWayThatWaversMovesTheChestLittle(double way)
    {
        var turn = After(new LegsTurn(), way, 2);
        var (chest, most) = (turn.Chest, 0.0);
        for (var i = 0; i < 240; i++)
        {
            turn.Go(Jog, way + (12 * Math.Sin(i * 0.7)), Frame);
            most = Math.Max(most, Math.Abs(turn.Chest - chest));
        }

        Assert.InRange(most, 0, 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void AtTheLimitTheyKeepToWhatTheyDid(int side)
    {
        var turn = After(new LegsTurn(), 90 * side, 1);

        Assert.False(After(turn, side * (LegsTurn.BackwardFrom + LegsTurn.Hold - 0.1), 1).IsBackward);
        Assert.True(After(turn, side * (LegsTurn.BackwardFrom + LegsTurn.Hold), 1).IsBackward);
        Assert.True(After(turn, side * (LegsTurn.BackwardFrom - LegsTurn.Hold), 1).IsBackward);
        Assert.False(After(turn, side * (LegsTurn.BackwardFrom - LegsTurn.Hold - 0.1), 1).IsBackward);
    }

    // From any of the eight ways to any other: no leap in the turn nor in the pace, and never farther round than a body can.
    [Fact]
    public void NothingSnapsWhicheverWayOneTurns()
    {
        double[] ways = [0, 45, 90, 135, 180, -135, -90, -45];
        foreach (var (from, to) in from a in ways from b in ways select (a, b))
        {
            var turn = After(new LegsTurn(), from, 1);
            var (legs, swift) = (turn.Legs, 0.0);
            var hurriedMost = 0.0;
            for (var i = 0; i < 60; i++)
            {
                turn.Go(Jog, to, Frame);
                var goes = (turn.Legs - legs) / Frame;
                hurriedMost = Math.Max(hurriedMost, Math.Abs(goes - swift));
                (legs, swift) = (turn.Legs, goes);
                Assert.InRange(turn.Legs, -LegsTurn.BackwardFrom - LegsTurn.Hold, LegsTurn.BackwardFrom + LegsTurn.Hold);
                Assert.InRange(turn.Hips, -LegsTurn.MostHips, LegsTurn.MostHips);
            }

            // 180 degrees, the most there is between two of them, is begun by no more than 13 degrees in the first sixtieth of a second.
            Assert.InRange(hurriedMost * Frame, 0, 13);
            Assert.Equal(turn.IsBackward ? -1 : 1, turn.Along, 1e-3);
        }
    }

    [Fact]
    public void ItTakesLessThanAStepAndIsTheSameWhateverTheFramesAre()
    {
        var turn = After(After(new LegsTurn(), 0, 1), 90, 0.25);
        var coarse = After(new LegsTurn(), 0, 1);
        coarse.Go(Jog, 90, 0.25);

        Assert.InRange(turn.Legs, 80, 90);
        Assert.Equal(turn.Legs, coarse.Legs, 1e-9);
    }

    [Fact]
    public void WhoStopsStandsStraightAgain()
    {
        var turn = After(new LegsTurn(), 135, 1);
        for (var i = 0; i < 60; i++)
        {
            turn.Go(Gait.IdleBelow - 0.01, 135, Frame);
            Assert.Equal((1, false), (turn.Along, turn.IsBackward));
        }

        Assert.Equal(0, turn.Legs, 1e-3);
    }

    // Straight back the foot that goes backward goes at once: a pace that turns about is no slower for it.
    [Fact]
    public void FromAheadToStraightBackTheHipsStayAndTheStepsTurn()
    {
        var turn = After(new LegsTurn(), 0, 1);
        turn.Go(Jog, 180, Frame);

        Assert.Equal((0, -1), (turn.Legs, turn.Along));
    }

    private static LegsTurn After(LegsTurn turn, double way, double seconds, bool isShouldered = false, double chestTurned = 0, bool aims = false)
    {
        for (var i = 0; i < (int)Math.Round(seconds / Frame); i++)
        {
            turn.Go(Jog, way, Frame, isShouldered, chestTurned, aims);
        }

        return turn;
    }
}

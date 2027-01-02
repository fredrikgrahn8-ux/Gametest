using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>Wrists, the chest's turn and the head behind the sight.</summary>
public class WeaponHoldTests
{
    private const float Near = 1e-5f;

    [Fact]
    public void ThePalmsMiddleIsOnThePointAndTheWristBehindIt()
    {
        var point = new Vector3(0.4f, -0.03f, 0.01f);
        var middle = new Vector3(0, 0.085f, 0.02f);
        // The fingers are not at a right angle to the palm: the palm is what holds.
        var wrist = WeaponHold.Wrist(point, new Vector3(1, 0.3f, 0), Vector3.UnitY, middle);

        Assert.InRange(Vector3.Distance(point, wrist.Point(middle)), 0, Near);
        Assert.InRange(Vector3.Distance(Vector3.UnitY, wrist.Z), 0, Near);
        Assert.InRange(Vector3.Distance(Vector3.UnitX, wrist.Y), 0, Near);
        Assert.InRange(Vector3.Distance(Vector3.Cross(wrist.X, wrist.Y), wrist.Z), 0, Near);
        Assert.True(wrist.At.X < point.X - 0.08f && wrist.At.Y < point.Y - 0.015f);
    }

    [Fact]
    public void TheChestTurnsJustAsFarAsTheArmNeeds()
    {
        static double Stretch(double turn) => 0.8 - (0.4 * turn);
        Assert.Equal(0.2, WeaponHold.LeastTurn(Stretch, 0.9, 0.2, 1.2), 9);
        Assert.InRange(WeaponHold.LeastTurn(Stretch, 0.5, 0.2, 1.2), 0.75, 0.77);
    }

    [Fact]
    public void WhereNoTurnIsEnoughItIsTheOneThatComesNearest() =>
        Assert.InRange(WeaponHold.LeastTurn(turn => 1 + Math.Abs(turn - 0.7), 0.5, 0.2, 1.2), 0.68, 0.72);

    [Fact]
    public void TheElbowPointsWhereItIsWishedWhenTheHandAgrees()
    {
        // The elbow is under the line, and the hand goes on as the forearm comes.
        var elbow = WeaponHold.Elbow(Vector3.Zero, new Vector3(0, 0, 0.36f), 0.255f, 0.255f, -Vector3.UnitY, Vector3.Normalize(new Vector3(0, 1, 1)));
        Assert.InRange(Vector3.Distance(-Vector3.UnitY, elbow), 0, 0.05f);
    }

    [Fact]
    public void TheElbowGoesRoundTowardWhereTheWristIsStraighter()
    {
        var elbow = WeaponHold.Elbow(Vector3.Zero, new Vector3(0, 0, 0.36f), 0.255f, 0.255f, -Vector3.UnitY, Vector3.UnitX);
        // Some 40 degrees round: a wrist that could have its way alone would take it as far as it goes, past 60.
        Assert.InRange(MathF.Atan2(-elbow.X, -elbow.Y), 0.5f, 0.9f);
        Assert.InRange(elbow.Length(), 1 - Near, 1 + Near);
        Assert.InRange(elbow.Z, -Near, Near);
    }

    [Fact]
    public void TheEyeIsOnTheSightsLineWhenTheNeckReaches()
    {
        var neck = new Vector3(0, 1.5f, 0);
        var eye = new Vector3(-0.03f, 0.1f, 0.1f);
        var sight = new Vector3(-0.04f, 1.68f, 0.6f);
        var head = WeaponHold.HeadBehindSight(neck, 0.08f, 0.1f, sight, Vector3.UnitZ, eye);
        var seeing = head + eye;

        Assert.InRange(Vector3.Distance(neck, head), 0.08f - Near, 0.1f + Near);
        Assert.InRange(new Vector2(seeing.X - sight.X, seeing.Y - sight.Y).Length(), 0, Near);
        // As far forward as the neck goes.
        Assert.InRange(Vector3.Distance(neck, head), 0.1f - Near, 0.1f + Near);
        Assert.True(head.Z > neck.Z);
    }

    // From well within the neck's reach to well out of it, a tenth of a millimetre at a time. A head that is always as far forward as the neck goes makes 4.5 mm of the first of them that is within reach.
    [Fact]
    public void TheHeadDoesNotLeapWhereTheNeckOnlyJustReachesTheLine()
    {
        const float step = 0.0001f;
        var neck = new Vector3(0, 1.5f, 0);
        Vector3? before = null;
        for (var apart = 0.05f; apart < 0.15f; apart += step)
        {
            var head = WeaponHold.HeadBehindSight(neck, 0.08f, 0.1f, new Vector3(0, 1.5f + apart, 0.3f), Vector3.UnitZ, Vector3.Zero);
            Assert.InRange(Vector3.Distance(neck, head), 0.08f - Near, 0.1f + Near);
            Assert.InRange(head.Y, 1.5f, 1.5f + MathF.Min(apart, 0.1f) + Near);
            // On the line as long as the neck reaches it.
            Assert.True(apart > 0.1f || MathF.Abs(head.Y - 1.5f - apart) < Near, $"{apart}: {head}");
            Assert.InRange(before is { } was ? Vector3.Distance(was, head) : 0, 0, (WeaponHold.GivesAtTheEdge + 0.5f) * step);
            before = head;
        }
    }

    // As when one stands and aims: there the neck is drawn out as far as it goes.
    [Fact]
    public void WellWithinTheNecksReachTheHeadIsAsFarForwardAsItGoes()
    {
        var neck = new Vector3(0, 1.5f, 0);
        for (var apart = 0.01f; apart < 0.084f; apart += 0.001f)
        {
            Assert.InRange(Vector3.Distance(neck, WeaponHold.HeadBehindSight(neck, 0.08f, 0.1f, new Vector3(0, 1.5f + apart, 0.3f), Vector3.UnitZ, Vector3.Zero)), 0.1f - Near, 0.1f + Near);
        }
    }

    [Fact]
    public void TheEyeIsNeverNearerTheSightThanGiven()
    {
        var sight = new Vector3(0, 1.69f, 0.08f);
        var eye = new Vector3(0, 0.1f, 0.1f);
        var head = WeaponHold.HeadBehindSight(new Vector3(0, 1.5f, 0), 0.08f, 0.1f, sight, Vector3.UnitZ, eye);
        Assert.InRange((head + eye).Z, 0.08f - Near, 0.08f + Near);
    }

    [Fact]
    public void ANeckIsNeverShorterThanItIs()
    {
        var neck = new Vector3(0, 1.5f, 0);
        var head = WeaponHold.HeadBehindSight(neck, 0.08f, 0.1f, new Vector3(0, 1.53f, 0.01f), Vector3.UnitZ, Vector3.Zero);
        Assert.InRange(Vector3.Distance(neck, head), 0.08f - Near, 0.08f + Near);
        Assert.InRange(head.Y, 1.53f - Near, 1.53f + Near);
        Assert.True(head.Z < neck.Z);
    }

    [Fact]
    public void ANeckAheadOfTheSightIsNotDrawnOutPastItsLength()
    {
        var neck = new Vector3(0, 1.5f, 0.07f);
        var head = WeaponHold.HeadBehindSight(neck, 0.08f, 0.1f, new Vector3(0, 1.51f, 0), Vector3.UnitZ, Vector3.Zero);
        Assert.InRange(Vector3.Distance(neck, head), 0.08f - Near, 0.1f + Near);
    }

    [Fact]
    public void WhatHasNoDirectionStillGivesOne()
    {
        static void IsTurned(Vector3 v) => Assert.InRange(v.Length(), 1 - Near, 1 + Near);
        IsTurned(WeaponHold.Elbow(Vector3.Zero, Vector3.UnitZ * 0.3f, 0.25f, 0.25f, Vector3.UnitZ, Vector3.UnitX));
        IsTurned(WeaponHold.Elbow(Vector3.Zero, Vector3.Zero, 0.25f, 0.25f, -Vector3.UnitY, Vector3.UnitX));
        var wrist = WeaponHold.Wrist(Vector3.Zero, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY);
        IsTurned(wrist.X);
        IsTurned(wrist.Y);
        IsTurned(wrist.At);
    }

    [Fact]
    public void OutOfReachTheHeadIsAsNearAsTheNeckLetsIt()
    {
        var neck = new Vector3(0, 1.5f, 0);
        var head = WeaponHold.HeadBehindSight(neck, 0.08f, 0.1f, new Vector3(0.5f, 1.5f, 0.5f), Vector3.UnitZ, Vector3.Zero);
        Assert.InRange(Vector3.Distance(new Vector3(0.1f, 1.5f, 0), head), 0, Near);
    }
}

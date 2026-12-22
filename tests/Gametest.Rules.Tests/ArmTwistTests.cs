using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How an arm's turn about its own length is shared over its joints.</summary>
public class ArmTwistTests
{
    private const float Near = 1e-4f;

    private static Quaternion About(Vector3 axis, float angle) => Quaternion.CreateFromAxisAngle(axis, angle);

    [Fact]
    public void OnlyTheTurnAboutTheLengthIsTwist()
    {
        var bent = About(Vector3.Normalize(new Vector3(1, 0, 0.4f)), 1.4f);
        Assert.InRange(ArmTwist.Of(bent), -Near, Near);
        Assert.InRange(ArmTwist.Of(bent * About(Vector3.UnitY, 0.6f)), 0.6f - Near, 0.6f + Near);
        Assert.InRange(ArmTwist.Of(Quaternion.Negate(bent * About(Vector3.UnitY, -0.6f))), -0.6f - Near, -0.6f + Near);
    }

    [Fact]
    public void AJointBentRightRoundHasNoTwistToTellOf() =>
        Assert.InRange(ArmTwist.Of(About(Vector3.UnitX, MathF.PI)), -Near, Near);

    [Fact]
    public void EveryJointTakesItsShareAndTheHandStaysAsItWas()
    {
        var (upper, lower, hand) = (
            About(Vector3.UnitZ, 1.2f) * About(Vector3.UnitY, 1.1f), About(Vector3.UnitX, -1.3f) * About(Vector3.UnitY, -0.2f),
            About(Vector3.UnitZ, 0.4f) * About(Vector3.UnitY, 0.3f));
        var (rolled, carried) = ArmTwist.Share(ArmTwist.Of(upper), ArmTwist.Of(lower), ArmTwist.Of(hand));

        // As a skeleton has it: each bone's turn on the one before, which has been rolled about its own length.
        var newUpper = upper * About(Vector3.UnitY, rolled);
        var newLower = About(Vector3.UnitY, -rolled) * lower * About(Vector3.UnitY, carried);
        var newHand = About(Vector3.UnitY, -carried) * hand;
        var all = 1.1f - 0.2f + 0.3f;
        Assert.InRange(ArmTwist.Of(newUpper), (ArmTwist.AtShoulder * all) - Near, (ArmTwist.AtShoulder * all) + Near);
        Assert.InRange(ArmTwist.Of(newLower), (ArmTwist.AtElbow * all) - Near, (ArmTwist.AtElbow * all) + Near);
        var (before, after) = (upper * lower * hand, newUpper * newLower * newHand);
        Assert.InRange(MathF.Abs(Quaternion.Dot(before, after)), 1 - Near, 1 + Near);
    }

    [Fact]
    public void AnArmWithoutTwistIsLeftAsItIs()
    {
        var (rolled, carried) = ArmTwist.Share(0, 0, 0);
        Assert.InRange(rolled, -Near, Near);
        Assert.InRange(carried, -Near, Near);
    }
}

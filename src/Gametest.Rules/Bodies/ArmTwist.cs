using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// How an arm turns about its own length. The hand asks for the turn, and a person takes it up little by little from the shoulder to the
/// wrist; a skeleton without bones for it has three joints to share it over. Where one took it all, the skin round that joint would be
/// wrung. Angles are in radians and about a bone's Y, which runs along it.
/// </summary>
public static class ArmTwist
{
    /// <summary>The part of the whole twist that the shoulder's joint takes, where it is seen the most; what is left is the wrist's, under the cuff.</summary>
    public const float AtShoulder = 0.26f;

    /// <summary>The part that the elbow takes.</summary>
    public const float AtElbow = 0.34f;

    /// <summary>
    /// How much of a joint's turn from its rest is about the length of the bone that turns, from -pi to pi; the rest of it bends the
    /// joint. A joint bent right round has none that can be told.
    /// </summary>
    public static float Of(Quaternion turned)
    {
        const float least = 1e-6f;
        return (turned.Y * turned.Y) + (turned.W * turned.W) < least ? 0 : MathF.IEEERemainder(2 * MathF.Atan2(turned.Y, turned.W), MathF.Tau);
    }

    /// <summary>
    /// How far the upper arm and the forearm are rolled about their own lengths, each from where it is in space, for the three joints to have
    /// their shares. The elbow, the wrist and the hand stay where they are.
    /// </summary>
    /// <param name="shoulder">The twist of the upper arm on the shoulder as it is.</param>
    /// <param name="elbow">The forearm's on the upper arm.</param>
    /// <param name="wrist">The hand's on the forearm.</param>
    public static (float UpperArm, float Forearm) Share(float shoulder, float elbow, float wrist)
    {
        var all = shoulder + elbow + wrist;
        return ((AtShoulder * all) - shoulder, ((AtShoulder + AtElbow) * all) - shoulder - elbow);
    }
}

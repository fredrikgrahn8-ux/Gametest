using Godot;

namespace Gametest.Client;

/// <summary>
/// Opens the hands of a placeholder's body that holds nothing: its movements clench them. The fingers hang half bent, the forefinger least and the
/// little finger most, as they do on a hand that rests.
/// </summary>
/// <remarks>To relax a figure: <c>RelaxedHands.AddTo(body)</c>, once the body is in the tree.</remarks>
public partial class RelaxedHands : SkeletonModifier3D
{
    // How far each finger's joints are bent, in radians, in the order of HandShape.Names; and how the thumb lies, in toward the palm.
    private static readonly float[][] Bends = [[0f, 0.2f, 0.3f], [0.3f, 0.35f, 0.2f], [0.4f, 0.45f, 0.25f], [0.48f, 0.5f, 0.3f], [0.55f, 0.5f, 0.3f]];
    private static readonly Quaternion Thumb = new(Vector3.Back, 0.3f);

    private HandShape[] hands = [];

    /// <summary>Puts the modifier on the body's skeleton, after its own.</summary>
    /// <exception cref="InvalidOperationException">The body is not in the tree yet, or lacks a finger; it is then left as it was.</exception>
    internal static void AddTo(PlaceholderBody body)
    {
        var skeleton = body.Skeleton ?? throw new InvalidOperationException("the body is not ready");
        skeleton.AddChild(new RelaxedHands { Name = "RelaxedHands", hands = [new HandShape(skeleton, "Right", body.Who.Measures), new HandShape(skeleton, "Left", body.Who.Measures)] });
    }

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton)
        {
            return;
        }

        foreach (var hand in hands)
        {
            hand.Bend(skeleton, Bends, Thumb, Quaternion.Identity);
        }
    }
}

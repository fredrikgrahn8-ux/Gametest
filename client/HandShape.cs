using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>
/// One hand of the placeholder's skeleton, as its bones are at rest: where the palm is and where each finger begins, and
/// how it closes on a form. By Godot's humanoid profile a hand's Y runs to the fingers and its Z out of the palm; its X
/// is at the thumb's side on the right hand and at the little finger's on the left. All that it needs of the skeleton is read when it
/// is made, so that how it closes can be worked out on any thread.
/// </summary>
internal sealed class HandShape
{
    /// <summary>The fingers, in the order in which their angles are given.</summary>
    public static readonly string[] Names = ["Thumb", "Index", "Middle", "Ring", "Little"];

    /// <summary>The thumb's place in <see cref="Names"/>.</summary>
    public const int Thumb = 0;

    /// <summary>The forefinger's.</summary>
    public const int Forefinger = 1;

    private static readonly float[] Open = [-0.15f, 0f, 0f];
    private static readonly float[] Limits = [1.55f, 1.75f, 1.1f];

    private readonly int[][] fingers = new int[Names.Length][];
    private readonly Quaternion[][] rests = new Quaternion[Names.Length][];
    private readonly Transform3D[] knuckles = new Transform3D[Names.Length];
    private readonly float[][] lengths = new float[Names.Length][];
    private readonly Num.Vector3[] along = new Num.Vector3[Names.Length];
    private readonly float thumbSide;

    // Where this body's skin is: the palm's, the third under the middle of the hand, and the fingers', from their bones.
    private BodyMeasures measures;

    public HandShape(Skeleton3D skeleton, string side, BodyMeasures measures)
    {
        this.measures = measures;
        thumbSide = side == "Left" ? -1 : 1;
        Shoulder = Bone(skeleton, $"{side}Shoulder");
        UpperArm = Bone(skeleton, $"{side}UpperArm");
        LowerArm = Bone(skeleton, $"{side}LowerArm");
        Hand = Bone(skeleton, $"{side}Hand");
        (UpperLength, ForeLength) = (skeleton.GetBoneRest(LowerArm).Origin.Length(), skeleton.GetBoneRest(Hand).Origin.Length());
        ShoulderAt = skeleton.GetBoneGlobalRest(Shoulder).Origin;
        FromShoulder = skeleton.GetBoneGlobalRest(UpperArm).Origin - ShoulderAt;
        for (var i = 0; i < Names.Length; i++)
        {
            string[] joints = i == Thumb ? ["Metacarpal", "Proximal", "Distal"] : ["Proximal", "Intermediate", "Distal"];
            fingers[i] = [.. joints.Select(joint => Bone(skeleton, $"{side}{Names[i]}{joint}"))];
            rests[i] = [.. fingers[i].Select(bone => skeleton.GetBoneRest(bone).Basis.GetRotationQuaternion())];
            knuckles[i] = skeleton.GetBoneRest(fingers[i][0]);
            if (i < measures.Spread.Count)
            {
                // About the way to the fingers: bent round something they then lie side by side with a little room.
                var spread = Mirrored(new Quaternion(Vector3.Up, Mathf.DegToRad(measures.Spread[i])));
                rests[i][0] = spread * rests[i][0];
                knuckles[i].Basis = new Basis(spread) * knuckles[i].Basis;
            }

            // The last bone ends at the leaf, which the profile has no name for.
            int[] ends = [fingers[i][1], fingers[i][2], skeleton.GetBoneChildren(fingers[i][2])[0]];
            lengths[i] = [.. ends.Select(end => skeleton.GetBoneRest(end).Origin.Length())];
            along[i] = Num.Vector3.Normalize(ToNum(knuckles[i].Basis * skeleton.GetBoneRest(ends[0]).Origin));
        }
    }

    /// <summary>Where this body's skin is, for this way to hold.</summary>
    public BodyMeasures Measures => measures;

    /// <summary>The same hand laid on a weapon in the usual way, or with the wrist further out.</summary>
    public HandShape In(bool turned)
    {
        if (!turned || measures.Turned is not { } other)
        {
            return this;
        }

        var hand = (HandShape)MemberwiseClone();
        hand.measures = measures with { RightHolds = other.RightHolds, TriggerFrom = other.TriggerFrom, TriggerTo = other.TriggerTo };
        return hand;
    }

    public int Shoulder { get; }

    public int UpperArm { get; }

    public int LowerArm { get; }

    public int Hand { get; }

    /// <summary>The upper arm's length, and the forearm's.</summary>
    public float UpperLength { get; }

    public float ForeLength { get; }

    /// <summary>From the shoulder's joint to the wrist with the arm straight.</summary>
    public float ArmLength => UpperLength + ForeLength;

    /// <summary>Where the shoulder's bone begins on the body at rest, and from there to the arm's joint.</summary>
    public Vector3 ShoulderAt { get; }

    public Vector3 FromShoulder { get; }

    private Num.Vector3 Palm => measures.Palm[2];

    /// <summary>The palm's middle, from the wrist in the hand's own directions.</summary>
    public Num.Vector3 PalmMiddle => Sided(thumbSide > 0 ? Palm + measures.RightHolds : Palm);

    /// <summary>Which way the thumb points when it is straight, in the hand's own directions for a right hand.</summary>
    public Vector3 ThumbAlong => ToGodot(Sided(along[Thumb]));

    /// <summary>
    /// The palm brought up to the form, with its middle on the line through the point: where the wrist then is. A form
    /// that is not there leaves the palm on the point itself.
    /// </summary>
    public Limb Settle(Num.Vector3 point, Num.Vector3 fingersTo, Num.Vector3 palmTo, IReadOnlyList<Num.Vector3> triangles)
    {
        const float back = 0.06f;
        // Near enough to touch; and then the hand is pressed on, for its flesh gives way.
        const float gap = 0.0005f;
        const float pressed = 0.006f;
        var hand = WeaponHold.Wrist(point - (back * Num.Vector3.Normalize(palmTo)), fingersTo, palmTo, PalmMiddle);
        var gone = triangles.Count == 0
            ? back
            : HandClosing.Approach([.. measures.Palm.Select(p => hand.Point(Sided(p + (measures.Glove * Num.Vector3.UnitZ))))], hand.Z, 2 * back, gap, triangles) + pressed;
        return hand with { At = hand.At + (gone * hand.Z) };
    }

    /// <summary>How each finger's joints are bent when the hand has closed on the triangles; the thumb's not at all.</summary>
    /// <param name="wrist">Where the hand is, in the form's coordinates.</param>
    /// <param name="triangles">What it closes on.</param>
    public float[][] Close(Limb wrist, IReadOnlyList<Num.Vector3> triangles) =>
        [.. Enumerable.Range(0, Names.Length).Select(i => i == Thumb ? [0, 0, 0] : CloseOne(i, wrist, triangles, Quaternion.Identity, Open, Limits))];

    /// <summary>The same of one finger alone, turned at its root in the hand's own directions for a right hand, from and to other angles.</summary>
    public float[] CloseOne(int finger, Limb wrist, IReadOnlyList<Num.Vector3> triangles, Quaternion turned, float[] open, float[] limits)
    {
        return HandClosing.Close(FingerOn(finger, wrist, turned), open, limits, triangles);
    }

    /// <summary>How far the skin of each of the finger's bones is from the form at its nearest, when it is bent like this; less than nothing within it.</summary>
    public float[] FromForm(
        int finger, Limb wrist, IReadOnlyList<Num.Vector3> triangles, Func<Num.Vector3, bool> within, Quaternion turned, float[] angles, int samples = 8)
    {
        var on = FingerOn(finger, wrist, turned);
        var joints = HandClosing.Joints(on, angles);
        return [.. Enumerable.Range(0, angles.Length).Select(bone => Enumerable.Range(1, samples).Min(i =>
        {
            var point = Num.Vector3.Lerp(joints[bone], joints[bone + 1], i / (float)samples);
            var away = HandClosing.Distance(point, triangles);
            return (within(point) ? -away : away) - on.Radius;
        }))];
    }

    /// <summary>Where the finger's knuckle, joints and tip are when it is bent like this.</summary>
    public Num.Vector3[] Joints(int finger, Limb wrist, Quaternion turned, float[] angles) => HandClosing.Joints(FingerOn(finger, wrist, turned), angles);

    private Finger FingerOn(int finger, Limb wrist, Quaternion turned)
    {
        var root = Mirrored(turned);
        // A finger's joints turn about their own X, which is the hand's for all but the thumb.
        var axis = ToNum(root * knuckles[finger].Basis.X);
        var straight = ToNum(root * ToGodot(along[finger]));
        return new Finger(
            wrist.Point(ToNum(knuckles[finger].Origin)), wrist.Turned(straight), wrist.Turned(axis), lengths[finger], measures.Fingers[finger] + measures.Glove);
    }

    /// <summary>Bends the skeleton's fingers, the thumb and the forefinger turned at their roots.</summary>
    public void Bend(Skeleton3D skeleton, IReadOnlyList<float[]> angles, Quaternion thumb, Quaternion forefinger)
    {
        for (var i = 0; i < Names.Length; i++)
        {
            BendOne(skeleton, i, angles[i], i switch { Thumb => thumb, Forefinger => forefinger, _ => Quaternion.Identity });
        }
    }

    /// <summary>Bends one of the skeleton's fingers, turned at its root.</summary>
    public void BendOne(Skeleton3D skeleton, int finger, ReadOnlySpan<float> angles, Quaternion root)
    {
        for (var joint = 0; joint < fingers[finger].Length; joint++)
        {
            var turned = rests[finger][joint] * new Quaternion(Vector3.Right, angles[joint]);
            skeleton.SetBonePoseRotation(fingers[finger][joint], joint == 0 ? Mirrored(root) * turned : turned);
        }
    }

    public static Num.Vector3 ToNum(Vector3 v) => new(v.X, v.Y, v.Z);

    public static Vector3 ToGodot(Num.Vector3 v) => new(v.X, v.Y, v.Z);

    private Num.Vector3 Sided(Num.Vector3 p) => p with { X = thumbSide * p.X };

    /// <summary>A turn of the right hand as the left does it, in a mirror across X.</summary>
    private Quaternion Mirrored(Quaternion q) => thumbSide > 0 ? q : new Quaternion(q.X, -q.Y, -q.Z, q.W);

    /// <summary>The number of a bone, which must be there.</summary>
    public static int Bone(Skeleton3D skeleton, string name) =>
        skeleton.FindBone(name) is >= 0 and var bone ? bone : throw new InvalidOperationException($"the skeleton has no bone {name}");
}

using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>How well one hand holds.</summary>
/// <param name="FromPointMm">From the palm's skin to the frozen point, in millimetres.</param>
/// <param name="ArmUsed">How much of the arm's length is used; 1 is a straight arm.</param>
/// <param name="WristDegrees">How far the hand is bent from the forearm.</param>
/// <param name="ElbowMm">Where the elbow is from the frozen point, in the carbine's own directions and in millimetres: see <see cref="Gametest.Generators.ArmJoints"/>.</param>
/// <param name="ShoulderMm">The same of the shoulder.</param>
internal readonly record struct HandHold(float FromPointMm, float ArmUsed, float WristDegrees, Num.Vector3 ElbowMm, Num.Vector3 ShoulderMm);

/// <summary>How well both hands hold the carbine.</summary>
/// <param name="Right">The right hand.</param>
/// <param name="Left">The left hand.</param>
/// <param name="EyeMm">Aiming, how far the eye is from the sight's line, in millimetres: what the cheek on the stock takes, and what is left.</param>
/// <param name="SettledMm">How far the carbine was moved in the shoulder for the eye.</param>
/// <param name="HeadDegrees">How far the head is from upright and straight ahead.</param>
/// <param name="BehindSightMm">How far behind the sight's rear end the eye is.</param>
internal readonly record struct WeaponHeld(HandHold Right, HandHold Left, float EyeMm, float SettledMm, float HeadDegrees, float BehindSightMm);

/// <summary>
/// Puts a carbine in the hands of the placeholder's body, as two skeleton modifiers round Godot's <see cref="TwoBoneIK3D"/>,
/// after the body's own.
/// <para>
/// The first (<see cref="lead"/> null) runs on the animated pose with the feet on the ground: it turns the spine, the
/// shoulders, the neck and the head as the pose asks, puts the carbine where the pose has it against the chest, and each
/// arm's target at the wrist of a hand whose palm lies on the frozen point. The IK bends the arms. The second turns the
/// hands to the carbine, shares the arm's twist over its joints (<see cref="ArmTwist"/>), and bends the fingers, which have been closed on
/// the form itself once for each carbine.
/// </para>
/// <para>
/// So the carbine is never moved to the hands: a pose places it, and the hands follow it, whatever its measures are.
/// Only when aiming it moves a little in the shoulder, so that the sight's line meets the eye.
/// </para>
/// </summary>
public partial class WeaponHands : SkeletonModifier3D
{
    // How long it takes to go from one pose to another.
    private const double ChangeSeconds = 0.45;

    // How far the carbine may move in the shoulder for the sight to come to the eye.
    private const float SettleMetres = 0.025f;

    // The body as so many rods between two bones, each so thick, for what is not to be within it: see RoomRound.
    private static readonly (string From, string To, float Metres)[] Rods =
    [
        ("Hips", "UpperChest", 0.17f), ("UpperChest", "Neck", 0.16f), ("Neck", "Head", 0.09f), ("RightUpperArm", "RightLowerArm", 0.08f),
        ("RightLowerArm", "RightHand", 0.06f), ("LeftUpperArm", "LeftLowerArm", 0.08f), ("LeftLowerArm", "LeftHand", 0.06f),
        ("RightUpperLeg", "RightLowerLeg", 0.11f), ("RightLowerLeg", "RightFoot", 0.08f), ("LeftUpperLeg", "LeftLowerLeg", 0.11f), ("LeftLowerLeg", "LeftFoot", 0.08f),
    ];

    // The carbine is one more, from its butt to its muzzle.
    private const float CarbineMetres = 0.03f;

    // The head is a ball, so far from its joint.
    private static readonly Vector3 HeadMiddle = new(0, 0.1f, 0.02f);
    private const float HeadMetres = 0.13f;

    private static readonly string[] SpineNames = ["Spine", "Chest", "UpperChest"];

    private readonly List<(Vector3 From, Vector3 To, float Metres)> rods = [];
    private (int From, int To, float Metres)[] rodBones = [];
    private WeaponHands? lead;
    private PlaceholderBody body = null!;
    private Node3D weapon = null!;
    private HandShape right = null!;
    private HandShape left = null!;
    private TwoBoneIK3D arms = null!;
    private WeaponHands fingers = null!;
    private Node3D[] targets = [];
    private Node3D[] poles = [];
    private int[] spine = [];
    private int neck;
    private int head;

    private BodyAtRest rest;
    private HeldForm? carbine;
    private CarbineHold? hold;
    private CancellationTokenSource? closing;

    private WeaponStance from;
    private WeaponStance now;
    private HoldPose pose = HoldPose.AtRest;
    private double changed = 1;
    private Transform3D weaponNow = Transform3D.Identity;
    private float eyeMiss;
    private float settled;
    private float behindSight;
    private readonly HeadAlongSight headAlong = new();

    /// <summary>How the figure holds the carbine; another is gone to over a moment.</summary>
    internal HoldPose Pose
    {
        get => pose;
        set
        {
            if (value != pose)
            {
                pose = value;
                from = now;
                changed = 0;
            }
        }
    }

    /// <summary>Which of the body's ways of letting the weapon down this one has.</summary>
    internal int Way { get; set; }

    /// <summary>How much the figure walks, 0 to 1: its feet then point where it goes.</summary>
    internal float Walking { get; set; }

    /// <summary>What a person's bearing adds to the pose: how far the back leans more forward and to the right, the head's turn to the left and up, and how far the shoulders are drawn up; in degrees. Nothing for today's figure.</summary>
    internal (float Lean, float Right, float Left, float Up, float Shrug) Bearing { get; set; }

    /// <summary>
    /// What of <see cref="Bearing"/>'s lean is into a start, out of a stop or to a new side, forward and to the right, in degrees: a weapon that is ready goes with it as the chest does. One that stayed level while the chest tipped came up to 13 mm into the plates of a suit.
    /// </summary>
    internal (float Ahead, float Right) LeansInto { get; set; }

    /// <summary>
    /// How far whoever aims has the barrel raised, in degrees; less than nought is down. The upper body turns as one from the hips, about its own right: the butt stays in the shoulder, the cheek on the stock and the eye behind the sight, as they are on the level.
    /// A weapon that was turned alone, about its butt, came up to 20 mm into the plates of a suit, and downhill 175 into those on the head.
    /// </summary>
    internal float Raised { get; set; }

    /// <summary>How far the carbine is on the way to hanging on the back, from 0 in the hands to 1. Whoever changes it lets the arms go as well, with the modifiers' own influence, and calls <see cref="Sling"/>.</summary>
    internal float Slung { get; set; }

    /// <summary>How far out from the chest's joint what is on the back reaches: the carbine hangs outside it.</summary>
    internal float BackMetres { get; set; } = 0.105f;

    /// <summary>Lets this carbine's hold on the arms, the back and the head be so strong, 0 to 1.</summary>
    internal void HoldOn(float strength)
    {
        if (Math.Abs(strength - Influence) > 1e-4f)
        {
            Influence = arms.Influence = fingers.Influence = strength;
        }
    }

    /// <summary>The carbine has been let go of: from where it was, to where it lies in the world, and how much of the way it has gone. Null while somebody has it.</summary>
    internal (Transform3D From, Transform3D To, float Part)? Dropped { get; set; }

    /// <summary>Where the carbine was last put, in the world.</summary>
    internal Transform3D At => weapon.GlobalTransform;

    // A weapon is no longer in the hands when it is half on the back, or a part of the way to the ground: whoever is hit as he fires has still fired.
    private bool IsInHand => hold is not null && Slung < 0.5f && Dropped is not { Part: > 0.1f };

    /// <summary>Where the muzzle is, in the world, however the carbine is held; null while there is none in the hands.</summary>
    internal Vector3? MuzzleNow => !IsInHand || carbine is null || GetSkeleton() is not { } skeleton ? null
        : (Slung > 0 || Dropped is not null ? weapon.GlobalTransform : skeleton.GlobalTransform * weaponNow) * new Vector3(carbine.Muzzle, 0, 0);

    /// <summary>Which way the barrel points, in the world; null while there is none in the hands.</summary>
    internal Vector3? BarrelNow => !IsInHand || GetSkeleton() is not { } skeleton ? null
        : (Slung > 0 || Dropped is not null ? weapon.GlobalTransform : skeleton.GlobalTransform * weaponNow).Basis.X.Normalized();

    /// <summary>What hands need to know of the carbine; null before one is taken.</summary>
    internal HeldForm? Taken => carbine;

    /// <summary>Hangs the carbine on the back, as far as <see cref="Slung"/> says, once all else has moved the bones.</summary>
    internal void Sling(Skeleton3D skeleton)
    {
        if (Dropped is { } fell)
        {
            weapon.GlobalTransform = fell.From.InterpolateWith(fell.To, fell.Part);
            return;
        }

        if (Slung <= 0 || carbine is null)
        {
            return;
        }

        // Along the back with the muzzle down to the left, the sights to the side; and on the way there it goes round the right shoulder.
        var ahead = new Vector3(0.36f, -0.93f, 0).Normalized();
        var hangs = new Basis(ahead, Vector3.Back.Cross(ahead), Vector3.Back);
        var middle = hangs * new Vector3((carbine.Butt.X + carbine.Muzzle) / 2, 0.02f, 0);
        var back = skeleton.GetBoneGlobalPose(spine[^1]) * new Transform3D(hangs, new Vector3(0, -0.02f, -BackMetres) - middle);
        var part = Mathf.SmoothStep(0, 1, Slung);
        var held = new Transform3D(weaponNow.Basis.Orthonormalized(), weaponNow.Origin);
        var way = held.InterpolateWith(back, part);
        way.Origin += Mathf.Sin(Mathf.Pi * part) * new Vector3(-0.3f, 0.12f, 0);
        weapon.GlobalTransform = skeleton.GlobalTransform * way;
    }

    /// <summary>
    /// Puts the modifiers on the body's skeleton; the carbine is a child of <paramref name="weapon"/>, which is moved. The butt is held as much farther out as <paramref name="room"/> says for what the body has on, and
    /// the hands, the elbows and the head go with it.
    /// </summary>
    internal static WeaponHands AddTo(PlaceholderBody body, Node3D weapon, StockRoom room = default)
    {
        var skeleton = body.Skeleton ?? throw new InvalidOperationException("the body is not ready");
        // The bones first: where one is not there, no node has been made.
        int Bone(string name) => HandShape.Bone(skeleton, name);
        var (right, left) = (new HandShape(skeleton, "Right", body.Who.Measures), new HandShape(skeleton, "Left", body.Who.Measures));
        var (rest, neck, head) = (BodyAtRest.Of(skeleton, body.Who.Measures) with { Room = room }, Bone("Neck"), Bone("Head"));
        int[] spine = [.. SpineNames.Select(Bone)];
        (int, int, float)[] rodBones = [.. Rods.Select(rod => (Bone(rod.From), Bone(rod.To), rod.Metres))];
        var hands = new WeaponHands
        {
            Name = "WeaponHands", body = body, weapon = weapon, right = right, left = left, rest = rest, spine = spine, neck = neck, head = head, rodBones = rodBones, Active = false,
        };
        hands.arms = new TwoBoneIK3D { Name = "Arms", Active = false };
        skeleton.AddChild(hands);
        skeleton.AddChild(hands.arms);
        skeleton.AddChild(hands.fingers = new WeaponHands { Name = "WeaponFingers", lead = hands, Active = false });
        hands.arms.SettingCount = 2;
        hands.targets = [new Node3D { Name = "RightWrist" }, new Node3D { Name = "LeftWrist" }];
        hands.poles = [new Node3D { Name = "RightElbowPole" }, new Node3D { Name = "LeftElbowPole" }];
        for (var i = 0; i < 2; i++)
        {
            skeleton.AddChild(hands.targets[i]);
            skeleton.AddChild(hands.poles[i]);
            var side = i == 0 ? "Right" : "Left";
            hands.arms.SetRootBoneName(i, $"{side}UpperArm");
            hands.arms.SetMiddleBoneName(i, $"{side}LowerArm");
            hands.arms.SetEndBoneName(i, $"{side}Hand");
            hands.arms.SetTargetNode(i, hands.arms.GetPathTo(hands.targets[i]));
            hands.arms.SetPoleNode(i, hands.arms.GetPathTo(hands.poles[i]));
            // The elbow's point is at the lower arm's -z in this skeleton.
            hands.arms.SetPoleDirection(i, SecondaryDirection.MinusZ);
        }

        // The eyes look from where the head then is.
        body.Face?.GoLast();
        return hands;
    }

    /// <summary>
    /// Takes this carbine in the hands. It is held at once as the one before was, and the hands have closed on it when the task is done: that is
    /// worked out beside, so that the picture goes on, and is given up when another is taken meanwhile. The first is not held before then.
    /// </summary>
    /// <param name="taken">The carbine.</param>
    /// <param name="shared">Its name, where many with the same body take the same: the hold is then worked out once for all of them.</param>
    internal async Task Take(HeldForm taken, string? shared = null)
    {
        GiveUp();
        closing = new CancellationTokenSource();
        var unwanted = closing.Token;
        carbine = taken;
        hold = hold is null ? null : new CarbineHold(hold, taken);
        CarbineHold closed;
        try
        {
            closed = await (shared is null ? Task.Run(() => new CarbineHold(rest, right, left, taken, unwanted), unwanted) : Shared(shared, taken));
        }
        catch (Exception) when (unwanted.IsCancellationRequested)
        {
            // Given up, in whatever words.
            return;
        }

        if (unwanted.IsCancellationRequested || !IsInstanceValid(this))
        {
            return;
        }

        if (hold is null)
        {
            now = from = closed[pose, Way];
            changed = 1;
        }

        hold = closed;
        foreach (var modifier in GetSkeleton().GetChildren().OfType<SkeletonModifier3D>().Where(m => m is WeaponHands || m == arms))
        {
            modifier.Active = true;
        }
    }

    // For every body, what is worn under the butt, and carbine that many have; what one no longer wants the next does.
    private static readonly Dictionary<(string Who, StockRoom Room, string Carbine), Task<CarbineHold>> holds = [];

    private Task<CarbineHold> Shared(string name, HeldForm taken)
    {
        if (!holds.TryGetValue((body.Who.Word, rest.Room, name), out var known))
        {
            holds[(body.Who.Word, rest.Room, name)] = known = WorkOut(name, taken);
        }

        return known;
    }

    /// <summary>What fails is not kept: the next who takes one like it tries again, and each tells of it.</summary>
    private async Task<CarbineHold> WorkOut(string name, HeldForm taken)
    {
        try
        {
            return await Task.Run(() => new CarbineHold(rest, right, left, taken, CancellationToken.None), CancellationToken.None);
        }
        catch
        {
            holds.Remove((body.Who.Word, rest.Room, name));
            throw;
        }
    }

    public override void _ExitTree() => GiveUp();

    /// <summary>What is still worked out is no longer wanted. It goes on asking its token, which says so also when the source is gone.</summary>
    private void GiveUp()
    {
        closing?.Cancel();
        closing?.Dispose();
        closing = null;
    }

    /// <summary>Shows the pose at once, without the way there.</summary>
    internal void Hurry() => changed = 1;

    /// <summary>Whether <see cref="Held"/> is kept up to date, which only the album asks for.</summary>
    internal bool Watched { get; set; }

    /// <summary>How far the carbine is at the eye, as last drawn, from 0 to 1: <see cref="Pose"/> is what is asked for, and this what has come of it.</summary>
    internal float Sighted => now.Sighted;

    /// <summary>How well the carbine is held, as last drawn. The eye, the settling and how far behind the sight it is are 0 while the carbine is not on its way to the eye or from it.</summary>
    internal WeaponHeld Held { get; private set; }

    /// <summary>Where the head and the two hands were last drawn, in the world: the skeleton itself has its animated pose back by then.</summary>
    internal (Transform3D Head, Vector3 Right, Vector3 Left) Drawn { get; private set; }

    /// <summary>The carbine in the hands, and how the fingers lie on it.</summary>
    internal CarbineHold? Hold => hold;

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton)
        {
            return;
        }

        if (lead is null)
        {
            Pass(delta);
            Stand(skeleton, delta);
        }
        else
        {
            lead.TurnHands(skeleton);
        }
    }

    /// <summary>Goes on toward the pose asked for.</summary>
    private void Pass(double delta)
    {
        changed = Math.Min(changed + (delta / ChangeSeconds), 1);
        var (to, part) = (hold![pose, Way], (float)Mathf.SmoothStep(0, 1, changed));
        now = WeaponStance.Between(from, to, part);
        now = now with { WeaponAt = now.WeaponAt + (Mathf.Sin(Mathf.Pi * part) * hold.OnTheWay(from, to)) };
        if (body.Face is { } face)
        {
            face.Aims = now.Sighted > 0.5f;
        }

        body.ChestTurned = -Mathf.RadToDeg(now.Turned.GetEuler().Y) * Influence;

        // When the feet stand to the right of the aim, the whole body does; the carbine still points where the figure faces.
        body.Rotation = new Vector3(0, -FeetTurnNow, 0);
    }

    private float FeetTurnNow => now.FeetTurn * (1 - Walking);

    /// <summary>The first pass: the upper body, the carbine, and where the arms go.</summary>
    private void Stand(Skeleton3D skeleton, double seconds)
    {
        // From the aim's directions to the skeleton's, whose feet stand turned.
        var aim = new Quaternion(Vector3.Up, FeetTurnNow);
        var wanted = (aim * now.Chest).Normalized();
        var leans = aim * now.Lean * aim.Inverse();
        if (Bearing.Lean != 0 || Bearing.Right != 0)
        {
            // The body faces +z: a turn about it, seen from behind, goes to the right.
            leans = (new Quaternion(Vector3.Back, Mathf.DegToRad(Bearing.Right)) * new Quaternion(Vector3.Right, Mathf.DegToRad(Bearing.Lean)) * leans).Normalized();
        }

        // The skeleton faces +z: a turn about its x goes down.
        var raised = new Quaternion(aim * Vector3.Right, -Mathf.DegToRad(Raised * now.Sighted));
        leans = (raised * leans).Normalized();

        var turned = (aim * now.Turned).Normalized();
        // A turn that is made of so many has to be made one of length 1 again: once in some million pictures it is not near enough, and the engine then refuses it and draws that picture without the hands on the weapon.
        var chest = Quaternion.Identity;
        for (var i = 0; i < spine.Length; i++)
        {
            // The spine's bones are not turned at rest. The lowest, at the hip, takes all of the lean, so that the back is straight; each turns a
            // part more to the side than the one under it.
            var animated = skeleton.GetBoneGlobalPose(spine[i]).Basis.GetRotationQuaternion();
            if (body.Turned is { Active: true } legs)
            {
                // The hips are turned to where one goes, and the back is on the way from there to the aim: the turn is carried up by each joint, up to what the chest follows, and is not the movement's own.
                var left = new Quaternion(Vector3.Up, legs.Left(i, spine.Length));
                chest = (leans * left * Quaternion.Identity.Slerp(turned, (i + 1f) / spine.Length) * Quaternion.Identity.Slerp((left.Inverse() * animated).Normalized(), now.Lively)).Normalized();
                Turn(skeleton, spine[i], chest);
                continue;
            }

            chest = (leans * Quaternion.Identity.Slerp(turned, (i + 1f) / spine.Length) * Quaternion.Identity.Slerp(animated.Normalized(), now.Lively)).Normalized();
            Turn(skeleton, spine[i], chest);
        }

        var chestAt = skeleton.GetBoneGlobalPose(spine[^1]).Origin;
        // How the weapon goes with the upper body. Let down it hangs from the chest and goes with it, also when that follows the legs, and so do the elbows. Ready it is in the shoulder and points where the figure faces: it hangs by a tenth, which is
        // not turned with the legs, and goes for the rest with the lean into a start or a stop alone. At the eye it goes with neither, for it points at the mark: only up and down, as the whole upper body does.
        var share = body.Turned is { Active: true } follow ? new Quaternion(Vector3.Up, follow.Chest) : Quaternion.Identity;
        var carried = (raised * Quaternion.Identity.Slerp(share, Math.Clamp((now.Hangs - 0.1f) / 0.9f, 0, 1))).Normalized();
        var follows = Quaternion.Identity.Slerp((chest * (share * wanted).Inverse()).Normalized(), now.Hangs) * carried;
        var into = new Quaternion(Vector3.Back, Mathf.DegToRad(LeansInto.Right)) * new Quaternion(Vector3.Right, Mathf.DegToRad(LeansInto.Ahead));
        var goes = Quaternion.Identity.Slerp(into, (1 - now.Hangs) * (1 - now.Sighted)) * follows.Normalized().Slerp(raised, now.Sighted);
        weaponNow = new Transform3D(new Basis(goes * aim * now.Weapon), chestAt + (chest * now.WeaponAt));
        PlaceHead(skeleton, (raised * aim).Normalized(), seconds);
        weapon.GlobalTransform = skeleton.GlobalTransform * weaponNow;

        var (rightUp, leftUp) = Bearing.Shrug > 0 ? (new Quaternion(Vector3.Forward, Mathf.DegToRad(Bearing.Shrug)), new Quaternion(Vector3.Back, Mathf.DegToRad(Bearing.Shrug))) : (Quaternion.Identity, Quaternion.Identity);
        Turn(skeleton, right.Shoulder, chest * now.RightShoulder * rightUp * Rest(skeleton, right.Shoulder));
        Turn(skeleton, left.Shoulder, chest * now.LeftShoulder * leftUp * Rest(skeleton, left.Shoulder));
        PlaceArm(skeleton, 0, right, hold!.RightWrist, carried * aim * now.RightElbow);
        PlaceArm(skeleton, 1, left, hold.LeftWrist, carried * aim * now.LeftElbow);
    }

    private void PlaceArm(Skeleton3D skeleton, int which, HandShape arm, Limb wrist, Vector3 elbow)
    {
        var shoulder = skeleton.GetBoneGlobalPose(arm.UpperArm).Origin;
        var target = weaponNow * HandShape.ToGodot(wrist.At);
        targets[which].Position = target;
        poles[which].Position = shoulder.Lerp(target, 0.5f) + elbow.Normalized();
    }

    /// <summary>The head looks where the carbine is to point; aiming, it comes down to the sight with the neck.</summary>
    private void PlaceHead(Skeleton3D skeleton, Quaternion aim, double seconds)
    {
        var looks = aim * now.Head;
        if (Bearing.Left != 0 || Bearing.Up != 0)
        {
            var free = 1 - now.Sighted;
            looks = new Quaternion(Vector3.Up, Mathf.DegToRad(Bearing.Left * free)) * looks * new Quaternion(Vector3.Right, -Mathf.DegToRad(Bearing.Up * free));
            looks = looks.Normalized();
        }

        var root = skeleton.GetBoneGlobalPose(neck).Origin;
        var upright = skeleton.GetBoneRest(head).Origin;

        // Without the sight the neck goes half as far as the head.
        var chest = skeleton.GetBoneGlobalPose(spine[^1]).Basis.GetRotationQuaternion();
        var bent = chest.Slerp(looks, 0.5f);
        var at = root + (bent * upright);
        var eye = looks * hold!.RightEye;
        if (now.Sighted > 0)
        {
            var line = weaponNow * hold!.EyeAt;
            var ahead = weaponNow.Basis.X;
            var asked = WeaponHold.HeadBehindSight(
                HandShape.ToNum(root), upright.Length(), upright.Length() * hold.NeckStretch, HandShape.ToNum(line), HandShape.ToNum(ahead), HandShape.ToNum(eye));
            var sighted = HandShape.ToGodot(headAlong.Go(asked, HandShape.ToNum(line - eye), HandShape.ToNum(ahead), seconds));
            at = at.Lerp(sighted, now.Sighted);
            var off = at + eye - line;
            var beside = off - (off.Dot(ahead) * ahead);
            // What is left, because the figure breathes and no two carbines are alike, the carbine moves in the shoulder.
            var moved = beside.LimitLength(SettleMetres) * now.Sighted;
            weaponNow.Origin += moved;
            var fromSight = at + eye - (weaponNow * hold.BehindSight);
            eyeMiss = (fromSight - (fromSight.Dot(ahead) * ahead)).Length();
            settled = moved.Length();
            behindSight = hold.EyeRelief - fromSight.Dot(ahead);
        }
        else
        {
            headAlong.LetGo();
            (eyeMiss, settled, behindSight) = (0, 0, 0);
        }

        // The neck is turned the shortest way onto the head's place, and drawn out to it.
        var toward = at - root;
        var onto = new Quaternion((bent * upright).Normalized(), toward.Normalized()) * bent;
        Turn(skeleton, neck, onto);
        skeleton.SetBonePosePosition(head, onto.Inverse() * toward);
        Turn(skeleton, head, looks);
        if (now.Sighted > 0 && (body.Throat.Collar >= 0 || body.Throat.Gaiter >= 0))
        {
            BendThroat(skeleton);
        }
    }

    /// <summary>A stiff collar and the gaiter in it go with the neck as they are; the nearer the sight is to the eye, the more they stand on the chest instead, pushed along by the head.</summary>
    private void BendThroat(Skeleton3D skeleton)
    {
        var chest = skeleton.GetBoneGlobalPose(spine[^1]) * skeleton.GetBoneGlobalRest(spine[^1]).AffineInverse();
        var bent = skeleton.GetBoneGlobalPose(neck);
        // As the chest sees it: how far the head has gone, and how the neck is turned.
        var gone = (chest.AffineInverse() * skeleton.GetBoneGlobalPose(head).Origin) - skeleton.GetBoneGlobalRest(head).Origin;
        var turned = (chest.AffineInverse() * bent * skeleton.GetBoneGlobalRest(neck).AffineInverse()).Basis.Orthonormalized().GetRotationQuaternion();
        Bend(body.Throat.Collar, HandShape.ToGodot(CollarBend.Moves(HandShape.ToNum(gone))), 0);
        Bend(body.Throat.Gaiter, CollarBend.GaiterFollows * gone, CollarBend.GaiterTurns);

        void Bend(int bone, Vector3 moves, float turns)
        {
            if (bone < 0)
            {
                return;
            }

            // The bone begins where the neck does, and is turned there.
            var rest = skeleton.GetBoneGlobalRest(bone);
            var pushed = chest * new Transform3D(new Basis(Quaternion.Identity.Slerp(turned, turns)) * rest.Basis, rest.Origin + moves);
            var stands = bent.AffineInverse() * (bent * skeleton.GetBoneRest(bone)).InterpolateWith(pushed, now.Sighted);
            skeleton.SetBonePosePosition(bone, stands.Origin);
            skeleton.SetBonePoseRotation(bone, stands.Basis.Orthonormalized().GetRotationQuaternion());
        }
    }

    /// <summary>The second pass: the hands' turn on the arms that the IK has bent, and the fingers.</summary>
    private void TurnHands(Skeleton3D skeleton)
    {
        TurnHand(skeleton, right, hold!.RightWrist);
        TurnHand(skeleton, left, hold.LeftWrist);
        hold.Bend(skeleton, now.Trigger);
        rods.Clear();
        foreach (var (one, other, metres) in rodBones)
        {
            rods.Add((skeleton.GetBoneGlobalPose(one).Origin, skeleton.GetBoneGlobalPose(other).Origin, metres));
        }

        var middle = skeleton.GetBoneGlobalPose(head) * HeadMiddle;
        rods.Add((middle, middle, HeadMetres));
        rods.Add((weaponNow * new Vector3(carbine!.Butt.X, 0, 0), weaponNow * new Vector3(carbine.Muzzle, 0, 0), CarbineMetres));
        var world = skeleton.GlobalTransform;
        Drawn = (
            world * skeleton.GetBoneGlobalPose(head), world * (skeleton.GetBoneGlobalPose(right.Hand) * HandShape.ToGodot(hold.Right.PalmMiddle)), world * (skeleton.GetBoneGlobalPose(left.Hand) * HandShape.ToGodot(left.PalmMiddle)));
        // The skeleton itself has its animated pose back when the frame is drawn, so who wants to know is told here.
        if (Watched)
        {
            Held = new WeaponHeld(
                HowHeld(skeleton, hold.Right, hold.Points.Right), HowHeld(skeleton, left, hold.Points.Left), eyeMiss * 1000, settled * 1000, Mathf.RadToDeg(now.Head.AngleTo(Quaternion.Identity)), behindSight * 1000);
        }
    }

    /// <summary>How far a point in the world is from the body's skin and the carbine, as last drawn and roughly; less than nothing within it.</summary>
    internal float RoomRound(Vector3 point)
    {
        var at = GetSkeleton().GlobalTransform.AffineInverse() * point;
        return rods.Count == 0
            ? float.PositiveInfinity
            : rods.Min(rod => Geometry3D.GetClosestPointToSegment(at, rod.From, rod.To).DistanceTo(at) - rod.Metres);
    }

    private HandHold HowHeld(Skeleton3D skeleton, HandShape arm, Num.Vector3 point)
    {
        var hand = skeleton.GetBoneGlobalPose(arm.Hand);
        var palm = weaponNow.AffineInverse() * (hand * HandShape.ToGodot(arm.PalmMiddle));
        Num.Vector3 From(int bone) => (HandShape.ToNum(weaponNow.AffineInverse() * skeleton.GetBoneGlobalPose(bone).Origin) - point) * 1000;
        return new HandHold(
            palm.DistanceTo(HandShape.ToGodot(point)) * 1000,
            skeleton.GetBoneGlobalPose(arm.UpperArm).Origin.DistanceTo(hand.Origin) / arm.ArmLength,
            Mathf.RadToDeg(skeleton.GetBoneGlobalPose(arm.LowerArm).Basis.Y.AngleTo(hand.Basis.Y)),
            From(arm.LowerArm), From(arm.UpperArm));
    }

    private void TurnHand(Skeleton3D skeleton, HandShape arm, Limb wrist)
    {
        var wanted = (weaponNow.Basis * new Basis(HandShape.ToGodot(wrist.X), HandShape.ToGodot(wrist.Y), HandShape.ToGodot(wrist.Z)))
            .Orthonormalized().GetRotationQuaternion();
        SetHand(skeleton, arm, wanted);
    }

    /// <summary>Turns a hand on the arm that the IK has bent, and shares the twist of it over the arm's joints.</summary>
    internal static void SetHand(Skeleton3D skeleton, HandShape arm, Quaternion wanted)
    {
        var at = skeleton.GetBoneGlobalPose(arm.Hand).Origin;
        var (shoulder, upper, forearm) = (Global(skeleton, arm.Shoulder), Global(skeleton, arm.UpperArm), Global(skeleton, arm.LowerArm));

        // The IK has bent the arm and left the upper arm all the twist that its elbow asks for, which wrings the shoulder.
        var (rolled, carried) = ArmTwist.Share(
            Twist(skeleton, arm.UpperArm, shoulder, upper), Twist(skeleton, arm.LowerArm, upper, forearm), Twist(skeleton, arm.Hand, forearm, wanted));
        Turn(skeleton, arm.UpperArm, upper * new Quaternion(Vector3.Up, rolled));
        Turn(skeleton, arm.LowerArm, forearm * new Quaternion(Vector3.Up, carried));
        Turn(skeleton, arm.Hand, wanted);
        // The wrist is a little beside the forearm's axis, and stays where the IK put it.
        skeleton.SetBonePosePosition(arm.Hand, skeleton.GetBoneGlobalPose(arm.LowerArm).AffineInverse() * at);
    }

    /// <summary>How far a bone that stands like this is turned about its own length from its rest on the bone before it.</summary>
    private static float Twist(Skeleton3D skeleton, int bone, Quaternion before, Quaternion stands)
    {
        var turned = skeleton.GetBoneRest(bone).Basis.GetRotationQuaternion().Inverse() * before.Inverse() * stands;
        return ArmTwist.Of(new Num.Quaternion(turned.X, turned.Y, turned.Z, turned.W));
    }

    internal static Quaternion Global(Skeleton3D skeleton, int bone) => skeleton.GetBoneGlobalPose(bone).Basis.Orthonormalized().GetRotationQuaternion();

    /// <summary>Turns a bone so that it stands like this in the skeleton's space.</summary>
    internal static void Turn(Skeleton3D skeleton, int bone, Quaternion turned)
    {
        var parent = Global(skeleton, skeleton.GetBoneParent(bone));
        skeleton.SetBonePoseRotation(bone, (parent.Inverse() * turned).Normalized());
    }

    internal static Quaternion Rest(Skeleton3D skeleton, int bone) => skeleton.GetBoneGlobalRest(bone).Basis.Orthonormalized().GetRotationQuaternion();
}

using System.Globalization;
using Gametest.Generators;
using Godot;

namespace Gametest.Client;

// The pistol on a body, for the pictures alone: nobody has one in the match, and how it is drawn and carried there is not made here.
internal sealed partial class LandAlbum
{
    // Where the middle of the sheath's inner side is from the hip's joint: so far down the thigh and out from its middle; and how much the mouth points ahead of straight up, in radians.
    private const float SheathDown = 0.165f;
    private const float SheathOut = 0.155f;
    private const float SheathLeans = 0.12f;

    // The row: the carbine over the pistols, in metres over the ground, and so far between those.
    private const float CarbineHigh = 1.47f;
    private const float PistolsHigh = 1.17f;
    private const float Between = 0.31f;

    private readonly List<Node> sidearms = [];
    private PersonArmoury? sidearmForms;
    private ImageTexture3D? sidearmChance;
    private ThingSurfaces? sheath;
    private ThingSurfaces? beltStrap;

    /// <summary>The pistol where a line of the list has it; what the line before had is taken away.</summary>
    private async Task PutSidearm(SceneTree tree, string[]? asked)
    {
        foreach (var gone in sidearms.Where(IsInstanceValid))
        {
            gone.Free();
        }

        sidearms.Clear();
        if (asked is null)
        {
            return;
        }

        sidearmForms ??= new PersonArmoury();
        var name = asked.ElementAtOrDefault(1) ?? "pistol";
        switch (asked[0])
        {
            case "row":
                await PutRow([.. asked.Skip(1).Where(w => w != "plain").Select(w => (float)Number(w))], asked.Contains("plain"));
                break;
            case "sheathed":
                await PutAtThigh(Skeleton(), name);
                break;
            case "held":
                await PutInHand(Skeleton(), name);
                break;
            default:
                throw new FormatException($"'{asked[0]}' is no place for the pistol");
        }

        for (var frame = 0; frame < FramesToSettle; frame++)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        Skeleton3D Skeleton() => people[0].Person?.Body.Skeleton ?? throw new InvalidOperationException("nobody is there to have the pistol");
    }

    private void DropSidearms()
    {
        sheath?.Dispose();
        beltStrap?.Dispose();
        sidearmForms?.Dispose();
        sidearmChance?.Dispose();
    }

    /// <summary>The standard carbine and under it the pistols, seen from their right side by whoever looks the player in the face.</summary>
    private async Task PutRow(float[] turned, bool isPlain)
    {
        var (yaw, tilt) = (turned.ElementAtOrDefault(0), turned.ElementAtOrDefault(1));
        var own = people[0].GlobalTransform;
        var turn = own.Basis * new Basis(Vector3.Right, Mathf.DegToRad(-tilt)) * new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * new Basis(Vector3.Left, Vector3.Up, Vector3.Forward);
        var pistols = CarbineLibrary.DraftExamples.Select(e => e.Name).ToArray();
        // Each turns about its own middle, which is so far ahead of its origin.
        await Put("standard", new Vector3(0, CarbineHigh, 0), 0.12f);
        foreach (var (place, name) in pistols.Index())
        {
            await Put(name, new Vector3(-Between * (place - ((pistols.Length - 1) / 2f)), PistolsHigh, 0), 0.1f);
        }

        async Task Put(string name, Vector3 at, float middle)
        {
            var node = new Node3D { Transform = new Transform3D(turn, own.Origin + (own.Basis * at) - (turn * new Vector3(middle, 0, 0))) };
            AddChild(node);
            sidearms.Add(node);
            await sidearmForms!.Put(name, node, 1);
            foreach (var part in node.GetChildren().OfType<GeometryInstance3D>().Where(_ => isPlain))
            {
                part.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.5f, 0.5f), Roughness = 0.8f };
            }
        }
    }

    /// <summary>In its sheath at the right thigh: the muzzle down and the grip behind, and the mouth a little ahead, so that the grip is raised to the hand; its right side is out from the leg. The strap to the belt goes with the hips, and all else with the thigh.</summary>
    private async Task PutAtThigh(Skeleton3D skeleton, string name)
    {
        sidearmChance ??= WornSurfaces.NewChance();
        var form = Form(name);
        sheath ??= new ThingSurfaces(await Task.Run(() => new ThingForm([.. form.Sheath.Where(b => b.Name != SidearmForm.BeltStrap)], form.WearPlaces, [])), sidearmChance);
        beltStrap ??= new ThingSurfaces(await Task.Run(() => new ThingForm([.. form.Sheath.Where(b => b.Name == SidearmForm.BeltStrap)], [], [])), sidearmChance);
        var bone = HandShape.Bone(skeleton, "RightUpperLeg");
        var hip = skeleton.GetBoneGlobalRest(bone);
        var down = (skeleton.GetBoneGlobalRest(HandShape.Bone(skeleton, "RightLowerLeg")).Origin - hip.Origin).Normalized();
        // The body's right is its skeleton's -x.
        var outward = Vector3.Left.Slide(down).Normalized();
        var muzzle = down.Rotated(outward, -SheathLeans);
        var lies = new Basis(muzzle, outward.Cross(muzzle), outward);
        var hangs = hip.Origin + (SheathDown * down) + (SheathOut * outward);
        var place = new Transform3D(lies, hangs - (lies * HandShape.ToGodot(form.StrapAt)));
        var thigh = On(bone, "Sheath");
        // The wear of the pistol is set for all that is under its node: so each has its own.
        var pistol = new Node3D { Name = "Pistol" };
        thigh.AddChild(pistol);
        await sidearmForms!.Put(name, pistol, 1);
        var worn = new Wear(Wear.Marks[1].Condition, 5);
        sheath.AddTo(thigh, worn, new StandardMaterial3D());
        beltStrap.AddTo(On(HandShape.Bone(skeleton, "Hips"), "BeltStrap"), worn, new StandardMaterial3D());

        // Where the sheath is as they stand, and with that bone from there on.
        Node3D On(int follows, string called)
        {
            var attached = new BoneAttachment3D { Name = "Sidearm" + called, BoneName = skeleton.GetBoneName(follows) };
            skeleton.AddChild(attached);
            sidearms.Add(attached);
            var node = new Node3D { Name = called, Transform = skeleton.GetBoneGlobalRest(follows).AffineInverse() * place };
            attached.AddChild(node);
            return node;
        }
    }

    private static SidearmForm Form(string name) => SidearmForm.Of(CarbineLine.Read(name).Mix, CarbineBench.Middle());

    /// <summary>In the right hand with the arm out, level and straight ahead; the left keeps the weapon as it hangs at rest.</summary>
    private async Task PutInHand(Skeleton3D skeleton, string name)
    {
        var node = new Node3D { Name = "Sidearm", TopLevel = true };
        people[0].AddChild(node);
        sidearms.Add(node);
        var form = await sidearmForms!.Put(name, node, 1) ?? throw new InvalidOperationException("the pistol did not come");
        var measures = people[0].Person!.Body.Who.Measures;
        var right = new HandShape(skeleton, "Right", measures);
        var hold = await Task.Run(() => CarbineHold.InRightHand(measures, right, form));
        sidearms.AddRange(SidearmArm.AddTo(skeleton, right, hold, node));
        people[0].Person!.Body.Face?.GoLast();
    }
}

/// <summary>The right arm held out with a pistol in its hand, after all else has moved the bones: the first says where the wrist is to be, Godot's <see cref="TwoBoneIK3D"/> bends the arm, and the second lays the hand and puts the pistol in it.</summary>
internal sealed partial class SidearmArm : SkeletonModifier3D
{
    // How much of the arm's length is used, and where the wrist is from the shoulder's joint: in toward the middle, and up.
    private const float ArmUsed = 0.95f;
    private const float Inward = 0.07f;
    private const float Raised = 0.05f;

    // Level and straight ahead, as the skeleton has it: see CarbineHold.
    private static readonly Basis Level = new(Vector3.Back, Vector3.Up, Vector3.Left);

    private bool isLast;
    private HandShape right = null!;
    private CarbineHold hold = null!;
    private Node3D pistol = null!;
    private Node3D target = null!;
    private Node3D pole = null!;

    private static Transform3D Placed(in Gametest.Rules.Bodies.Limb limb) => new(new Basis(HandShape.ToGodot(limb.X), HandShape.ToGodot(limb.Y), HandShape.ToGodot(limb.Z)), HandShape.ToGodot(limb.At));

    /// <summary>Puts it on a skeleton, last of what there is; all that it has put there is given back, to be freed.</summary>
    internal static IReadOnlyList<Node> AddTo(Skeleton3D skeleton, HandShape right, CarbineHold hold, Node3D pistol)
    {
        var (target, pole) = (new Node3D { Name = "SidearmWrist" }, new Node3D { Name = "SidearmElbow" });
        SidearmArm New(bool isLast) => new() { Name = isLast ? "SidearmHand" : "SidearmArm", isLast = isLast, right = right, hold = hold, pistol = pistol, target = target, pole = pole };
        var arm = new TwoBoneIK3D { Name = "SidearmBend", SettingCount = 1 };
        Node[] all = [target, pole, New(false), arm, New(true)];
        foreach (var node in all)
        {
            skeleton.AddChild(node);
        }

        arm.SetRootBoneName(0, "RightUpperArm");
        arm.SetMiddleBoneName(0, "RightLowerArm");
        arm.SetEndBoneName(0, "RightHand");
        arm.SetTargetNode(0, arm.GetPathTo(target));
        arm.SetPoleNode(0, arm.GetPathTo(pole));
        arm.SetPoleDirection(0, SecondaryDirection.MinusZ);
        return all;
    }

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } skeleton)
        {
            return;
        }

        var wrist = new Transform3D(Level, Vector3.Zero) * Placed(hold.RightWrist);
        if (!isLast)
        {
            var shoulder = skeleton.GetBoneGlobalPose(right.UpperArm).Origin;
            var reach = ArmUsed * right.ArmLength;
            target.Position = shoulder + new Vector3(Inward, Raised, MathF.Sqrt((reach * reach) - (Inward * Inward) - (Raised * Raised)));
            pole.Position = shoulder.Lerp(target.Position, 0.5f) + new Vector3(-0.35f, -0.5f, 0);
            return;
        }

        WeaponHands.SetHand(skeleton, right, wrist.Basis.GetRotationQuaternion());
        hold.BendRight(skeleton, 0);
        var hand = skeleton.GetBoneGlobalPose(right.Hand).Orthonormalized();
        pistol.GlobalTransform = skeleton.GlobalTransform * hand * Placed(hold.RightWrist).AffineInverse();
    }
}

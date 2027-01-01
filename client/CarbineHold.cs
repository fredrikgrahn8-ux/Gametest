using Gametest.Generators;
using Gametest.Rules.Bodies;
using Godot;
using Num = System.Numerics;

namespace Gametest.Client;

/// <summary>How one finger lies: how far its joints are bent, in degrees, and how far each bone's skin is from the form, in millimetres.</summary>
internal readonly record struct FingerFit(string Name, float[] Bends, float[] FromForm);

/// <summary>
/// What a hold needs of a body beside its hands: at rest, where the upper chest's and the neck's joints are, and how long the neck is; where its skin is; and how much
/// farther out a butt is held than on the coat that the holds were made with (<see cref="IPersonDress.Stock"/>).
/// </summary>
internal readonly record struct BodyAtRest(Vector3 Chest, Vector3 Neck, float NeckLength, BodyMeasures Measures, StockRoom Room = default)
{
    /// <summary>Reads it off a skeleton.</summary>
    public static BodyAtRest Of(Skeleton3D skeleton, BodyMeasures measures) => new(
        skeleton.GetBoneGlobalRest(HandShape.Bone(skeleton, "UpperChest")).Origin, skeleton.GetBoneGlobalRest(HandShape.Bone(skeleton, "Neck")).Origin,
        skeleton.GetBoneRest(HandShape.Bone(skeleton, "Head")).Origin.Length(), measures);
}

/// <summary>
/// One carbine in one body's hands, worked out once and without a frame being drawn: where both wrists are on it, how the
/// fingers have closed on its form, and how the body stands in each pose for the left hand to reach, the eye to come to
/// the sight and the cheek to lie on the stock. The carbine's own coordinates are those of <see cref="HeldForm"/>; the poses are described at
/// <see cref="WeaponStance"/>. It touches nothing of the engine's before it is shown, so any thread can work it out.
/// </summary>
internal sealed class CarbineHold
{
    // The arm is not used to its full length: a straight arm looks broken, and the chest moves a little.
    private const float ArmUsed = 0.96f;

    // Skin and cloth give way under the butt; and at least so much of it lies against the shoulder.
    private const float ButtPressedMetres = 0.01f;
    private const float ButtOnShoulderMetres = 0.022f;

    // A butt that is no farther ahead than this is held beside the chest and not before it, along the forearm. Over a coat there is room for it; in a suit with plates the forearm is where the stock would be, wherever the elbow goes.
    private const float BesideChestMetres = 0.03f;

    // The cheek gives so much where it lies on the stock. The head gives way to its own left and a little up, and no farther than this.
    private const float CheekPressedMetres = 0.005f;
    private const float HeadAsideMetres = 0.035f;
    private static readonly Vector3 HeadAside = new Vector3(0.87f, 0.5f, 0).Normalized();

    // How much longer than it is the neck may be drawn to bring the eye to the sight, where the body does not say.
    private const float UsualStretch = 1.6f;

    // The parts of the carbine that a hand can reach are within this of its point.
    private const float NearHandMetres = 0.16f;

    // How much of the right thumb's way goes toward the muzzle when that hand holds alone.
    private const float ThumbAheadAlone = 0.85f;

    // And so far to the left of the bore its tip comes at least, round behind the grip: on its own side of the grip it would be between that and the palm.
    private const float ThumbLeftAlone = 0.02f;

    // The carbine's own axes, as Godot's humanoid sees them when it is held level and straight ahead.
    private static readonly Basis Level = new(Vector3.Back, Vector3.Up, Vector3.Left);

    /// <summary>The right hand on the carbine, the forefinger along the side; and that finger's turn and bends on the trigger.</summary>
    private readonly record struct RightHand(Limb Wrist, float[][] Fingers, Quaternion Thumb, Quaternion Along, Quaternion Trigger, float[] OnTrigger);

    /// <summary>The left hand on the carbine.</summary>
    private readonly record struct LeftHand(Limb Wrist, float[][] Fingers, Quaternion Thumb);

    private readonly BodyAtRest body;

    // How the chest slopes where the butt lies: a carbine that points down meets it with the lower end.
    private Vector3 ShoulderSlope => HandShape.ToGodot(body.Measures.ShoulderSlope).Normalized();

    private readonly HeldForm carbine;
    private readonly HandShape right;
    private readonly HandShape left;
    private readonly CancellationToken unwanted;

    // What the left hand holds: the weapon's own point, or one nearer on its handguard for a body whose arm that is too far out for.
    private readonly Num.Vector3 supports;

    // The right hand's fingers with the forefinger along the side, and that finger on the trigger; and its turns at the root.
    private readonly float[][] rightFingers;
    private readonly float[] onTrigger;
    private readonly Quaternion alongTurn;
    private readonly Quaternion triggerTurn;
    private readonly float[][] leftFingers;
    private readonly Quaternion rightThumb;
    private readonly Quaternion leftThumb;
    private readonly WeaponStance[] stances;
    private readonly WeaponStance[] rests;

    /// <summary>Settles both palms on the carbine, closes the fingers, and works out each pose; given up when it is no longer wanted.</summary>
    public CarbineHold(BodyAtRest body, HandShape right, HandShape left, HeldForm carbine, CancellationToken unwanted)
    {
        (this.body, this.right, this.left, this.carbine, this.unwanted) = (body, right.In(carbine.Handling.IsTurned), left, carbine, unwanted);

        supports = Supports(body, carbine);

        // One hand has nothing to do with the other, so they are laid side by side.
        var (rightHand, leftHand) = (default(RightHand), default(LeftHand));
        Parallel.Invoke(new ParallelOptions { CancellationToken = unwanted }, () => rightHand = LayRight(), () => leftHand = LayLeft());
        (RightWrist, rightFingers, rightThumb, alongTurn, triggerTurn, onTrigger) = rightHand;
        (LeftWrist, leftFingers, leftThumb) = leftHand;

        (stances, rests) = Stances();
    }

    // A weapon for one hand asks nothing of the left one, nor of how the body stands.
    private CarbineHold(BodyMeasures measures, HandShape right, HeldForm weapon)
    {
        (body, this.right, left, carbine, unwanted) = (new BodyAtRest { Measures = measures }, right.In(weapon.Handling.IsTurned), right, weapon, CancellationToken.None);
        (RightWrist, rightFingers, rightThumb, alongTurn, triggerTurn, onTrigger) = LayRight();
        (leftFingers, stances, rests) = ([], [], []);
    }

    /// <summary>
    /// A weapon for one hand in the right one, which is laid on its grip as it is on a carbine's. Only <see cref="RightWrist"/> and <see cref="BendRight"/> are then asked for: where the arm is is for whoever shows it to say.
    /// </summary>
    public static CarbineHold InRightHand(BodyMeasures measures, HandShape right, HeldForm weapon) => new(measures, right, weapon);

    /// <summary>
    /// Another carbine held as the one before was, for the moment that it takes to close the hands on it: they are moved with the
    /// points that they hold, and the body stands as the new one asks.
    /// </summary>
    public CarbineHold(CarbineHold before, HeldForm carbine)
    {
        (body, right, left, this.carbine) = (before.body, before.right, before.left, carbine);
        (rightFingers, onTrigger, alongTurn, triggerTurn) = (before.rightFingers, before.onTrigger, before.alongTurn, before.triggerTurn);
        (leftFingers, rightThumb, leftThumb) = (before.leftFingers, before.rightThumb, before.leftThumb);
        supports = Supports(body, carbine);
        RightWrist = before.RightWrist with { At = before.RightWrist.At + (carbine.Grip - before.carbine.Grip) };
        LeftWrist = before.LeftWrist with { At = before.LeftWrist.At + (supports - before.supports) };
        (stances, rests) = Stances();
    }

    /// <summary>How much longer than it is the neck may be drawn to bring the eye to the sight.</summary>
    public float NeckStretch => body.Measures.Aims?.Neck ?? UsualStretch;

    /// <summary>The right hand as it is laid on this weapon.</summary>
    public HandShape Right => right;

    /// <summary>The right eye from the head's joint.</summary>
    public Vector3 RightEye => HandShape.ToGodot(body.Measures.RightEye);

    /// <summary>The right hand on the carbine, in its coordinates.</summary>
    public Limb RightWrist { get; }

    /// <summary>The left hand.</summary>
    public Limb LeftWrist { get; }

    /// <summary>The foremost point of the sight's line for the eye.</summary>
    public Vector3 BehindSight => new(carbine.SightRear - carbine.EyeRelief, carbine.SightLine.Y, 0);

    /// <summary>
    /// Where the eye comes when aiming: on the sight's line, or so far to the left of it and over it as the cheek needs to
    /// lie on the stock and not in it.
    /// </summary>
    public Vector3 EyeAt { get; private set; }

    /// <summary>How near the sight the eye may come, in metres.</summary>
    public float EyeRelief => carbine.EyeRelief;

    /// <summary>The frozen points that the palms hold.</summary>
    public (Num.Vector3 Right, Num.Vector3 Left) Points => (carbine.Grip, supports);

    /// <summary>Where the library has the arms in this hold, pose by pose.</summary>
    public IReadOnlyList<Gametest.Generators.ArmPose> Arms => carbine.Handling.Arms;

    /// <summary>How many ways the body has of letting the weapon down.</summary>
    public int Ways => Math.Max(rests.Length, 1);

    /// <summary>How far out the weapon goes halfway between two poses, from the chest, for the butt to go past what is worn there; nothing where it hardly turns.</summary>
    public Vector3 OnTheWay(in WeaponStance from, in WeaponStance to) =>
        (float)body.Room.Carried * Math.Min(from.Weapon.AngleTo(to.Weapon), 1) * Vector3.Back;

    /// <summary>How the body stands in a pose; <paramref name="way"/> says which of its ways it is where a body has more than one of letting the weapon down.</summary>
    public WeaponStance this[HoldPose pose, int way = 0] => pose == HoldPose.AtRest && rests.Length > 0 ? rests[way % rests.Length] : stances[(int)pose];

    /// <summary>Bends the skeleton's fingers, the right forefinger so much on the trigger, from 0 to 1.</summary>
    public void Bend(Skeleton3D skeleton, float trigger)
    {
        BendRight(skeleton, trigger);
        left.Bend(skeleton, leftFingers, leftThumb, Quaternion.Identity);
    }

    /// <summary>The same of the right hand alone.</summary>
    public void BendRight(Skeleton3D skeleton, float trigger)
    {
        right.Bend(skeleton, rightFingers, rightThumb, alongTurn);
        if (trigger > 0)
        {
            var along = rightFingers[HandShape.Forefinger];
            right.BendOne(
                skeleton, HandShape.Forefinger, [Mathf.Lerp(along[0], onTrigger[0], trigger), Mathf.Lerp(along[1], onTrigger[1], trigger), Mathf.Lerp(along[2], onTrigger[2], trigger)],
                alongTurn.Slerp(triggerTurn, trigger));
        }
    }

    /// <summary>How each finger lies on the form, for the check: the right hand's, with the forefinger on the trigger last, and the left's.</summary>
    public (IReadOnlyList<FingerFit> Right, IReadOnlyList<FingerFit> Left) Fit()
    {
        var (atGrip, atGuard) = (carbine.Near(carbine.Grip, NearHandMetres), carbine.Near(supports, NearHandMetres));
        FingerFit Of(HandShape hand, Limb wrist, IReadOnlyList<Num.Vector3> form, int finger, float[] bends, Quaternion root) => new(
            HandShape.Names[finger], [.. bends.Select(b => Mathf.RadToDeg(b))],
            [.. hand.FromForm(finger, wrist, form, carbine.IsWithin, root, bends).Select(m => m * 1000)]);
        Quaternion Root(int finger, Quaternion thumb, Quaternion forefinger) => finger switch
        {
            HandShape.Thumb => thumb,
            HandShape.Forefinger => forefinger,
            _ => Quaternion.Identity,
        };
        return (
            [
                .. rightFingers.Select((bends, i) => Of(right, RightWrist, atGrip, i, bends, Root(i, rightThumb, alongTurn))),
                Of(right, RightWrist, atGrip, HandShape.Forefinger, onTrigger, triggerTurn) with { Name = "Trigger" },
            ],
            [.. leftFingers.Select((bends, i) => Of(left, LeftWrist, atGuard, i, bends, Root(i, leftThumb, Quaternion.Identity)))]);
    }

    /// <summary>
    /// The right hand round the grip: the palm at its right and rear, the fingers round the front. The knuckles are a little to the right of
    /// the wrist, so that the web of the thumb is behind the grip, and a little up from square to the grip, which spares the wrist.
    /// </summary>
    private RightHand LayRight()
    {
        var turned = -carbine.Handling.WristOut;
        var raised = carbine.Handling.FingersUp;
        var down = carbine.GripDown;
        var forward = Num.Vector3.Normalize(Num.Vector3.Cross(Num.Vector3.UnitZ, down));
        var (sin, cos) = MathF.SinCos(turned);
        var to = (cos * forward) + (sin * Num.Vector3.UnitZ) - (raised * down);
        var palm = (sin * forward) - (cos * Num.Vector3.UnitZ);
        var grip = carbine.NearGrip(NearHandMetres);
        var round = carbine.Near(carbine.Grip, NearHandMetres);
        var wrist = right.Settle(carbine.Grip + (carbine.Handling.GripLower * down), to, palm, grip);
        // On the grip alone: the magazine and the guard are near enough to stop a finger that would go past them.
        var fingers = right.Close(wrist, grip);
        // Behind a pistol's grip there is nothing for the thumb to come to, and it would stand straight up: so it is laid along the left side.
        (var thumb, fingers[HandShape.Thumb]) = carbine.Handling.IsOneHanded ? FoldThumb(right, wrist, round, ThumbAheadAlone) : LayThumb(right, wrist, round);

        // The hand leans with the grip; the forefinger does not: along the side it points a little up, out of the guard.
        var lean = MathF.Atan2(-down.X, -down.Y) - raised;
        var along = new Quaternion(Vector3.Forward, lean + carbine.Handling.ForefingerUp);
        var (least, most) = carbine.Handling.ForefingerIn;
        fingers[HandShape.Forefinger] = right.CloseOne(HandShape.Forefinger, wrist, round, along, [least, 0, 0], [most, 0.12f, 0.1f]);
        var (pulls, bends) = OnTrigger(wrist, lean);
        return new RightHand(wrist, fingers, thumb, along, pulls, bends);
    }

    private static Num.Vector3 Supports(BodyAtRest body, HeldForm carbine) =>
        body.Measures.Aims is { } aims ? carbine.Support with { X = Math.Min(carbine.Support.X, carbine.Butt.X + aims.Hand) } : carbine.Support;

    /// <summary>The left hand under the handguard, from its left: the fingers up its right side and the thumb up its left.</summary>
    private LeftHand LayLeft()
    {
        var (across, tipped) = (left.Measures.LeftAcross, left.Measures.LeftTipped);
        var (sin, cos) = MathF.SinCos(across);
        var guard = carbine.Near(supports, NearHandMetres);
        var wrist = left.Settle(supports, new Num.Vector3(cos, 0, sin), new Num.Vector3(0, MathF.Cos(tipped), MathF.Sin(tipped)), guard);
        var fingers = left.Close(wrist, guard);
        (var thumb, fingers[HandShape.Thumb]) = FoldThumb(left, wrist, guard, left.Measures.LeftThumbAhead);
        return new LeftHand(wrist, fingers, thumb);
    }

    /// <summary>
    /// The left thumb laid over the handguard, or the right one along a weapon that it holds alone. A thumb that is only laid where it touches lies straight, for bent as it is it goes into the
    /// handguard; so it is also rolled about its own length, as a thumb is that meets the fingers, and then it bends round what it lies on. It is
    /// looked for roughly first, and then more finely round the best. <paramref name="ahead"/> is how much of its way is to go toward the muzzle; none when nothing is asked.
    /// </summary>
    private (Quaternion Turn, float[] Bends) FoldThumb(HandShape hand, Limb wrist, FeltForm form, float ahead)
    {
        const float rough = 0.3f;
        const float fine = 0.1f;
        const float stiff = 0.02f;
        const float standing = 0.8f;
        const float willing = 0.03f;
        const float far = 4f;
        // Laid along the weapon it is nearly straight, and to come there from under the handguard it is turned farther at its root.
        var (relaxed, more) = ahead > 0 ? (0.4f, 1) : (0.8f, 0);
        // The right one that is alone comes round behind the grip, and for that it is turned farther yet and rolled more.
        var round = hand == right ? 3 : 0;
        more += round;
        var steps = new[] { -1, 0, 1 };
        var best = Best(
            from inward in Enumerable.Range(-1 - more, 5 + (2 * more))
            from over in Enumerable.Range(-2 - more, 5 + (2 * more))
            from rolled in Enumerable.Range(-3 - round, 7 + (2 * round))
            from bend in Enumerable.Range(1, 3 + (round / 2))
            select new ThumbWay(rough * inward, rough * over, rough * rolled, 0.2f * bend));
        best = Best(
            from inward in steps
            from over in steps
            from rolled in steps
            from bend in steps
            select new ThumbWay(best.Inward + (fine * inward), best.Over + (fine * over), best.Rolled + (fine * rolled), best.Bend + (0.5f * fine * bend)));
        return (Turn(best), Bends(best));

        ThumbWay Best(IEnumerable<ThumbWay> ways) =>
            ways.AsParallel().AsOrdered().WithCancellation(unwanted).Select(way => (Way: way, Cost: Cost(way))).ToList().MinBy(tried => tried.Cost).Way;
        Quaternion Turn(ThumbWay way) => new Quaternion(Vector3.Back, way.Inward) * new Quaternion(Vector3.Up, way.Over) * new Quaternion(hand.ThumbAlong, way.Rolled);
        float[] Bends(ThumbWay way) => [0, way.Bend, 1.3f * way.Bend];
        float Cost(ThumbWay way) => LaidCost(hand, wrist, form, Turn(way), Bends(way), Math.Abs(way.Inward) + Math.Abs(way.Over) + (0.5f * Math.Abs(way.Rolled)))
            + (stiff * Math.Max(relaxed - (2.3f * way.Bend), 0)) + (round > 0 ? far * OnItsOwnSide(way) : 0) + (standing * Stands(way)) + (ahead > 0 ? willing * Math.Max(ahead - Ahead(way), 0) : 0);
        // How far the thumb's tip stands up from its last joint: it lies along the handguard and does not point in the air.
        float Stands(ThumbWay way) => hand.Joints(HandShape.Thumb, wrist, Turn(way), Bends(way)) is [.., var last, var tip] ? Math.Max(tip.Y - last.Y - 0.006f, 0) : 0;
        float OnItsOwnSide(ThumbWay way) => hand.Joints(HandShape.Thumb, wrist, Turn(way), Bends(way)) is [.., var tip] ? Math.Max(tip.Z + ThumbLeftAlone, 0) : 0;
        // How much of the way from its ball to its tip is toward the muzzle.
        float Ahead(ThumbWay way) => hand.Joints(HandShape.Thumb, wrist, Turn(way), Bends(way)) is [_, var ball, .., var tip] ? Num.Vector3.Normalize(tip - ball).X : 0;
    }

    /// <summary>A way for a thumb to lie: how far it is turned at its root, in toward the palm, over, and about its own length; and how far it is bent.</summary>
    private readonly record struct ThumbWay(float Inward, float Over, float Rolled, float Bend);

    /// <summary>
    /// The right thumb laid on the form. It is not closed as the fingers are: it comes from the side, and what it does at its root says
    /// most. Of the ways that it can lie the one is taken where its two outer bones are nearest the form without going into it,
    /// and among those as good the one that bends it least.
    /// </summary>
    private (Quaternion Turn, float[] Bends) LayThumb(HandShape hand, Limb wrist, FeltForm form)
    {
        var ways =
            from inward in Enumerable.Range(-3, 9).Select(i => 0.15f * i)
            from over in Enumerable.Range(-4, 9).Select(i => 0.15f * i)
            from bend in body.Measures.ThumbBends
            select (Turn: new Quaternion(Vector3.Back, inward) * new Quaternion(Vector3.Up, over), Bends: new[] { 0f, bend, bend }, Moved: Math.Abs(inward) + Math.Abs(over) + bend);
        // On as many processors as there are; the answer is the same as one after the other.
        var best = ways.AsParallel().AsOrdered().WithCancellation(unwanted).Select(way => (Way: way, Cost: LaidCost(hand, wrist, form, way.Turn, way.Bends, way.Moved))).ToList().MinBy(tried => tried.Cost).Way;
        return (best.Turn, best.Bends);
    }

    /// <summary>How badly a thumb lies on the form: how far its two outer bones are from it or, much worse, in it, and how far it is moved for it.</summary>
    private float LaidCost(HandShape hand, Limb wrist, FeltForm form, Quaternion turn, float[] bends, float moved)
    {
        const float unwilling = 0.004f;
        const float into = 12f;
        var from = hand.FromForm(HandShape.Thumb, wrist, form, carbine.IsWithin, turn, bends, samples: 3);
        // The first bone is the ball of the thumb, whose flesh gives way.
        return (into * Math.Max(-from[0] - 0.006f, 0)) + from.Skip(1).Sum(m => m < 0 ? -into * m : m) + (unwilling * moved);
    }

    /// <summary>
    /// The forefinger bent round the trigger, turned at its root so that it goes through the guard with as much room as it can
    /// have.
    /// </summary>
    private (Quaternion Turn, float[] Bends) OnTrigger(Limb wrist, float lean)
    {
        var trigger = carbine.Near(carbine.Grip, NearHandMetres, "trigger");
        var others = carbine.Near(carbine.Grip, NearHandMetres, but: "trigger");
        // The weapon says how far that finger is bent in at its root for this hold, and the body how far its own is from today's figure's there.
        var measures = right.Measures;
        float[] from = [carbine.Handling.TriggerIn + (measures.TriggerFrom[0] - WeaponHandling.Usual.TriggerIn), .. measures.TriggerFrom.Skip(1)];
        float[] to = [.. measures.TriggerTo];
        return Enumerable.Range(-3, 10)
            .Select(i =>
            {
                unwanted.ThrowIfCancellationRequested();
                var turn = new Quaternion(Vector3.Forward, lean + (0.04f * i));
                return (turn, bends: right.CloseOne(HandShape.Forefinger, wrist, trigger, turn, from, to));
            })
            .MaxBy(t => right.FromForm(HandShape.Forefinger, wrist, others, carbine.IsWithin, t.turn, t.bends).Min());
    }

    private (WeaponStance[] Poses, WeaponStance[] Rests) Stances() => (
        [.. Enum.GetValues<HoldPose>().Select(pose => WorkOut(PoseWish.Of(pose).With(carbine.Handling).For(body.Measures, carbine.Handling)))],
        [.. body.Measures.Rests.Select(rest => WorkOut(PoseWish.Of(body.Room.Carried > 0 && rest.Butt.Z < BesideChestMetres ? body.Measures.Rests[0] : rest, carbine.Handling)))]);

    /// <summary>A pose for this carbine: the chest turned until the left hand reaches, and the carbine against it.</summary>
    private WeaponStance WorkOut(PoseWish wish)
    {
        var chestAt = body.Chest;
        var aimed = WeaponStance.Turn(wish.Weapon.Left - (wish.IsLetDown ? (float)body.Room.Turned : 0), wish.Weapon.Up, wish.Weapon.Roll) * Level;
        var headTurn = WeaponStance.Turn(wish.Head.Left, wish.Head.Up, wish.Head.Roll);
        var shoulders = (
            Left: new Basis(Vector3.Up, -Mathf.DegToRad(wish.ShouldersForward.Left)) * new Basis(Vector3.Back, Mathf.DegToRad(wish.ShouldersUp.Left)),
            Right: new Basis(Vector3.Up, Mathf.DegToRad(wish.ShouldersForward.Right)) * new Basis(Vector3.Back, -Mathf.DegToRad(wish.ShouldersUp.Right)));

        var leans = WeaponStance.Turn(0, -wish.Lean, 0);
        Basis ChestAt(double turn) => leans * new Basis(Vector3.Up, (float)-turn);

        // The carbine's origin from the chest's joint, in the aim's directions.
        Vector3 WeaponAt(Basis turned)
        {
            var place = turned * (wish.Place - chestAt);
            if (!wish.Shouldered)
            {
                return place - (aimed * HandShape.ToGodot(carbine.Grip));
            }

            // As high in the shoulder as brings the sight's line, when level, to the eye: the neck bends to the side for it,
            // and a neck that bends far reaches less high.
            var neckAt = turned * (body.Neck - chestAt);
            var eye = headTurn * RightEye;
            var reach = NeckStretch * body.NeckLength;
            var aside = Math.Min(new Vector2(place.X - eye.X - neckAt.X, wish.HeadForward).Length(), 0.95f * reach);
            var rise = MathF.Sqrt((reach * reach) - (aside * aside));
            var (lower, upper) = carbine.ButtEnds;
            var plate = wish.IsLetDown ? (lower + upper) / 2 : Math.Clamp(place.Y - (neckAt.Y + rise + eye.Y - carbine.SightLine.Y), lower + ButtOnShoulderMetres, upper - ButtOnShoulderMetres);
            var at = place - (aimed * new Vector3(carbine.Butt.X, plate, 0));
            var slope = turned * ShoulderSlope;
            // Only what lies against the shoulder and not what stands over it.
            var into = new[] { lower, plate }.Max(end => (place - (at + (aimed * new Vector3(carbine.Butt.X, end, 0)))).Dot(slope));
            return at + ((into - ButtPressedMetres) * slope) + OverWhatIsWorn(turned, slope);
        }

        Vector3 OverWhatIsWorn(Basis turned, Vector3 slope)
        {
            return wish.IsLetDown ? (float)body.Room.Carried * slope : ((float)body.Room.Raised * slope) + (turned * new Vector3((float)body.Room.Inward, 0, 0));
        }

        Vector3 ShoulderAt(Basis turned, Basis drawn, HandShape arm) => turned * (arm.ShoulderAt - chestAt + (drawn * arm.FromShoulder));

        double Stretch(double turn)
        {
            var turned = ChestAt(turn);
            var wrist = WeaponAt(turned) + (aimed * HandShape.ToGodot(LeftWrist.At));
            return wrist.DistanceTo(ShoulderAt(turned, shoulders.Left, left));
        }

        var least = WeaponHold.LeastTurn(
            Stretch, (wish.MostArm ?? (wish.Shouldered ? body.Measures.Aims?.Arm ?? ArmUsed : ArmUsed)) * left.ArmLength, Mathf.DegToRad(wish.ChestTurn.Least), Mathf.DegToRad(wish.ChestTurn.Most));
        var standing = ChestAt(least);
        var at = WeaponAt(standing);
        Vector3 Elbow(HandShape arm, Limb wrist, Basis drawn, Vector3 asked) => HandShape.ToGodot(WeaponHold.Elbow(
            HandShape.ToNum(ShoulderAt(standing, drawn, arm)), HandShape.ToNum(at + (aimed * HandShape.ToGodot(wrist.At))),
            arm.UpperLength, arm.ForeLength,
            HandShape.ToNum(asked), HandShape.ToNum(aimed * HandShape.ToGodot(wrist.Y))));
        if (wish.Sighted > 0)
        {
            EyeAt = LayCheek(standing * (body.Neck - chestAt), at, aimed, headTurn);
        }

        return new WeaponStance
        {
            Lean = leans.GetRotationQuaternion(),
            Turned = new Quaternion(Vector3.Up, (float)-least),
            Lively = wish.Lively,
            FeetTurn = (float)least * wish.FeetTurn,
            Weapon = aimed.GetRotationQuaternion(),
            WeaponAt = standing.Inverse() * at,
            Hangs = wish.Shouldered && !wish.IsLetDown ? 0.1f : 1,
            LeftShoulder = shoulders.Left.GetRotationQuaternion(),
            RightShoulder = shoulders.Right.GetRotationQuaternion(),
            LeftElbow = Elbow(left, LeftWrist, shoulders.Left, wish.Elbows.Left),
            RightElbow = Elbow(right, RightWrist, shoulders.Right, wish.Elbows.Right),
            Head = headTurn.GetRotationQuaternion(),
            Sighted = wish.Sighted,
            Trigger = wish.Trigger,
        };
    }

    /// <summary>
    /// Where the eye goes for the cheek to lie on the stock: from behind the sight the head gives way until no more of the cheek is in the
    /// stock than gives. Without a stock in the way it is on the sight's line.
    /// </summary>
    /// <param name="neck">The neck's joint, from the chest's, in the aim's directions, as are the rest.</param>
    /// <param name="at">The carbine's origin.</param>
    /// <param name="aimed">Its directions.</param>
    /// <param name="head">The head's.</param>
    private Vector3 LayCheek(Vector3 neck, Vector3 at, Basis aimed, Basis head)
    {
        var foremost = BehindSight;
        var joint = HandShape.ToGodot(WeaponHold.HeadBehindSight(
            HandShape.ToNum(neck), body.NeckLength, NeckStretch * body.NeckLength, HandShape.ToNum(at + (aimed * foremost)), HandShape.ToNum(aimed.X), HandShape.ToNum(head * RightEye)));

        // In the carbine's own coordinates, where the eye is on the line, whatever is left of the way there.
        var into = aimed.Inverse();
        var eye = into * (joint + (head * RightEye) - at) * new Vector3(1, 0, 0) + new Vector3(0, foremost.Y, 0);
        var cheek = body.Measures.Cheek.Select(ball => (Middle: HandShape.ToNum(eye + (into * (head * (HandShape.ToGodot(ball.Middle) - RightEye)))), ball.Radius)).ToList();
        var aside = into * HeadAside;
        var middle = cheek.Aggregate(Num.Vector3.Zero, (sum, ball) => sum + ball.Middle) / cheek.Count;
        var stock = carbine.Near(middle, NearHandMetres);
        var gone = HandClosing.GiveWay(cheek, HandShape.ToNum(aside), HeadAsideMetres, CheekPressedMetres, p => carbine.IsWithin(p) ? -stock.Distance(p) : stock.Distance(p));
        return foremost + (gone * aside);
    }
}

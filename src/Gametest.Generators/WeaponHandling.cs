using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// How a body takes hold of a frame's weapons, in the numbers that are the weapon's and not the body's. Every frame has the carbine's but for what it says itself: what is
/// longer and heavier is held in another way, and a grip that is more upright, with the mechanism in another place, asks for other fingers. It is only for showing a
/// weapon in hands, and no rule of the game reads it.
/// </summary>
public sealed record WeaponHandling
{
    /// <summary>The carbine's.</summary>
    public static WeaponHandling Usual { get; } = new();

    /// <summary>
    /// A weapon that is held in one hand, with the arm out: there is no left arm, and no shoulder that a butt would lie against. The elbow is where it is on a figure that aims with its forearm in line with the bore; it has
    /// not been read off one that holds such a weapon. The hand is high on the grip, close under the barrel, and all its fingers find room.
    /// </summary>
    public static WeaponHandling OneHanded { get; } = new() { IsOneHanded = true, GripLower = -0.014f, Arms = [Out("aiming", new(-320, -75, 65))] };

    // About 34 degrees further than usual: tried in the figure's hands with a feed behind the grip.
    private const float TurnedOut = 0.5f;

    /// <summary>How far out to the right the shooting hand's wrist is from straight behind the grip, in radians round it.</summary>
    public float WristOut { get; init; } = -0.1f;

    /// <summary>Whether the hand is laid further out than usual: see <see cref="Turned"/>.</summary>
    public bool IsTurned { get; private init; }

    /// <summary>Whether the right hand alone holds it. Of <see cref="Arms"/> only the right elbow is then asked for, and the hand is never <see cref="Turned"/>.</summary>
    public bool IsOneHanded { get; init; }

    /// <summary>How far down along the grip from the measures' point the palm holds, in metres.</summary>
    public float GripLower { get; init; }

    /// <summary>How far the shooting hand's fingers rise from square to the grip, in radians: it spares the wrist.</summary>
    public float FingersUp { get; init; } = 0.37f;

    /// <summary>How far the forefinger that waits along the side points up from the hand, in radians, on an upright grip.</summary>
    public float ForefingerUp { get; init; } = 0.32f;

    /// <summary>How far that finger is bent in toward the side at its root before it is laid on it, in radians, and how far at most.</summary>
    public (float Least, float Most) ForefingerIn { get; init; } = (-0.05f, 0.12f);

    /// <summary>How far the forefinger that goes to the trigger is bent in at its root before it closes on that, in radians.</summary>
    public float TriggerIn { get; init; } = 0.05f;

    /// <summary>With the butt in the shoulder, how many degrees further the upper body leans forward, against the weight.</summary>
    public float LeansMore { get; init; }

    /// <summary>With the butt in the shoulder, how much nearer the neck it is, in metres.</summary>
    public float ButtIn { get; init; }

    /// <summary>At rest, how many degrees less the muzzle points down: a long barrel is kept off the knee of who walks.</summary>
    public float MuzzleRaised { get; init; }

    /// <summary>
    /// Aiming, how many degrees further the head is bent down, and over toward the stock: a long stock takes the sight away from the eye, and so the eye goes to meet it.
    /// </summary>
    public (float Down, float Over) HeadFurther { get; init; }

    /// <summary>
    /// Where the arms are, pose by pose. They were read off the figure in the bench's hands, whose check (<c>--hands-check</c>) prints how far from here the elbows are: some 10 mm in
    /// the usual measures, and at most 80 where every measure is at its end; the shoulder, which goes with the stock's length, as much. They are that figure's, and another body's have to be read off anew.
    /// </summary>
    public IReadOnlyList<ArmPose> Arms { get; init; } =
    [
        new("at rest", new(new(-134, 80, -292), new(-303, -119, -48), new(-324, 66, -226)), new(new(-219, -95, -236), new(-275, -116, 158), new(-422, -57, -38))),
        new("ready", new(new(-239, -42, -240), new(-282, -168, 78), new(-427, 11, -6)), new(new(-239, -42, -240), new(-277, -126, 136), new(-427, 17, -4))),
        new("aiming", new(new(-231, -110, -216), new(-286, -154, 100), new(-417, 42, 32)), new(new(-231, -110, -216), new(-275, -110, 165), new(-416, 48, 34))),
    ];

    /// <summary>
    /// The same weapon held with the wrist some 34 degrees further out, for a part that is where the forearm else goes: a feed behind the grip, or a stock that goes round the
    /// thumb. The forearm then comes from the side. At rest the butt stays in the shoulder and the muzzle is low, for across the body the arm would have to go through the stock.
    /// </summary>
    public WeaponHandling Turned() => this with
    {
        WristOut = TurnedOut, IsTurned = true,
        // The fingers then point in across the weapon, and the forefinger is bent out so much more; along the side it is a little lower, clear of a bolt's knob.
        ForefingerUp = ForefingerUp - 0.14f, ForefingerIn = (ForefingerIn.Least - 1.5f * TurnedOut, ForefingerIn.Most), TriggerIn = TriggerIn - TurnedOut,
        Arms = [.. Arms.Select(pose => pose with { Usual = pose.Turned })],
    };

    /// <summary>The room that arms and hands take, in the weapon's own millimetres, for a feed and a grip to be clear of.</summary>
    public IEnumerable<ArmRoom> ArmRooms(CarbineLayout m)
    {
        ArgumentNullException.ThrowIfNull(m);
        const double fist = 45;
        var (grip, hand) = (m.Measures.GripHand, m.Measures.SupportHand);
        var (right, left) = (new Vector3(grip.X, grip.Y, 0), new Vector3(hand.X, hand.Y, 0));
        if (IsOneHanded)
        {
            foreach (var pose in Arms)
            {
                yield return new($"the right forearm, {pose.Name},", right + BehindThePalm * Vector3.Normalize(pose.Usual.RightElbow), right + pose.Usual.RightElbow, Sleeve) { StaysAtTheGrip = true };
            }

            yield break;
        }

        yield return new("the left hand", left - 10 * Vector3.UnitX, left + 10 * Vector3.UnitX, fist);
        foreach (var pose in Arms)
        {
            yield return new($"the left forearm, {pose.Name},", left + new Vector3(-60, 0, -81), left + pose.Usual.LeftElbow, Sleeve);
            yield return new($"the right forearm, {pose.Name},", right + RightWrist, right + pose.Usual.RightElbow, Sleeve) { StaysAtTheGrip = true };
        }

        yield return UpperArm(right);
    }

    /// <summary>
    /// The same for the stock, at rest: with the butt in the shoulder it lies against the arm and is meant to. It goes closer by the forearm than a feed may, for nothing of it is taken hold of.
    /// </summary>
    public IEnumerable<ArmRoom> RoomsBesideTheStock(CarbineLayout m)
    {
        ArgumentNullException.ThrowIfNull(m);
        if (IsOneHanded)
        {
            yield break;
        }

        var right = new Vector3(m.Measures.GripHand.X, m.Measures.GripHand.Y, 0);
        yield return new($"the right forearm, {Arms[0].Name},", right + RightWrist, right + Arms[0].Usual.RightElbow, 0.75 * Sleeve);
        yield return UpperArm(right);
    }

    // An arm in its sleeve, and wider than that.
    private const double Sleeve = 60;

    // Where the forearm of a hand that holds alone begins: behind the hand and its wrist, for what comes out of the grip passes there.
    private const float BehindThePalm = 125;

    private static ArmPose Out(string name, Vector3 elbow) => new(name, new(default, elbow, default), new(default, elbow, default));

    // So far from the point that is held, and no forearm goes further forward.
    private Vector3 RightWrist => IsTurned ? new Vector3(-68, -28, 76) : new Vector3(-100, -20, 30);

    private ArmRoom UpperArm(Vector3 grip) => new($"the right upper arm, {Arms[0].Name},", grip + Arms[0].Usual.RightElbow, grip + Arms[0].Usual.RightShoulder, Sleeve);
}

/// <summary>
/// Where the arms' joints are, in millimetres and in the weapon's own directions, forward, up and to the right: the left elbow from the point that the left hand holds, and the right elbow and the right shoulder
/// from the point that the right one does.
/// </summary>
public readonly record struct ArmJoints(Vector3 LeftElbow, Vector3 RightElbow, Vector3 RightShoulder);

/// <summary>The arms in one of the figure's poses.</summary>
/// <param name="Name">The pose, as it is said.</param>
/// <param name="Usual">With the hand as it is laid usually, or as it is laid when this is of a hold that is <see cref="WeaponHandling.Turned"/>.</param>
/// <param name="Turned">With the hand further out.</param>
public sealed record ArmPose(string Name, ArmJoints Usual, ArmJoints Turned);

/// <summary>A rod that a hand or a forearm is in, in the weapon's own millimetres.</summary>
/// <param name="Name">What it is, as it is said.</param>
/// <param name="From">The middle of its one end.</param>
/// <param name="To">The middle of the other.</param>
/// <param name="Radius">How thick it is.</param>
public sealed record ArmRoom(string Name, Vector3 From, Vector3 To, double Radius)
{
    /// <summary>Whether it is there also while the other hand takes the feed out.</summary>
    public bool StaysAtTheGrip { get; init; }
}

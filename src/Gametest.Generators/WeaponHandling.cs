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

    // About 34 degrees further than usual: tried in the figure's hands with a feed behind the grip.
    private const float TurnedOut = 0.5f;

    /// <summary>How far out to the right the shooting hand's wrist is from straight behind the grip, in radians round it.</summary>
    public float WristOut { get; init; } = -0.1f;

    /// <summary>Whether the hand is laid further out than usual: see <see cref="Turned"/>.</summary>
    public bool IsTurned { get; private init; }

    /// <summary>Whether it is also carried further from the body at rest.</summary>
    public bool IsHeldOff { get; private init; }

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
    /// Where the forearms are, pose by pose. They were read off the figure in the bench's hands, whose check (<c>--hands-check</c>) prints how far from here the elbows are: some 10 mm in
    /// the usual measures, and never more than 60 in any. They are that figure's, and another body's have to be read off anew.
    /// </summary>
    public IReadOnlyList<ForearmPose> Forearms { get; init; } =
    [
        new("at rest", (new(-134, 80, -292), new(-303, -119, -48)), (new(-196, 2, -279), new(-307, 9, 103))) { HeldOff = (new(-199, 71, -266), new(-297, 60, 81)) },
        new("ready", (new(-239, -42, -240), new(-282, -168, 78)), (new(-239, -42, -240), new(-277, -126, 136))),
        new("aiming", (new(-231, -110, -216), new(-286, -154, 100)), (new(-231, -110, -216), new(-275, -110, 165))),
    ];

    /// <summary>
    /// The same weapon held with the wrist some 34 degrees further out, for a part that is where the forearm else goes: a feed behind the grip, or a stock that goes round the
    /// thumb. The forearm then comes from the side. At rest the weapon is carried in another way for it: less across the body and nearer its middle, with the elbow out.
    /// </summary>
    /// <param name="heldOff">Whether something hangs behind the grip that would be in the belly at rest: then the weapon is more level, and further from the body.</param>
    public WeaponHandling Turned(bool heldOff = false) => this with
    {
        WristOut = TurnedOut, IsTurned = true, IsHeldOff = heldOff,
        // The fingers then point in across the weapon, and the forefinger is bent out so much more; along the side it is a little lower, clear of a bolt's knob.
        ForefingerUp = ForefingerUp - 0.14f, ForefingerIn = (ForefingerIn.Least - 1.5f * TurnedOut, ForefingerIn.Most), TriggerIn = TriggerIn - TurnedOut,
        Forearms = [.. Forearms.Select(pose => pose with { Elbows = heldOff ? pose.HeldOff : pose.Turned })],
    };

    /// <summary>The room that arms and hands take, in the weapon's own millimetres, for a feed and a grip to be clear of.</summary>
    public IEnumerable<ArmRoom> ArmRooms(CarbineLayout m)
    {
        ArgumentNullException.ThrowIfNull(m);
        // Under a sleeve, and wider than that. The wrist is so far from the point that is held, and no forearm goes further forward.
        const double sleeve = 60;
        const double fist = 45;
        var wrist = IsTurned ? new Vector3(-68, -28, 76) : new Vector3(-100, -20, 30);
        var (grip, hand) = (m.Measures.GripHand, m.Measures.SupportHand);
        var (right, left) = (new Vector3(grip.X, grip.Y, 0), new Vector3(hand.X, hand.Y, 0));
        yield return new("the left hand", left - 10 * Vector3.UnitX, left + 10 * Vector3.UnitX, fist);
        foreach (var pose in Forearms)
        {
            yield return new($"the left forearm, {pose.Name},", left + new Vector3(-60, 0, -81), left + pose.Elbows.Left, sleeve);
            yield return new($"the right forearm, {pose.Name},", right + wrist, right + pose.Elbows.Right, sleeve) { StaysAtTheGrip = true };
        }
    }
}

/// <summary>Where the elbows are in one of the figure's poses, in millimetres from the points that the hands hold, in the weapon's own directions: forward, up and to the right.</summary>
/// <param name="Name">The pose, as it is said.</param>
/// <param name="Elbows">The left from the support hand's point, and the right from the grip hand's.</param>
/// <param name="Turned">The same when the hand is <see cref="WeaponHandling.Turned"/>.</param>
public sealed record ForearmPose(string Name, (Vector3 Left, Vector3 Right) Elbows, (Vector3 Left, Vector3 Right) Turned)
{
    /// <summary>The same when the weapon is also held off the body, which only makes a difference at rest.</summary>
    public (Vector3 Left, Vector3 Right) HeldOff { get; init; } = Turned;
}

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

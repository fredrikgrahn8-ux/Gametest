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

    /// <summary>How far down along the grip from the measures' point the palm holds, in metres.</summary>
    public float GripLower { get; init; }

    /// <summary>How far the shooting hand's fingers rise from square to the grip, in radians: it spares the wrist.</summary>
    public float FingersUp { get; init; } = 0.37f;

    /// <summary>How far the forefinger that waits along the side points up from the hand, in radians, on an upright grip.</summary>
    public float ForefingerUp { get; init; } = 0.32f;

    /// <summary>How far that finger is bent in toward the side at its root before it is laid on it, in radians, and how far at most.</summary>
    public (float Least, float Most) ForefingerIn { get; init; } = (-0.05f, 0.12f);

    /// <summary>With the butt in the shoulder, how many degrees further the upper body leans forward, against the weight.</summary>
    public float LeansMore { get; init; }

    /// <summary>Aiming, how much nearer the neck the butt is, in metres; and ready, before the eye has to come to the sight, how much farther out in the shoulder.</summary>
    public (float InAiming, float OutReady) ButtMoved { get; init; }

    /// <summary>At rest, how many degrees less the muzzle points down: a long barrel is kept off the knee of who walks.</summary>
    public float MuzzleRaised { get; init; }

    /// <summary>
    /// Aiming, how many degrees further the head is bent down, and over toward the stock: a long stock takes the sight away from the eye, and so the eye goes to meet it.
    /// </summary>
    public (float Down, float Over) HeadFurther { get; init; }
}

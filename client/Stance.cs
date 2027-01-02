using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// How one of the two people stands, for <see cref="FeetOnGround"/>: the feet nearer each other than the clip has them, each kept where it was set down until it has to step, the weight over the one that carries, and the
/// hips as low as the body's bearing asks. When one walks it lets go, and the walk has the feet.
/// </summary>
internal sealed class Stance
{
    // The clip stands as if on a deck at sea. So much of the way in to the middle the feet come, and so much of that middle is under the hips instead, or rather a little before them, where the head is.
    private const float Narrower = 0.42f;
    private const float UnderHips = 0.75f;
    private const float BeforeHips = 0.07f;

    // How far the hips may be raised for legs that now stand straighter, and how far they go over to the foot that carries.
    private const float MostRaised = 0.07f;
    private const float Over = 0.035f;

    // How fast the hips go down at the most in one who braces, in metres a second.
    private const float BracesAtMost = 2;

    private readonly StandingFeet feet = new();
    private float standing;
    private float down;
    private float leans;

    /// <summary>Whether one stands and does not walk.</summary>
    public bool Stands { get; set; } = true;

    /// <summary>How far the legs are turned from where the body faces, in radians to the left: so do the feet stand that the movement has set down.</summary>
    public float LegsTurned { get; set; }

    /// <summary>How far the hips are to be let down, in metres; it is gone to over a moment.</summary>
    public float HipsDown { get; set; }

    /// <summary>How much one braces for a heavy shot, 0 to 1. It is to be seen: the hips go down in a quarter of a second, and the feet are set farther apart.</summary>
    public float Braces { get; set; }

    /// <summary>Which foot one stands on, from -1 on the left to 1 on the right, while neither steps.</summary>
    public float Leans { get; set; }

    /// <summary>How far to the side the weight has moved the hips, in the world.</summary>
    public Vector3 Aside { get; private set; }

    /// <summary>Where the two feet are over the ground, how the ground lies there, and how high they are over it, as last drawn.</summary>
    public (Vector3 At, Vector3 Up, float High)[] Soles { get; } = new (Vector3, Vector3, float)[2];

    /// <summary>Moves the feet to where they are to be drawn; what comes back is how far the hips are raised, and <paramref name="turned"/> how far each foot is turned from the body.</summary>
    public float Take(Skeleton3D skeleton, int hips, Span<Vector3> at, Span<float> turned, double delta)
    {
        var world = skeleton.GlobalTransform;
        var over = world * skeleton.GetBoneGlobalPose(hips).Origin;
        standing = Mathf.MoveToward(standing, Stands ? 1 : 0, (float)delta / 0.2f);
        leans = Mathf.Lerp(leans, Leans, 1 - Mathf.Exp(-5 * (float)delta));

        // Whoever braces goes down fast, and is no faster than that in the first picture of it: the chest goes with the hips, and is asked for where it is.
        var goesDown = Mathf.Lerp(down, HipsDown, 1 - Mathf.Exp((Braces > 0 ? -14 : -7) * (float)delta));
        down = Braces > 0 ? Math.Min(goesDown, down + (BracesAtMost * (float)delta)) : goesDown;
        var ahead = world.Basis.Z;
        var heading = Mathf.Atan2(ahead.X, ahead.Z) + LegsTurned;
        var middle = ((at[0] + at[1]) / 2).Lerp(over + (BeforeHips * ahead.Normalized()), UnderHips);
        var narrower = Narrower - ((float)PersonBearing.AimsApart * Braces);
        Span<FootAt> wanted = stackalloc FootAt[2];
        Span<float> tall = stackalloc float[2];
        for (var i = 0; i < 2; i++)
        {
            tall[i] = (over - at[i]).LengthSquared();
            var near = at[i].Lerp(middle, narrower * Mathf.SmoothStep(0, 1, standing));
            wanted[i] = new FootAt(near.X, near.Z, heading);
        }

        feet.Next(delta, Stands, wanted);
        var most = MostRaised;
        for (var i = 0; i < 2; i++)
        {
            var one = wanted[i];
            var high = over.Y - at[i].Y;
            at[i] = new Vector3((float)one.X, at[i].Y + (float)one.Lift, (float)one.Z);
            turned[i] = Mathf.AngleDifference(heading, (float)one.Turn);
            var (dx, dz) = (over.X - at[i].X, over.Z - at[i].Z);
            most = Math.Min(most, Mathf.Sqrt(Math.Max(tall[i] - (dx * dx) - (dz * dz), 0)) - high);
        }

        Aside = world.Basis.X.Normalized() * (-Over * (float)(feet.Weight + (leans * standing * (1 - Math.Abs(feet.Weight)))));
        return (Math.Clamp(most, -MostRaised, MostRaised) * standing) - down;
    }
}

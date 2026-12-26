namespace Gametest.Rules;

/// <summary>
/// The ringed gas giant that Fjord World goes round (the concept's section 14.1), as it is seen from the highland. The world always turns the same side to it, so it stands still in the sky while the sun goes round,
/// and is lit from where the sun is: by day about the half of it, at dusk a crescent. It is only looks: no rule asks for it.
/// </summary>
public static class RingedGiant
{
    /// <summary>The sine of the angle from its middle to its edge.</summary>
    public const float Size = 0.165f;

    /// <summary>The same of its other moon that is seen, Tide World, which has shallow seas over nearly all of it: larger than it would be, or it would be no more than a point.</summary>
    public const float SisterSize = 0.0145f;

    /// <summary>How high it stands over the horizon, in degrees.</summary>
    public const float HeightDegrees = 16;

    /// <summary>How far out its ring reaches, in its own radii.</summary>
    public const float RingReach = 2.35f;

    // Where it stands, in degrees from north to east and over the horizon: aside of the way from the silo to the outpost, with the sunset on the other side.
    private const double Heading = 321;

    // How its axis leans: over to the side as it is seen, and towards us, so that the ring is seen from the side that the sun shines on from morning to dusk.
    private const double LeansAside = 42;
    private const double LeansHere = 18;

    // Where the other moon is on its own way round, in degrees from the side where we are, and how much farther out that way lies than ours: over the plain in the east, before one who walks from the outpost.
    private const double SisterAlong = 133;
    private const double SisterOut = 3;

    // Under this height of the sun its light is seen on the ground, and here it is all there.
    private const float FromDegrees = -10;
    private const float AllAtDegrees = -17;

    // What the ring alone gives of light, and what all of the globe would.
    private const float RingGives = 0.1f;
    private const float GlobeGives = 0.3f;

    /// <summary>The way to it: east, up and north, with the length one.</summary>
    public static (float X, float Y, float Z) Way { get; } = To(Heading, HeightDegrees);

    /// <summary>What its ring goes round.</summary>
    public static (float X, float Y, float Z) Axis { get; } = Leaning();

    /// <summary>The way to Tide World, which goes round it in its ring's plane. It stands still here: in a week it would not.</summary>
    public static (float X, float Y, float Z) SisterWay { get; } = ToSister();

    /// <summary>How much of its disc is lit, when this is the way to the sun: 0 to 1.</summary>
    public static float LitShare((float X, float Y, float Z) toSun) => (1 - Dot(Way, toSun)) / 2;

    /// <summary>What it gives of light at night, as a light's energy; nothing while the sun shines.</summary>
    public static float NightLight(SkyLight hour)
    {
        if (hour.SunShines)
        {
            return 0;
        }

        var dark = Math.Clamp((hour.ElevationDegrees - FromDegrees) / (AllAtDegrees - FromDegrees), 0, 1);
        return dark * dark * (RingGives + (GlobeGives * LitShare(hour.ToSun)));
    }

    private static (float X, float Y, float Z) ToSister()
    {
        // From the giant towards us, laid down into the ring's plane; and square to that in the plane.
        var off = Dot(Way, Axis);
        var flat = Unit((Way.X - (off * Axis.X), Way.Y - (off * Axis.Y), Way.Z - (off * Axis.Z)));
        var square = ((Axis.Y * flat.Z) - (Axis.Z * flat.Y), (Axis.Z * flat.X) - (Axis.X * flat.Z), (Axis.X * flat.Y) - (Axis.Y * flat.X));
        var (sin, cos) = ((float)(SisterOut * Math.Sin(double.DegreesToRadians(SisterAlong))), (float)(SisterOut * Math.Cos(double.DegreesToRadians(SisterAlong))));
        return Unit((Way.X + (cos * flat.X) + (sin * square.Item1), Way.Y + (cos * flat.Y) + (sin * square.Item2), Way.Z + (cos * flat.Z) + (sin * square.Item3)));
    }

    private static (float X, float Y, float Z) Unit((float X, float Y, float Z) a)
    {
        var length = MathF.Sqrt(Dot(a, a));
        return (a.X / length, a.Y / length, a.Z / length);
    }

    private static float Dot((float X, float Y, float Z) a, (float X, float Y, float Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (float X, float Y, float Z) To(double heading, double height)
    {
        var (round, up) = (double.DegreesToRadians(heading), double.DegreesToRadians(height));
        return ((float)(Math.Cos(up) * Math.Sin(round)), (float)Math.Sin(up), (float)(Math.Cos(up) * Math.Cos(round)));
    }

    private static (float X, float Y, float Z) Leaning()
    {
        // Up as it is seen there, and aside.
        var (up, aside) = (To(Heading, HeightDegrees + 90), To(Heading - 90, 0));
        var (over, here) = (double.DegreesToRadians(LeansAside), double.DegreesToRadians(LeansHere));
        var (alongUp, along, alongWay) = ((float)(Math.Cos(here) * Math.Cos(over)), (float)(Math.Cos(here) * Math.Sin(over)), -(float)Math.Sin(here));
        return ((alongUp * up.X) + (along * aside.X) + (alongWay * Way.X), (alongUp * up.Y) + (along * aside.Y) + (alongWay * Way.Y), (alongUp * up.Z) + (along * aside.Z) + (alongWay * Way.Z));
    }
}

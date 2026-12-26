namespace Gametest.Rules.Bodies;

/// <summary>The eyes at one moment.</summary>
/// <param name="Left">How far they are turned to the head's left, in radians.</param>
/// <param name="Up">How far up.</param>
/// <param name="Shut">How far the lids are shut, from 0, as they rest, to 1.</param>
public readonly record struct EyesNow(float Left, float Up, float Shut);

/// <summary>
/// What a person's eyes do by themselves. They rest on something near where the head looks and hold it while the head sways; after a second or
/// so, or when the head has turned away from it, they leap to something else. Eyes do not glide. And the lids blink, sooner after a long leap. One who aims looks along the
/// sight and blinks more seldom. All of it follows from the seed, and nothing in the game depends on it.
/// </summary>
/// <param name="seed">Which person it is.</param>
public sealed class Gaze(ulong seed)
{
    /// <summary>How far the eyes turn in the head at the most, in radians.</summary>
    public const float MostAside = 0.42f;

    public const float MostUp = 0.26f;

    /// <summary>A blink: how long the lids fall, stay down and rise, in seconds.</summary>
    public const float Falls = 0.075f;
    public const float Rests = 0.035f;
    public const float Rises = 0.16f;

    // How far from where the head looks they find something to rest on, and how far down that mostly is: one looks at the ground ahead.
    private const float Wanders = 0.13f;
    private const float WandersUp = 0.045f;
    private const float Downward = -0.035f;

    // They let go of it when it is so far aside, and leap so fast, in radians a second.
    private const float LetsGo = 0.30f;
    private const float Leaps = 9f;
    private const float LongLeap = 0.20f;

    private (float Left, float Up) rests;
    private (float Left, float Up) at;
    private bool begun;
    private float holds;
    private float untilBlink = 1.4f;
    private float blinking = -1;
    private ulong drawn;

    /// <summary>A moment more.</summary>
    /// <param name="seconds">How long.</param>
    /// <param name="headLeft">Which way the head looks in the world, in radians to the left.</param>
    /// <param name="headUp">And up.</param>
    /// <param name="aims">Whether one looks along a sight.</param>
    public EyesNow Next(float seconds, float headLeft, float headUp, bool aims)
    {
        if (!begun)
        {
            begun = true;
            (rests, at) = ((headLeft, headUp + Downward), (headLeft, headUp + Downward));
            holds = 1 + Chance();
            untilBlink = 0.5f + (3 * Chance());
        }

        holds -= seconds;
        if (aims)
        {
            rests = (headLeft, headUp);
        }
        else if (holds <= 0 || Math.Abs(Turn(rests.Left - headLeft)) > LetsGo || Math.Abs(rests.Up - headUp) > LetsGo)
        {
            // Two chances together: mostly near the middle.
            rests = (headLeft + (Wanders * (Chance() + Chance() - 1)), headUp + Downward + (WandersUp * (Chance() + Chance() - 1)));
            holds = 0.7f + (2.6f * Chance() * Chance()) + (0.8f * Chance());
            if (Math.Abs(Turn(rests.Left - at.Left)) > LongLeap && blinking < 0)
            {
                untilBlink *= 0.4f;
            }
        }

        // A head that turns faster than the eyes let go takes them with it.
        at = (headLeft + Math.Clamp(Turn(at.Left - headLeft), -MostAside, MostAside), headUp + Math.Clamp(at.Up - headUp, -MostUp, MostUp));
        var (left, up) = (Turn(rests.Left - at.Left), rests.Up - at.Up);
        var far = MathF.Sqrt((left * left) + (up * up));
        var part = far <= Leaps * seconds ? 1 : Leaps * seconds / far;
        at = (at.Left + (left * part), at.Up + (up * part));
        return new EyesNow(Math.Clamp(Turn(at.Left - headLeft), -MostAside, MostAside), Math.Clamp(at.Up - headUp, -MostUp, MostUp), Blink(seconds, aims));
    }

    /// <summary>How far the lids are shut so long after they began to fall.</summary>
    public static float ShutAt(float seconds) => seconds switch
    {
        <= 0 => 0,
        < Falls => Smooth(seconds / Falls),
        <= Falls + Rests => 1,
        < Falls + Rests + Rises => Smooth(1 - ((seconds - Falls - Rests) / Rises)),
        _ => 0,
    };

    private float Blink(float seconds, bool aims)
    {
        if (blinking >= 0)
        {
            blinking += seconds;
            if (blinking >= Falls + Rests + Rises)
            {
                blinking = -1;
            }
        }
        else if ((untilBlink -= aims ? 0.4f * seconds : seconds) <= 0)
        {
            blinking = 0;
            // Now and then two in a row.
            untilBlink = Chance() < 0.12f ? 0.25f : 2 + (4.5f * Chance());
        }

        return ShutAt(blinking);
    }

    private static float Smooth(float t) => t * t * (3 - (2 * t));

    private static float Turn(float angle) => MathF.IEEERemainder(angle, MathF.Tau);

    // SplitMix64: the same everywhere, and good enough for eyes.
    private float Chance()
    {
        unchecked
        {
            var z = seed + (++drawn * 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (z ^ (z >> 31)) >> 40 is var top ? top / (float)(1 << 24) : 0;
        }
    }
}

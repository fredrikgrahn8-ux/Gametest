using System.Numerics;

namespace Gametest.Rules.Bodies;

/// <summary>
/// One breath in cold air, from when it leaves the mouth: a small cloud that goes forward and sinks a little, is taken by the wind, and is gone within a second. It never lies over the eyes, seen from before the face: it stays under
/// them for as long as it is seen, and what the wind or one's own step brings back to the face is gone.
/// </summary>
public sealed class Breath
{
    /// <summary>How long it is seen, in seconds.</summary>
    public const double LastsSeconds = 0.9;

    // How far before the mouth it is first seen, and how near the mouth it is gone again.
    private const float FromMouth = 0.03f;

    private const float Forward = 0.85f;
    private const float Sinks = 0.2f;
    private const float WindTakes = 0.35f;

    // Nobody goes faster: whoever does was put down somewhere else.
    private const float Fastest = 9;

    // What comes out through a cloth comes slowly, lower than from the lips, from as wide a piece of it as this, and most of it has stayed in the cloth.
    private const float ForwardThroughCloth = 0.4f;
    private const float LowerThroughCloth = 0.03f;
    private const double WiderThroughCloth = 0.02;
    private const double LeftByCloth = 0.65;

    private Vector3 moves;
    private Vector3 goes;
    private Vector3? last;
    private double age = LastsSeconds;
    private float before;
    private float over;

    /// <summary>Its middle, in the world.</summary>
    public Vector3 At { get; private set; }

    /// <summary>How far gone it is, 0 to 1.</summary>
    public double Gone => Math.Min(age / LastsSeconds, 1);

    /// <summary>From its middle to where nothing of it is seen, in metres.</summary>
    public double Radius => 0.02 + (0.085 * Math.Sqrt(Gone)) + (over > 0 ? WiderThroughCloth : 0);

    /// <summary>How much of it there is, 0 to 1.</summary>
    public double Share => Math.Clamp(Gone / 0.08, 0, 1) * (1 - Gone) * (1 - Gone) * Math.Clamp(before / FromMouth, 0, 1) * (over > 0 ? LeftByCloth : 1);

    /// <summary>It leaves the mouth, with the speed that the mouth has.</summary>
    /// <param name="mouth">The mouth, in the world.</param>
    /// <param name="ahead">Which way the face is.</param>
    /// <param name="cloth">How far before the lips the front of what covers them is, in metres; 0 where the mouth is bare.</param>
    public void Leave(Vector3 mouth, Vector3 ahead, double cloth = 0)
    {
        (age, before, over) = (0, FromMouth, (float)cloth);
        At = mouth + ((over + FromMouth) * ahead) - (over > 0 ? LowerThroughCloth * Vector3.UnitY : Vector3.Zero);
        moves = goes + ((over > 0 ? ForwardThroughCloth : Forward) * ahead) - (Sinks * Vector3.UnitY);
    }

    /// <summary>A moment more; to be told also while there is none, so that it is known how the mouth goes.</summary>
    /// <param name="mouth">Where the mouth is now.</param>
    /// <param name="ahead">Which way the face is now.</param>
    /// <param name="wind">The wind, in metres a second.</param>
    /// <param name="delta">The time, in seconds.</param>
    public void Go(Vector3 mouth, Vector3 ahead, Vector3 wind, double delta)
    {
        goes = last is { } from && delta > 0 ? (mouth - from) / (float)delta * new Vector3(1, 0, 1) : Vector3.Zero;
        goes = goes.Length() > Fastest ? Vector3.Zero : goes;
        last = mouth;
        if (age >= LastsSeconds)
        {
            return;
        }

        age += delta;
        var step = (float)delta;
        // A head parts the wind that it stands against.
        var against = Math.Min(Vector3.Dot(wind, ahead), 0);
        var taken = WindTakes * (wind - (against * ahead));
        moves = Vector3.Lerp(moves, new Vector3(taken.X, -Sinks, taken.Z), 1 - MathF.Exp(-3 * step));
        At += step * moves;
        before = Vector3.Dot(At - mouth, ahead) - over;
    }
}

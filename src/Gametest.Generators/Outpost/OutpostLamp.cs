using System.Numerics;

namespace Gametest.Generators;

/// <summary>What a lamp at the outpost is for: it says how it shines.</summary>
public enum OutpostLampSort
{
    /// <summary>In a cage on a wall or under a roof: a warm pool on the ground below it.</summary>
    Hanging,

    /// <summary>High up in the mast, down over the yard.</summary>
    Flood,

    /// <summary>In a room, seen through its door and its windows.</summary>
    Room,

    /// <summary>One that is only seen, from far off.</summary>
    Beacon,
}

/// <summary>A lamp.</summary>
/// <param name="Number">Its own number, which what it lights by itself has too (<see cref="OutpostMesh.Traits"/>); from 1.</param>
/// <param name="Sort">What it is for.</param>
/// <param name="At">Where its light comes from.</param>
/// <param name="Way">Which way it shines.</param>
/// <param name="Reach">How far, in metres.</param>
/// <param name="Power">How strongly, against the others.</param>
/// <param name="IsFirst">Whether it is among the few that count the most: those throw shadows, and are lit also when little is drawn.</param>
public sealed record OutpostLamp(byte Number, OutpostLampSort Sort, Vector3 At, Vector3 Way, float Reach, float Power, bool IsFirst);

/// <summary>Where smoke or steam comes up.</summary>
/// <param name="At">The opening.</param>
/// <param name="Wide">How wide it is.</param>
/// <param name="Thick">How thick the smoke is, against the others.</param>
public readonly record struct OutpostSmoke(Vector3 At, float Wide, float Thick);

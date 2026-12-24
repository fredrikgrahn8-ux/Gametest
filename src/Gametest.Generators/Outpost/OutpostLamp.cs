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
/// <param name="Half">Half of the strip that shines, from its middle to its end; nothing for one that is round.</param>
/// <param name="Spread">How far it spreads its light, in degrees from its middle; 0 for as far as its sort does.</param>
public sealed record OutpostLamp(byte Number, OutpostLampSort Sort, Vector3 At, Vector3 Way, float Reach, float Power, bool IsFirst, Vector3 Half = default, float Spread = 0);

/// <summary>What shines on a lamp: where its light comes from, a little before its face, and half of the strip that it is.</summary>
internal readonly record struct OutpostFace(Vector3 At, Vector3 Half);

/// <summary>Where smoke or steam comes up.</summary>
/// <param name="At">The opening.</param>
/// <param name="Wide">How wide it is.</param>
/// <param name="Thick">How thick the smoke is, against the others.</param>
public readonly record struct OutpostSmoke(Vector3 At, float Wide, float Thick);

/// <summary>A small thing that somebody has put down: one of the ready-made forms, or a crate, which has a form of its own elsewhere.</summary>
/// <param name="Form">Its form's name: see <see cref="OutpostForm.ThingForms"/>.</param>
/// <param name="At">Where it stands and how it is turned, from the middle of its underside, in metres from the outpost's middle.</param>
public readonly record struct OutpostThing(string Form, Matrix4x4 At);

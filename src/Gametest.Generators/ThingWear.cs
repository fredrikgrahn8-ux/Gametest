using System.Numerics;
using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>Makes the places where a thing on the ground is worn, one way for each cause. All is in millimetres.</summary>
internal static class ThingWear
{
    /// <summary>Hands touch it.</summary>
    internal static WearPlace Touch(string name, Vec from, Vec to, double radius, double strength) =>
        Place(name, WearCause.Hands, from, to, radius, strength);

    /// <summary>Metal slides on metal, that way.</summary>
    internal static WearPlace Slide(string name, Vec from, Vec to, double radius, double strength, Vec along) =>
        Place(name, WearCause.MovingParts, from, to, radius, strength) with { Along = along.Unit().ToVector3() };

    /// <summary>It meets the ground, a wall or another thing first, and its edges are worn widest.</summary>
    internal static WearPlace Knock(string name, Vec from, Vec to, double radius, double strength) =>
        Place(name, WearCause.Edges, from, to, radius, strength);

    /// <summary>It is scuffed there by what is carried against it or stood on it.</summary>
    internal static WearPlace Scuff(string name, Vec from, Vec to, double radius, double strength) =>
        Place(name, WearCause.Handling, from, to, radius, strength);

    /// <summary>Dirt stays there: splashed up from the ground, or run down with the rain.</summary>
    internal static WearPlace Dirt(string name, Vec from, Vec to, double radius, double strength) =>
        Place(name, WearCause.Dirt, from, to, radius, strength);

    /// <summary>A torch has burnt it there.</summary>
    internal static WearPlace Scorch(string name, Vec from, Vec to, double radius, double strength) =>
        Place(name, WearCause.PowderGas, from, to, radius, strength);

    private static WearPlace Place(string name, WearCause cause, Vec from, Vec to, double radius, double strength) =>
        new(name, cause, Metres(from), Metres(to), M(radius), (float)strength, Vector3.Zero);
}

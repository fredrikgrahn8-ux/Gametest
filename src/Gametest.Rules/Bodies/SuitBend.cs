namespace Gametest.Rules.Bodies;

/// <summary>How the cloth lies at a joint that is bent: a shape that the suit's form has beside its own, and how far bent the joint is when it begins to come and when all of it is there.</summary>
/// <param name="Shape">Its name in the form.</param>
/// <param name="From">The joint's bend that the suit was cut in, in degrees.</param>
/// <param name="To">The bend that the shape was made in.</param>
public sealed record SuitBend(string Shape, double From, double To)
{
    /// <summary>How much of it there is at a bend, from 0 to 1.</summary>
    public double At(double degrees) => Math.Clamp((degrees - From) / (To - From), 0, 1);
}

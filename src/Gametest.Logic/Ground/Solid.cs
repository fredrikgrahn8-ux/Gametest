namespace Gametest.Logic;

/// <summary>A solid thing that stands on the ground: nobody walks through it, and it stops sight and shots as high as it stands.</summary>
/// <param name="On">The ground it takes.</param>
/// <param name="HeightCm">How high it stands over the ground at its middle, in centimetres.</param>
public readonly record struct Solid(Obstacle On, int HeightCm);

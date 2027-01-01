using Gametest.Logic.Places;

namespace Gametest.Logic;

/// <summary>A solid thing that stands on the ground: nobody walks through it, and it stops sight and shots as high as it stands.</summary>
/// <param name="On">The ground it takes.</param>
/// <param name="HeightCm">How high it stands over the ground at its middle, in centimetres.</param>
/// <param name="By">How well it covers one who stands close behind it and is seen over it, or past its corner.</param>
public readonly record struct Solid(Obstacle On, int HeightCm, Cover By = Cover.Solid);

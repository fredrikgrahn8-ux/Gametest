using Godot;

namespace Gametest.Client;

/// <summary>A drawn ground that a body's feet can stand on.</summary>
public interface IDrawnGround
{
    /// <summary>The drawn ground at a drawn point (metres): its height, NaN without a ground, and its up (unit) vector.</summary>
    (float Height, Vector3 Up) DrawnSurface(float xMetres, float zMetres);
}

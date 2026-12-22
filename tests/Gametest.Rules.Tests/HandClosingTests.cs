using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>A hand that closes on a form touches it and does not go into it.</summary>
public class HandClosingTests
{
    private const float FingerRadius = 0.008f;
    private static readonly float[] Open = [-0.3f, 0f, 0f];
    private static readonly float[] Limits = [1.5f, 1.8f, 1.2f];

    /// <summary>A finger along x that bends toward z, its knuckle at the origin.</summary>
    private static Finger Along(float radius = FingerRadius) =>
        new(Vector3.Zero, Vector3.UnitX, -Vector3.UnitY, [0.035f, 0.03f, 0.028f], radius);

    /// <summary>A long tube along y, of forty flat sides.</summary>
    private static List<Vector3> Tube(Vector3 middle, float radius)
    {
        const int sides = 40;
        Vector3 At(int i, float y)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / sides);
            return middle + new Vector3(radius * cos, y, radius * sin);
        }

        var triangles = new List<Vector3>();
        for (var i = 0; i < sides; i++)
        {
            triangles.AddRange([At(i, -0.1f), At(i + 1, -0.1f), At(i, 0.1f), At(i + 1, -0.1f), At(i + 1, 0.1f), At(i, 0.1f)]);
        }

        return triangles;
    }

    [Theory]
    [InlineData(0.014f)]
    [InlineData(0.02f)]
    [InlineData(0.027f)]
    public void AFingerOnATubeTouchesItAndIsNotInIt(float radius)
    {
        // The tube is under the first bone, as a grip is in a palm.
        var middle = new Vector3(0.012f, 0, radius + FingerRadius + 0.004f);
        var finger = Along();
        var angles = HandClosing.Close(finger, Open, Limits, Tube(middle, radius));
        var joints = HandClosing.Joints(finger, angles);

        float FromTube(Vector3 p) => new Vector2(p.X - middle.X, p.Z - middle.Z).Length() - radius;
        for (var bone = 0; bone < 3; bone++)
        {
            var nearest = Enumerable.Range(0, 21).Min(i => FromTube(Vector3.Lerp(joints[bone], joints[bone + 1], i / 20f)));
            Assert.InRange(nearest, FingerRadius - 0.0015f, FingerRadius + 0.004f);
        }
    }

    [Fact]
    public void WithNothingToHoldItClosesToItsLimits()
    {
        var angles = HandClosing.Close(Along(), Open, Limits, []);
        for (var i = 0; i < 3; i++)
        {
            Assert.InRange(angles[i], Limits[i] - 0.03f, Limits[i] + 1e-4f);
        }
    }

    [Fact]
    public void AFingerThatTouchesWhenOpenDoesNotBendIntoTheForm()
    {
        var finger = Along();
        var angles = HandClosing.Close(finger, Open, Limits, Tube(new Vector3(0.1f, 0, 0), 0.03f));
        Assert.Equal(Open[0], angles[0], 5);
        Assert.Equal(Open[1], angles[1], 5);
    }

    [Fact]
    public void ThePalmStopsAtTheForm()
    {
        var tube = Tube(new Vector3(0, 0, 0.1f), 0.02f);
        Vector3[] palm = [new(-0.01f, 0, 0), Vector3.Zero, new(0.01f, 0, 0)];
        Assert.Equal(0.08f - 0.001f, HandClosing.Approach(palm, Vector3.UnitZ, 0.2f, 0.001f, tube), 3);
        Assert.Equal(0.2f, HandClosing.Approach(palm, -Vector3.UnitZ, 0.2f, 0.001f, tube), 5);
    }

    [Fact]
    public void OnlyTheTrianglesNearbyAreKept()
    {
        float[] positions = [0, 0, 0, 1, 0, 0, 0, 1, 0, 5, 5, 5, 6, 5, 5, 5, 6, 5];
        var near = HandClosing.Near(positions, [0, 1, 2, 3, 4, 5], new Vector3(0.3f, 0.3f, 0.2f), 0.25f).ToList();
        Assert.Equal([Vector3.Zero, Vector3.UnitX, Vector3.UnitY], near);
    }

    [Theory]
    [InlineData(0.2f, 0.2f, 0.5f, 0.5f)] // over the face
    [InlineData(-3f, 0f, 0f, 3f)] // before a corner
    [InlineData(0.5f, -2f, 0f, 2f)] // beside a side
    [InlineData(1f, 1f, 0f, 0.70710677f)] // outside the long side
    public void TheDistanceIsToTheNearestPointOfTheTriangle(float x, float y, float z, float distance) =>
        Assert.Equal(distance, HandClosing.Distance(new Vector3(x, y, z), [Vector3.Zero, Vector3.UnitX, Vector3.UnitY]), 5);
}

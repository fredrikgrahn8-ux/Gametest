using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>A hand that closes on a form touches it and does not go into it.</summary>
public class HandClosingTests
{
    private const float FingerRadius = 0.008f;
    private const float Tiny = 1e-4f;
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

    /// <summary>A square of two triangles across z, its middle at the point.</summary>
    private static List<Vector3> Plate(Vector3 middle, float half)
    {
        Vector3 At(float x, float y) => middle + new Vector3(half * x, half * y, 0);
        return [At(-1, -1), At(1, -1), At(1, 1), At(-1, -1), At(1, 1), At(-1, 1)];
    }

    [Fact]
    public void AFirstBoneThatTouchesWhenOpenStopsOnlyItsOwnJoint()
    {
        // Under the first bone alone; the others have nothing to meet but their limits.
        var angles = HandClosing.Close(Along(), [0f, 0f, 0f], Limits, Plate(new Vector3(0.012f, 0, FingerRadius - 0.001f), 0.006f));
        Assert.InRange(angles[0], -Tiny, Tiny);
        Assert.InRange(angles[1], Limits[1] - 0.03f, Limits[1] + Tiny);
        Assert.InRange(angles[2], Limits[2] - 0.03f, Limits[2] + Tiny);
    }

    [Fact]
    public void AFingerDoesNotStepThroughSomethingThin()
    {
        // A leaf stands on edge in the way of the fingertip, far enough off for the first step to be a long one.
        for (var away = 0.03f; away < 0.075f; away += 0.0025f)
        {
            Vector3[] leaf = [new(0.05f, -0.03f, away), new(0.12f, -0.03f, away), new(0.05f, 0.03f, away), new(0.12f, -0.03f, away), new(0.12f, 0.03f, away), new(0.05f, 0.03f, away)];
            var finger = Along(0.002f);
            var joints = HandClosing.Joints(finger, HandClosing.Close(finger, [0f, 0f, 0f], [1.4f, 0f, 0f], leaf));
            Assert.InRange(joints[^1].Z, 0, away - 0.0015f);
        }
    }

    [Fact]
    public void TheFirstJointLeads()
    {
        // A flat side: the finger lies down along it before its tip gets there bent.
        var side = Plate(new Vector3(0, 0, 0.045f), 0.2f);
        var angles = HandClosing.Close(Along(), [0f, 0f, 0f], Limits, side);
        Assert.True(angles[0] > angles[1], $"{angles[0]} {angles[1]}");
    }

    [Fact]
    public void ATriangleWithTwoCornersInOnePlaceIsALine()
    {
        Assert.Equal(1, HandClosing.Distance(new Vector3(0.5f, 1, 0), [Vector3.Zero, Vector3.Zero, Vector3.UnitX]), 5);
        Assert.Equal(1, HandClosing.Distance(new Vector3(0.5f, 1, 0), [Vector3.Zero, Vector3.UnitX, Vector3.UnitX]), 5);
        Assert.Equal(2, HandClosing.Distance(new Vector3(0, 2, 0), [Vector3.Zero, Vector3.Zero, Vector3.Zero]), 5);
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

    [Theory]
    [InlineData(0.3f, 0.4f, 0.5f, true)]
    [InlineData(0.01f, 0.01f, 0.01f, true)]
    [InlineData(0.3f, -0.2f, 0.5f, false)]
    [InlineData(0.3f, 1.2f, 0.5f, false)]
    [InlineData(-0.1f, 0.4f, 0.5f, false)]
    public void APointIsWithinABoxOrNot(float x, float y, float z, bool within)
    {
        float[] corners = [0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0, 0, 0, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1];
        int[] sides = [0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 2, 3, 7, 2, 7, 6, 1, 2, 6, 1, 6, 5, 0, 3, 7, 0, 7, 4];
        Assert.Equal(within, HandClosing.IsWithin(new Vector3(x, y, z), corners, sides));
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
    [InlineData(0.75f, 1.05f, 0f, 0.56568545f)] // the same, away from its middle
    [InlineData(1.05f, 0.75f, 0f, 0.56568545f)]
    public void TheDistanceIsToTheNearestPointOfTheTriangle(float x, float y, float z, float distance) =>
        Assert.Equal(distance, HandClosing.Distance(new Vector3(x, y, z), [Vector3.Zero, Vector3.UnitX, Vector3.UnitY]), 5);

    [Fact]
    public void AFeltFormIsAsFarOffAsItsTriangles()
    {
        // Two tubes and a large plate: small triangles, long ones and big ones, felt for from every side and from within.
        Vector3[] form = [.. Tube(new Vector3(0.05f, 0, 0), 0.02f), .. Tube(new Vector3(-0.04f, 0.03f, 0.06f), 0.005f), .. Plate(new Vector3(0, 0, -0.05f), 0.3f)];
        var felt = new FeltForm(form);
        Assert.Equal(form, felt);
        for (var i = 0; i < 1000; i++)
        {
            var point = new Vector3((i % 10) - 4.5f, (i / 10 % 10) - 4.5f, (i / 100) - 4.5f) * 0.03f;
            Assert.Equal(HandClosing.Distance(point, form), HandClosing.Distance(point, felt), 6);
        }
    }

    [Fact]
    public void AFeltFormOfNothingIsNowhere() => Assert.Equal(float.PositiveInfinity, new FeltForm([]).Distance(Vector3.Zero));

    [Fact]
    public void ACheekGivesWayUntilItLiesOnTheStock()
    {
        // The stock is everything under 0; a small ball is 10 mm in it and a large one 4 mm, and 3 mm is let be.
        (Vector3, float)[] cheek = [(new Vector3(0, 0, 0), 0.01f), (new Vector3(0.05f, 0.016f, 0), 0.02f)];
        Assert.Equal(0.007f, HandClosing.GiveWay(cheek, Vector3.UnitY, 0.05f, 0.003f, p => p.Y), 3);
        // Aslant it has farther to go.
        var aslant = Vector3.Normalize(new Vector3(1, 1, 0));
        Assert.Equal(0.007f * MathF.Sqrt(2), HandClosing.GiveWay(cheek, aslant, 0.05f, 0.003f, p => p.Y), 3);
    }

    [Fact]
    public void ACheekThatIsFreeStaysAndOneThatCannotComeFreeGoesAllTheWay()
    {
        (Vector3, float)[] cheek = [(Vector3.Zero, 0.01f)];
        Assert.Equal(0, HandClosing.GiveWay(cheek, Vector3.UnitY, 0.05f, 0, p => p.Y + 0.02f), 6);
        Assert.Equal(0.05f, HandClosing.GiveWay(cheek, Vector3.UnitX, 0.05f, 0, p => p.Y), 6);
    }
}

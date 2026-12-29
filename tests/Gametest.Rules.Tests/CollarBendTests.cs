using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public class CollarBendTests
{
    // The man at the jog, as the turn check draws him: how far the head has gone when the sight is before the eye, right, up and forward of the chest, in metres.
    private static readonly Vector3 ToTheSight = new(-0.028f, -0.086f, 0.084f);

    [Fact]
    public void TheUpperEdgeGoesMoreThanHalfOfTheHeadsWayAndNotAllOfIt()
    {
        var edge = CollarBend.OnBone * CollarBend.Moves(ToTheSight);

        Assert.InRange(edge.Length() / ToTheSight.Length(), 0.5f, 0.75f);
        Assert.Equal(1, Vector3.Dot(Vector3.Normalize(edge), Vector3.Normalize(ToTheSight)), 4);
    }

    [Fact]
    public void WhatHasNotMovedMovesNothing() => Assert.Equal(Vector3.Zero, CollarBend.Moves(Vector3.Zero));
}

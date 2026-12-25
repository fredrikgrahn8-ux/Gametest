using System.Numerics;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

public sealed class BreathTests
{
    private const double Step = 1 / 60.0;

    // The eyes' lower edge over the mouth.
    private const float EyesOver = 0.055f;

    private static readonly Vector3 Mouth = new(0, 1.6f, 0);
    private static readonly Vector3 Ahead = Vector3.UnitZ;

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, -12, 0)]
    [InlineData(0, 12, 0)]
    [InlineData(9, 3, 0)]
    [InlineData(0, 0, 5)]
    [InlineData(-6, -6, 1.5)]
    [InlineData(0, 0, 0, 0.014)]
    [InlineData(0, -12, 0, 0.014)]
    [InlineData(-6, -6, 1.5, 0.014)]
    public void ABreathNeverLiesOverTheEyes(double windAcross, double windAlong, double walks, double cloth = 0)
    {
        var (breath, mouth, wasSeen) = (new Breath(), Mouth, 0);
        breath.Go(mouth, Ahead, Vector3.Zero, Step);
        mouth += (float)(walks * Step) * Ahead;
        breath.Go(mouth, Ahead, Vector3.Zero, Step);
        breath.Leave(mouth, Ahead, cloth);
        for (var time = 0.0; time < 1.5; time += Step)
        {
            mouth += (float)(walks * Step) * Ahead;
            breath.Go(mouth, Ahead, new Vector3((float)windAcross, 0, (float)windAlong), Step);
            if (breath.Share < 0.01)
            {
                continue;
            }

            wasSeen++;
            Assert.True(breath.At.Y + breath.Radius < mouth.Y + EyesOver, $"after {time:0.00} s its upper edge is {breath.At.Y + breath.Radius - mouth.Y:0.000} m over the mouth");
            Assert.True(Vector3.Dot(breath.At - mouth, Ahead) > cloth, $"after {time:0.00} s it is in the face");
        }

        Assert.True(wasSeen > 3, $"it was seen in {wasSeen} pictures");
    }

    [Fact]
    public void ABreathGoesForwardAndIsGoneWithinASecond()
    {
        var breath = new Breath();
        Assert.True(breath.Share <= 0);
        breath.Leave(Mouth, Ahead);
        for (var i = 0; i < 30; i++)
        {
            breath.Go(Mouth, Ahead, Vector3.Zero, Step);
        }

        Assert.True(breath.Share > 0.05);
        Assert.InRange(breath.At.Z - Mouth.Z, 0.15, 0.4);
        for (var i = 0; i < 30; i++)
        {
            breath.Go(Mouth, Ahead, Vector3.Zero, Step);
        }

        Assert.True(breath.Share <= 0);
    }

    [Fact]
    public void ThroughAClothABreathIsFainterAndWiderAndDoesNotGoSoFar()
    {
        var (bare, covered) = (new Breath(), new Breath());
        bare.Leave(Mouth, Ahead);
        covered.Leave(Mouth, Ahead, 0.014);
        Assert.True(covered.At.Z > bare.At.Z);
        for (var i = 0; i < 15; i++)
        {
            bare.Go(Mouth, Ahead, Vector3.Zero, Step);
            covered.Go(Mouth, Ahead, Vector3.Zero, Step);
        }

        Assert.InRange(covered.Share, 0.01, 0.8 * bare.Share);
        Assert.True(covered.Radius > bare.Radius + 0.01);
        Assert.True(covered.At.Z < bare.At.Z);
    }

    [Fact]
    public void TheWindTakesABreathWithIt()
    {
        var breath = new Breath();
        breath.Leave(Mouth, Ahead);
        for (var i = 0; i < 30; i++)
        {
            breath.Go(Mouth, Ahead, new Vector3(4, 0, 0), Step);
        }

        Assert.True(breath.At.X > 0.2);
    }
}
